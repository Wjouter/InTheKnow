using System.Buffers.Binary;
using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Npgsql;

namespace InTheKnow;

// What a browser hands over to receive messages. The endpoint is a secret (019 FR-022): never log or return it.
sealed record PushSubscription(Uri Endpoint, byte[] P256dh, byte[] Auth)
{
    // channel.target: names the device without holding its address (research R2).
    public byte[] Hash => SHA256.HashData(Encoding.UTF8.GetBytes(Endpoint.AbsoluteUri));
}

// Notifications on devices (specs/019): Web Push with the platform's own cryptography (research R1). The target is the hash
// of a delivery address; the address and its keys are read from push_device right before sending.
sealed class WebPushChannel : IChannelType
{
    public const string TypeName = "web-push";

    // The delivery services of the browser makers (research R5). A leading dot allows every subdomain.
    static readonly string[] Hosts = ["fcm.googleapis.com", ".push.apple.com", ".push.services.mozilla.com", ".notify.windows.com"];
    static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10), SkipHost = TimeSpan.FromMinutes(1), TokenLifetime = TimeSpan.FromHours(12);
    static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    const int MaxTitle = 100, MaxValue = 80, MaxLine = 90, MaxPart = 30, MaxLines = 10; // together below 4 KB (research R8)

    readonly NpgsqlDataSource db;
    readonly NotificationsOptions options;
    readonly TimeProvider time;
    readonly HttpClient http;
    readonly ECDsa? key;
    // In memory: until when a service that did not answer is left alone, so it cannot hold up the one sender loop (research R6).
    readonly ConcurrentDictionary<string, DateTimeOffset> skipUntil = new();

    public WebPushChannel(NpgsqlDataSource db, Settings settings, TimeProvider time, HttpMessageHandler? handler = null)
    {
        (this.db, options, this.time) = (db, settings.Options.Notifications, time);
        if (options.WebPush.PrivateKey != "") key = ParseKey(options.WebPush.PrivateKey);
        PublicKey = key is null ? null : Base64Url.EncodeToString(Point(key.ExportParameters(false).Q));
        http = new HttpClient(handler ?? new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            ConnectCallback = (context, ct) => PublicOnly.ConnectAsync(context.DnsEndPoint, (host, c) => Dns.GetHostAddressesAsync(host, c), ct),
        })
        { Timeout = Timeout };
    }

    public string Name => TypeName;
    public bool Configured => key is not null;
    public int MaxMessagesPerMinute => int.MaxValue; // research R7: that limit is for mail servers
    public string? PublicKey { get; }

    public string? Normalize(string target) => null; // only Devices adds a device

    // The operator's private key: 32 bytes in base64url. Null when it is not a P-256 key.
    public static ECDsa? ParseKey(string value)
    {
        try
        {
            var d = Base64Url.DecodeFromChars(value);
            return d.Length == 32 ? ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, D = d }) : null;
        }
        catch (Exception e) when (e is FormatException or CryptographicException) { return null; }
    }

    public static string NewKey()
    {
        using var k = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return Base64Url.EncodeToString(k.ExportParameters(true).D);
    }

    // Checks what a browser sent (contracts/api.md): the reason, or the subscription.
    public static (PushSubscription? Value, string? Error) Parse(string? endpoint, string? p256dh, string? auth)
    {
        if (endpoint is null or { Length: > 2048 } || !Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || uri.AbsoluteUri.Length > 2048
            || uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo != "" || uri.Fragment != "")
            return (null, "invalid_device");
        if (!uri.IsDefaultPort || !KnownHost(uri.Host)) return (null, "unknown_push_service");
        try
        {
            var (point, secret) = (Base64Url.DecodeFromChars(p256dh), Base64Url.DecodeFromChars(auth));
            if (point.Length != 65 || point[0] != 4 || secret.Length != 16) return (null, "invalid_device");
            using var onCurve = PublicKeyOf(point); // throws when it is not a point on the curve
            return (new(uri, point, secret), null);
        }
        catch (Exception e) when (e is FormatException or CryptographicException) { return (null, "invalid_device"); }
    }

    static bool KnownHost(string host) =>
        Hosts.Any(h => h[0] == '.' ? host.EndsWith(h, StringComparison.OrdinalIgnoreCase) : host.Equals(h, StringComparison.OrdinalIgnoreCase));

    public async Task<SendResult> SendAsync(string target, Message message, CancellationToken ct)
    {
        if (key is null) return new(SendStatus.TypeUnavailable, "not_configured");
        if (await FindAsync(target, ct) is not { } device) return new(SendStatus.TargetRejected, "device_gone");
        var (now, host) = (time.GetUtcNow(), device.Endpoint.Host);
        if (!KnownHost(host)) return new(SendStatus.TargetRejected, "unknown_push_service"); // the list got shorter since
        if (skipUntil.TryGetValue(host, out var until) && now < until) return new(SendStatus.TargetFailed, "push_unreachable");

        using var request = new HttpRequestMessage(HttpMethod.Post, device.Endpoint);
        request.Headers.TryAddWithoutValidation("Authorization", Vapid(device.Endpoint, now));
        request.Headers.TryAddWithoutValidation("TTL", TimeToLive(message, now).ToString(CultureInfo.InvariantCulture));
        request.Headers.TryAddWithoutValidation("Urgency", "high");
        using var sender = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        request.Content = new ByteArrayContent(Encrypt(Payload(message), device.P256dh, device.Auth, sender, RandomNumberGenerator.GetBytes(16)));
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        request.Content.Headers.ContentEncoding.Add("aes128gcm");
        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            var status = (int)response.StatusCode;
            if (status >= 500) skipUntil[host] = now + SkipHost;
            return status switch
            {
                >= 200 and < 300 => new(SendStatus.Sent),
                404 or 410 => new(SendStatus.TargetRejected, "device_gone"),
                _ => new(SendStatus.TargetFailed, $"push_{status}"),
            };
        }
        catch (Exception e) when (e is HttpRequestException or PublicOnly.BlockedAddressException or OperationCanceledException && !ct.IsCancellationRequested)
        {
            skipUntil[host] = now + SkipHost;
            return new(SendStatus.TargetFailed, "push_unreachable");
        }
    }

    async Task<PushSubscription?> FindAsync(string target, CancellationToken ct)
    {
        await using var cmd = db.CreateCommand("""
            SELECT d.endpoint, d.p256dh, d.auth FROM push_device d JOIN channel ch ON ch.id = d.channel_id WHERE ch.type = $1 AND ch.target = $2
            """);
        cmd.Parameters.Add(new() { Value = TypeName });
        cmd.Parameters.Add(new() { Value = target });
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? new(new Uri(r.GetString(0)), r.GetFieldValue<byte[]>(1), r.GetFieldValue<byte[]>(2)) : null;
    }

    // In seconds: what is left of the retry window, so a phone that was off gets no old news.
    long TimeToLive(Message m, DateTimeOffset now)
    {
        var oldest = m.Calendars.SelectMany(g => g.Changes).Select(i => i.Change.DetectedAt).DefaultIfEmpty(now).Min();
        return (long)Math.Max(0, (oldest + options.RetryWindow - now).TotalSeconds);
    }

    // The sender's signature (RFC 8292): a JWT for this service, signed with ES256.
    string Vapid(Uri endpoint, DateTimeOffset now)
    {
        var claims = JsonSerializer.SerializeToUtf8Bytes(new
        {
            aud = endpoint.GetLeftPart(UriPartial.Authority),
            exp = (now + TokenLifetime).ToUnixTimeSeconds(),
            sub = options.PublicBaseUrl,
        });
        var unsigned = Base64Url.EncodeToString("""{"typ":"JWT","alg":"ES256"}"""u8) + "." + Base64Url.EncodeToString(claims);
        var signature = key!.SignData(Encoding.ASCII.GetBytes(unsigned), HashAlgorithmName.SHA256);
        return $"vapid t={unsigned}.{Base64Url.EncodeToString(signature)}, k={PublicKey}";
    }

    // RFC 8291 with the aes128gcm coding of RFC 8188, in one record. `sender` and `salt` are new for every message.
    internal static byte[] Encrypt(byte[] plain, byte[] devicePublic, byte[] auth, ECDiffieHellman sender, byte[] salt)
    {
        var senderPublic = Point(sender.ExportParameters(false).Q);
        using var device = PublicKeyOf(devicePublic);
        var shared = sender.DeriveRawSecretAgreement(device.PublicKey);
        var input = HKDF.DeriveKey(HashAlgorithmName.SHA256, shared, 32, auth, [.. "WebPush: info\0"u8, .. devicePublic, .. senderPublic]);
        var contentKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, input, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, input, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());
        byte[] record = [.. plain, 2]; // 2: the last record
        var (cipher, tag, size) = (new byte[record.Length], new byte[16], new byte[4]);
        using (var aes = new AesGcm(contentKey, tag.Length)) aes.Encrypt(nonce, record, cipher, tag);
        BinaryPrimitives.WriteUInt32BigEndian(size, 4096);
        return [.. salt, .. size, (byte)senderPublic.Length, .. senderPublic, .. cipher, .. tag];
    }

    static byte[] Point(ECPoint q) => [4, .. q.X!, .. q.Y!];

    static ECDiffieHellman PublicKeyOf(byte[] point) =>
        ECDiffieHellman.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new() { X = point[1..33], Y = point[33..65] } });

    // contracts/device.md § Message: the finished text, so the browser needs no translations, dates or time zones (research R8).
    internal static byte[] Payload(Message m)
    {
        var c = new ChangeText(m.Language, m.TimeZone, year: false);
        var items = m.Calendars.SelectMany(g => g.Changes.Select(i => (Calendar: g.Name, Item: i))).ToList();
        var (title, body, path) = m.Kind switch
        {
            MessageKind.Test => (Texts.Get(m.Language, "push.test.title"), Texts.Get(m.Language, "push.test.body"), "/notifications"),
            MessageKind.Changes when items.Count + m.NotListed == 1 =>
                (Headline(m, c, items[0].Item.Change), One(m, c, items[0].Item, items[0].Calendar),
                 $"/changes/{items[0].Item.Change.Id.ToString(CultureInfo.InvariantCulture)}"),
            MessageKind.Changes => (Cut(EmailChannel.Subject(m), MaxTitle), Several(m, c, [.. items.Select(i => i.Item)]), "/changes"),
            _ => throw new ArgumentOutOfRangeException(nameof(m), m.Kind, "not a message for a device"),
        };
        return JsonSerializer.SerializeToUtf8Bytes(new { title, body, lang = m.Language, path }, Json);
    }

    // "Rooms changed: Robotics". What happened comes first, because a phone cuts a long title at its end (FR-008).
    static string Headline(Message m, ChangeText c, ChangeView change)
    {
        var label = Cut(c.LabelText(change), MaxPart);
        return Cut($"{(change.Kind is "added" or "removed" ? label : Texts.Format(m.Language, "push.changed", label))}: {change.EventName}", MaxTitle);
    }

    // The change itself first, since a phone shows that line before the notification is expanded.
    static string One(Message m, ChangeText c, ChangeItem item, string calendar)
    {
        var change = item.Change;
        string?[] lines = change switch
        {
            { Kind: "added" or "removed" } => [c.When(change), c.WhereOf(change)],
            { Field: "time" } => [Moved(c, change)],
            _ => [$"{Cut(c.Value(change.OldValue), MaxValue)} → {Cut(c.Value(change.NewValue), MaxValue)}", c.When(change)],
        };
        var from = Cut(calendar, MaxLine) + (item.LowPriority ? $" · {Texts.Get(m.Language, "changes.lowPriority")}" : "");
        return string.Join('\n', lines.Append(from).Where(l => !string.IsNullOrEmpty(l)).Select(l => Cut(l!, 2 * MaxValue + 3)));
    }

    // What changed, on a line per change, so expanding the notification shows it without opening the app (FR-006). Equal lines,
    // such as one room change in every week, are one.
    static string Several(Message m, ChangeText c, List<ChangeItem> items)
    {
        // The soonest event first, low priority last: a phone shows the first line before the notification is expanded.
        var lines = items.OrderBy(i => i.LowPriority).ThenBy(i => i.Change.EventStartsAt).GroupBy(i => Line(c, i.Change)).Select(g => (Text: g.Count() == 1 ? g.Key : $"{g.Key} ({g.Count()}×)", Changes: g.Count())).ToList();
        if (lines.Count > MaxLines) lines = lines[..MaxLines];
        var more = items.Count + m.NotListed - lines.Sum(l => l.Changes);
        return string.Join('\n', lines.Select(l => l.Text).Concat(more > 0 ? [Texts.Format(m.Language, "changes.more", more)] : []));
    }

    // contracts/device.md § Message, "The lines of several changes".
    static string Line(ChangeText c, ChangeView change)
    {
        var (before, after) = (c.Value(change.OldValue), c.Value(change.NewValue));
        var what = change switch
        {
            { Kind: "added" or "removed" } => $"{c.LabelText(change).ToLowerInvariant()}, {c.When(change)}",
            { Field: "time" } => Moved(c, change),
            { Field: "rooms" or "location" } => $"{Cut(before, MaxPart)} → {Cut(after, MaxPart)}",
            _ => $"{Label(c, change)} {Cut(before, MaxPart)} → {Cut(after, MaxPart)}",
        };
        return Cut($"{Cut(change.EventName, MaxPart)}: {what}", MaxLine);
    }

    // "Tue 5 Jan 09:00–10:30 → 11:00–12:30": the day once when it stays the same.
    static string Moved(ChangeText c, ChangeView change)
    {
        var (before, after) = (c.Value(change.OldValue), c.Value(change.NewValue));
        var day = after.LastIndexOf(' ') + 1;
        return $"{before} → {(before.StartsWith(after[..day], StringComparison.Ordinal) ? after[day..] : after)}";
    }

    // The kind names are capitalised words; a detail field keeps the name the school gave it.
    static string Label(ChangeText c, ChangeView change)
    {
        var label = Cut(c.LabelText(change), MaxPart);
        return change.Field?.StartsWith("details.", StringComparison.Ordinal) == true ? label : label.ToLowerInvariant();
    }

    // One line of at most `max` characters, cut at a word when there is one and never inside a character.
    internal static string Cut(string s, int max)
    {
        s = string.Join(' ', string.Concat(s.Select(ch => char.IsControl(ch) ? ' ' : ch)).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (s.Length <= max) return s;
        var end = 0;
        for (var next = 0; next <= max - 1; next += StringInfo.GetNextTextElementLength(s, next)) end = next; // room for the "…"
        var word = s.LastIndexOf(' ', end);
        return s[..(word > max / 2 ? word : end)].TrimEnd() + "…";
    }
}
