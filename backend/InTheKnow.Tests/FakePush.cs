using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;

namespace InTheKnow.Tests;

// A browser's side of one subscription: its address and private key.
sealed class FakeDevice(string address)
{
    static readonly ECCurve Curve = ECCurve.NamedCurves.nistP256;
    readonly ECDiffieHellman key = ECDiffieHellman.Create(Curve);
    readonly byte[] auth = RandomNumberGenerator.GetBytes(16);

    public string Address { get; } = address;
    public string Target => Base64Url.EncodeToString(SHA256.HashData(Encoding.UTF8.GetBytes(Address)));
    public string P256dh { get { var q = key.ExportParameters(false).Q; return Base64Url.EncodeToString([4, .. q.X!, .. q.Y!]); } }
    public string Auth => Base64Url.EncodeToString(auth);
    public object Body => new { endpoint = Address, p256dh = P256dh, auth = Auth };

    public static FakeDevice New(string host = "fcm.googleapis.com") => new($"https://{host}/send/{Guid.NewGuid():N}");

    // The receiving half of RFC 8291, written from the standard.
    public string Decrypt(byte[] body)
    {
        var (salt, senderPublic) = (body[..16], body[21..86]);
        using var sender = ECDiffieHellman.Create(new ECParameters { Curve = Curve, Q = new() { X = senderPublic[1..33], Y = senderPublic[33..65] } });
        var shared = key.DeriveRawSecretAgreement(sender.PublicKey);
        var input = HKDF.DeriveKey(HashAlgorithmName.SHA256, shared, 32, auth, [.. "WebPush: info\0"u8, .. Base64Url.DecodeFromChars(P256dh), .. senderPublic]);
        var contentKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, input, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, input, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());
        var plain = new byte[body.Length - 86 - 16];
        using var aes = new AesGcm(contentKey, 16);
        aes.Decrypt(nonce, body[86..^16], body[^16..], plain);
        return Encoding.UTF8.GetString(plain.AsSpan(0, plain.AsSpan().LastIndexOf((byte)2)));
    }
}

sealed record Pushed(FakeDevice Device, JsonNode Notification, HttpRequestMessage Request, byte[] Body);

// The delivery services: decrypts what it accepts for a known device, and can be scripted to refuse.
sealed class FakePush : HttpMessageHandler
{
    public readonly ConcurrentDictionary<string, FakeDevice> Devices = new();
    public readonly ConcurrentDictionary<string, HttpStatusCode> Answers = new(); // by address
    public readonly ConcurrentQueue<Pushed> Received = new();
    public Exception? Throw { get; set; }
    public int Requests;

    public FakeDevice Add(string host = "fcm.googleapis.com")
    {
        var d = FakeDevice.New(host);
        return Devices[d.Address] = d;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Interlocked.Increment(ref Requests);
        if (Throw is { } e) throw e;
        var address = request.RequestUri!.AbsoluteUri;
        if (Answers.TryGetValue(address, out var status)) return new(status);
        if (!Devices.TryGetValue(address, out var device)) return new(HttpStatusCode.Gone);
        var body = await request.Content!.ReadAsByteArrayAsync(ct);
        Received.Enqueue(new(device, JsonNode.Parse(device.Decrypt(body))!, request, body));
        return new(HttpStatusCode.Created);
    }

    public static readonly string Key = WebPushChannel.NewKey();
    public static (string Key, string Value)[] Settings =>
        [("InTheKnow:Notifications:WebPush:PrivateKey", Key), ("InTheKnow:Notifications:PublicBaseUrl", EmailChannelTests.Public),
         ("InTheKnow:Notifications:FrontendBaseUrl", EmailChannelTests.Frontend)];

    public WebPushChannel Channel(IServiceProvider sp) =>
        new(sp.GetRequiredService<Npgsql.NpgsqlDataSource>(), sp.GetRequiredService<Settings>(), sp.GetRequiredService<TimeProvider>(), this);
}

// Devices under 003's delivery suite (SC-004). The suite's names (A, B) each stand for a device of their own.
sealed class PushUnderTest : IChannelUnderTest
{
    public readonly FakePush Push = new();
    readonly ConcurrentDictionary<string, FakeDevice> named = new();
    Recorder? recorder;

    public string Type => WebPushChannel.TypeName;
    public (string Key, string Value)[] Settings => FakePush.Settings;
    public Recorder Recorder => recorder ?? throw new InvalidOperationException("not resolved yet");
    public int MaxMessagesPerMinute { set => throw new NotSupportedException("this type has no limit (019 research R7)"); }
    public void Register(IServiceCollection services) => services.AddSingleton<IChannelType>(sp => recorder = new Recorder(Push.Channel(sp)));

    public FakeDevice Device(string name) => named.GetOrAdd(name, _ => Push.Add());
    public string TargetOf(string name) => Device(name).Target;
    public async Task AddedAsync(TestDb db, long channelId, string name)
    {
        var d = Device(name);
        await db.ExecAsync("INSERT INTO push_device (channel_id, endpoint, endpoint_hash, p256dh, auth, name) VALUES ($1, $2, $3, $4, $5, 'Test')",
            channelId, d.Address, Base64Url.DecodeFromChars(d.Target), Base64Url.DecodeFromChars(d.P256dh), Base64Url.DecodeFromChars(d.Auth));
    }

    readonly ConcurrentDictionary<string, int> failures = new();
    public void FailTemporarily(string name, int times)
    {
        var (address, target) = (Device(name).Address, TargetOf(name));
        if (failures.TryAdd(target, times))
            Recorder.Before.Add((t, _) =>
            {
                if (t != target) return Task.CompletedTask;
                if (failures[target]-- > 0) Push.Answers[address] = HttpStatusCode.TooManyRequests;
                else Push.Answers.TryRemove(address, out var _);
                return Task.CompletedTask;
            });
        else failures[target] = times;
    }
    public void RejectPermanently(string name) => Push.Answers[Device(name).Address] = HttpStatusCode.Gone;
    public void PoisonMessage(string name) => Push.Answers[Device(name).Address] = HttpStatusCode.BadRequest;
    public bool Outage { get => Push.Throw is not null; set => Push.Throw = value ? new HttpRequestException("down") : null; }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
