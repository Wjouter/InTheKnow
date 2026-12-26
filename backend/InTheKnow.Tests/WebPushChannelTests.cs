using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Time.Testing;
using Xunit;
using static InTheKnow.Tests.EmailChannelTests;

namespace InTheKnow.Tests;

// specs/019 research R1, R5, R6, R8: encryption, the sender's signature, what a service answers, and the text.
public class WebPushChannelTests
{
    static CancellationToken Ct => TestContext.Current.CancellationToken;
    static readonly TimeZoneInfo Amsterdam = TimeZoneInfo.FindSystemTimeZoneById("Europe/Amsterdam");

    // RFC 8291, appendix A.
    [Fact]
    public void TheExampleOfTheStandard()
    {
        var senderPublic = Base64Url.DecodeFromChars("BP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A8");
        using var sender = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new() { X = senderPublic[1..33], Y = senderPublic[33..65] },
            D = Base64Url.DecodeFromChars("yfWPiYE-n46HLnH0KqZOF1fJJU3MYrct3AELtAQ-oRw"),
        });
        var body = WebPushChannel.Encrypt("When I grow up, I want to be a watermelon"u8.ToArray(),
            Base64Url.DecodeFromChars("BCVxsr7N_eNgVRqvHtD0zTZsEc6-VV-JvLexhqUzORcxaOzi6-AYWXvTBHm4bjyPjs7Vd8pZGH6SRpkNtoIAiw4"),
            Base64Url.DecodeFromChars("BTBZMqHH6r4Tts7J_aSIgg"), sender, Base64Url.DecodeFromChars("DGv6ra1nlYgDCS1FRnbzlw"));
        Assert.Equal("DGv6ra1nlYgDCS1FRnbzlwAAEABBBP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A_"
            + "yl95bQpu6cVPTpK4Mqgkf1CXztLVBSt2Ks3oZwbuwXPXLWyouBWLVWGNWQexSgSxsj_Qulcy4a-fN", Base64Url.EncodeToString(body));
    }

    sealed class Fixture : IAsyncDisposable
    {
        public required TestDb Db { get; init; }
        public required WebPushChannel Channel { get; init; }
        public readonly FakePush Push = new();
        public readonly FakeTimeProvider Time = new(Harness.T0);
        long account;

        public static async Task<Fixture> CreateAsync()
        {
            var db = await TestDb.CreateAsync();
            var f = new Fixture { Db = db, Channel = null! };
            return new Fixture(f) { Db = db, Channel = new WebPushChannel(db.DataSource, TestDb.Offline([.. FakePush.Settings.Select(s => (s.Key, (string?)s.Value))]), f.Time, f.Push) };
        }

        Fixture() { }
        Fixture(Fixture f) => (Push, Time) = (f.Push, f.Time);

        public async Task<FakeDevice> AddAsync(string host = "fcm.googleapis.com", string? address = null)
        {
            if (account == 0) account = await TestHost.AccountAsync(Db.DataSource);
            var d = address is null ? Push.Add(host) : new FakeDevice(address);
            var id = await CheckerTests.ChannelAsync(Db, account, "active", Time.GetUtcNow(), d.Target, WebPushChannel.TypeName);
            await Db.ExecAsync("INSERT INTO push_device (channel_id, endpoint, endpoint_hash, p256dh, auth, name) VALUES ($1, $2, $3, $4, $5, 'Test')",
                id, d.Address, Base64Url.DecodeFromChars(d.Target), Base64Url.DecodeFromChars(d.P256dh), Base64Url.DecodeFromChars(d.Auth));
            return d;
        }

        public Task<SendResult> SendAsync(FakeDevice d, Message? m = null) => Channel.SendAsync(d.Target, m ?? EmailChannelTests.Test(), Ct);
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    // The request as RFC 8030, 8188 and 8292 ask for it; only the device can read the content (FR-021).
    [Fact]
    public async Task TheRequest()
    {
        await using var f = await Fixture.CreateAsync();
        var d = await f.AddAsync("web.push.apple.com");
        var change = View(1, "changed", "rooms", "D1.05", "D2.12", detected: f.Time.GetUtcNow() - TimeSpan.FromHours(1));
        Assert.Equal(SendStatus.Sent, (await f.SendAsync(d, Changes("en", Amsterdam, 0, Group(1, "Minor", new ChangeItem(change, false))))).Status);
        var (_, notification, request, body) = Assert.Single(f.Push.Received);
        Assert.Equal("Rooms changed: Robotics", notification["title"]!.GetValue<string>());
        Assert.Equal((HttpMethod.Post, "aes128gcm", "high", $"{23 * 3600}"), (request.Method, request.Content!.Headers.ContentEncoding.Single(),
            request.Headers.GetValues("Urgency").Single(), request.Headers.GetValues("TTL").Single()));
        Assert.DoesNotContain("Robotics", Encoding.UTF8.GetString(body));

        var parts = request.Headers.GetValues("Authorization").Single().Split("vapid t=", 2)[1].Split(", k=");
        Assert.Equal(f.Channel.PublicKey, parts[1]);
        var jwt = parts[0].Split('.');
        var point = Base64Url.DecodeFromChars(parts[1]);
        using var verify = ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new() { X = point[1..33], Y = point[33..65] } });
        Assert.True(verify.VerifyData(Encoding.ASCII.GetBytes($"{jwt[0]}.{jwt[1]}"), Base64Url.DecodeFromChars(jwt[2]), HashAlgorithmName.SHA256));
        var claims = JsonNode.Parse(Base64Url.DecodeFromChars(jwt[1]))!;
        Assert.Equal(("https://web.push.apple.com", Public), (claims["aud"]!.GetValue<string>(), claims["sub"]!.GetValue<string>()));
        var left = DateTimeOffset.FromUnixTimeSeconds(claims["exp"]!.GetValue<long>()) - f.Time.GetUtcNow();
        Assert.InRange(left, TimeSpan.FromMinutes(1), TimeSpan.FromHours(24)); // RFC 8292: at most 24 hours

        // A new key and salt every time.
        await f.SendAsync(d);
        await f.SendAsync(d);
        var bodies = new List<string>();
        foreach (var p in f.Push.Received) bodies.Add(Convert.ToHexString(p.Body[..86]));
        Assert.Equal(3, bodies.Distinct().Count());
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, SendStatus.Sent, null)]
    [InlineData(HttpStatusCode.NotFound, SendStatus.TargetRejected, "device_gone")]
    [InlineData(HttpStatusCode.Gone, SendStatus.TargetRejected, "device_gone")]
    [InlineData(HttpStatusCode.TooManyRequests, SendStatus.TargetFailed, "push_429")]
    [InlineData(HttpStatusCode.Forbidden, SendStatus.TargetFailed, "push_403")]
    [InlineData(HttpStatusCode.Found, SendStatus.TargetFailed, "push_302")] // no redirect is followed (FR-023)
    [InlineData(HttpStatusCode.BadGateway, SendStatus.TargetFailed, "push_502")]
    internal async Task Answers(HttpStatusCode status, SendStatus expected, string? reason)
    {
        await using var f = await Fixture.CreateAsync();
        var d = await f.AddAsync();
        f.Push.Answers[d.Address] = status;
        Assert.Equal(new SendResult(expected, reason), await f.SendAsync(d));
    }

    // One service that is down is left alone for a minute; the others are not affected.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AServiceThatIsDown(bool answers)
    {
        await using var f = await Fixture.CreateAsync();
        var (a, b, other) = (await f.AddAsync(), await f.AddAsync(), await f.AddAsync("updates.push.services.mozilla.com"));
        if (answers) f.Push.Answers[a.Address] = HttpStatusCode.ServiceUnavailable;
        else f.Push.Throw = new HttpRequestException("down");
        Assert.Equal(new SendResult(SendStatus.TargetFailed, answers ? "push_503" : "push_unreachable"), await f.SendAsync(a));
        f.Push.Throw = null;
        Assert.Equal(new SendResult(SendStatus.TargetFailed, "push_unreachable"), await f.SendAsync(b));
        Assert.Equal(1, f.Push.Requests);
        Assert.Equal(SendStatus.Sent, (await f.SendAsync(other)).Status);
        f.Time.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(SendStatus.Sent, (await f.SendAsync(b)).Status);
    }

    // A device that is no longer there, and one whose stored address is not on the list (any more): nothing is contacted.
    [Fact]
    public async Task NothingIsSentToAnUnknownAddress()
    {
        await using var f = await Fixture.CreateAsync();
        Assert.Equal(new SendResult(SendStatus.TargetRejected, "device_gone"), await f.SendAsync(FakeDevice.New()));
        Assert.Equal(new SendResult(SendStatus.TargetRejected, "unknown_push_service"), await f.SendAsync(await f.AddAsync(address: "https://push.example.com/x")));
        Assert.Equal(0, f.Push.Requests);
    }

    [Theory]
    [InlineData("https://fcm.googleapis.com/fcm/send/abc", null)]
    [InlineData("https://web.push.apple.com/abc", null)]
    [InlineData("https://updates.push.services.mozilla.com/wpush/v2/abc", null)]
    [InlineData("https://db5p.notify.windows.com/w/?token=abc", null)]
    [InlineData("https://fcm.googleapis.com:8443/x", "unknown_push_service")]
    [InlineData("https://fcm.googleapis.com.example.com/x", "unknown_push_service")]
    [InlineData("https://evilpush.apple.com/x", "unknown_push_service")]
    [InlineData("https://push.apple.com.example.com/x", "unknown_push_service")]
    [InlineData("https://127.0.0.1/x", "unknown_push_service")]
    [InlineData("https://localhost/x", "unknown_push_service")]
    [InlineData("http://fcm.googleapis.com/x", "invalid_device")]
    [InlineData("https://user@fcm.googleapis.com/x", "invalid_device")]
    [InlineData("https://fcm.googleapis.com/x#y", "invalid_device")]
    [InlineData("/x", "invalid_device")]
    [InlineData("", "invalid_device")]
    [InlineData(null, "invalid_device")]
    public void Addresses(string? address, string? error)
    {
        var d = FakeDevice.New();
        Assert.Equal(error, WebPushChannel.Parse(address, d.P256dh, d.Auth).Error);
    }

    [Fact]
    public void Keys()
    {
        var d = FakeDevice.New();
        var offCurve = Base64Url.EncodeToString([4, .. new byte[64]]);
        foreach (var (p256dh, auth) in new (string?, string?)[] { (null, d.Auth), (d.P256dh, null), ("", d.Auth), (d.P256dh, ""), (offCurve, d.Auth),
                     (d.P256dh[..40], d.Auth), (d.P256dh, d.Auth[..10]), ("not base64!", d.Auth) })
            Assert.Equal("invalid_device", WebPushChannel.Parse(d.Address, p256dh, auth).Error);
        Assert.Equal("invalid_device", WebPushChannel.Parse("https://fcm.googleapis.com/" + new string('x', 2048), d.P256dh, d.Auth).Error);
    }

    static (string Title, string Body, string Path, int Bytes) Text(Message m)
    {
        var bytes = WebPushChannel.Payload(m);
        var n = JsonNode.Parse(bytes)!;
        Assert.Equal(m.Language, n["lang"]!.GetValue<string>());
        return (n["title"]!.GetValue<string>(), n["body"]!.GetValue<string>(), n["path"]!.GetValue<string>(), bytes.Length);
    }

    static Message One(string language, ChangeItem item) => Changes(language, Amsterdam, 0, Group(1, "Minor robotics", item));

    static ChangeItem Item(ChangeView v, bool low = false) => new(v, low);

    static JsonObject Event(string name, JsonObject fields) => new() { ["name"] = name, ["start"] = "2026-10-06T06:30:00Z", ["end"] = "2026-10-06T08:00:00Z", ["fields"] = fields };

    // contracts/device.md § Message, "One change".
    [Fact]
    public void OneChange()
    {
        Assert.Equal(("Rooms changed: Robotics", "AL00.A1.38 → AL00.A1.20\nTue 6 Oct 08:30–10:00\nMinor robotics", "/changes/1"), Three(One("en", Room)));
        Assert.Equal(("Lokalen gewijzigd: Robotics", "AL00.A1.38 → AL00.A1.20\ndi 6 okt 08:30–10:00\nMinor robotics", "/changes/1"), Three(One("nl", Room)));
        Assert.Equal(("Time changed: Robotics", "Tue 6 Oct 08:30–10:00 → 09:30–11:00\nMinor robotics", "/changes/3"), Three(One("en", Time)));
        var otherDay = View(4, "changed", "time", RangeOf("2026-10-06T06:30:00Z", "2026-10-06T08:00:00Z"), RangeOf("2026-10-07T06:30:00Z", "2026-10-07T08:00:00Z"));
        Assert.Equal("Tue 6 Oct 08:30–10:00 → Wed 7 Oct 08:30–10:00\nMinor robotics", Three(One("en", Item(otherDay))).Item2);
        Assert.Equal(("Status changed: Robotics", "tentative → confirmed\nTue 6 Oct 08:30–10:00\nMinor robotics · low priority", "/changes/2"), Three(One("en", Status)));
        var removed = View(8, "removed", null, Event("Robotics", new JsonObject { ["rooms"] = new JsonArray("D1.05") }), null);
        Assert.Equal(("Removed: Robotics", "Tue 6 Oct 08:30–10:00\nD1.05\nMinor robotics", "/changes/8"), Three(One("en", Item(removed))));
        var added = View(9, "added", null, null, Event("Robotics", []));
        Assert.Equal(("Added: Robotics", "Tue 6 Oct 08:30–10:00\nMinor robotics", "/changes/9"), Three(One("en", Item(added)))); // no room known: no line for it
        var detail = View(10, "changed", "details.Exam form", "Written", "Oral");
        Assert.Equal(("Exam form changed: Robotics", "Written → Oral"), (Three(One("en", Item(detail))).Item1, Three(One("en", Item(detail))).Item2.Split('\n')[0]));

        static (string, string, string) Three(Message m) => (Text(m).Title, Text(m).Body, Text(m).Path);
    }

    // FR-006, "Several changes": what changed on a line each, soonest first, low priority last, equal lines together.
    [Fact]
    public void SeveralChanges()
    {
        ChangeItem Later(ChangeItem i, int days, long id) => i with { Change = i.Change with { Id = id, EventStartsAt = i.Change.EventStartsAt.AddDays(days) } };
        var teachers = Item(View(20, "changed", "teachers", new JsonArray("J. Jansen"), new JsonArray("P. de Vries"), name: "Statistics"));
        var added = Item(View(21, "added", null, null, Event("Workshop", []), name: "Workshop"));
        var m = Changes("en", Amsterdam, 0, Group(1, "Minor robotics", Status, Later(teachers, 9, 20), Later(added, 8, 21), Room, Later(Room, 7, 5), Time));
        var t = Text(m);
        Assert.Equal(("6 timetable changes – Minor robotics", "/changes"), (t.Title, t.Path));
        Assert.Equal(
        [
            "Robotics: AL00.A1.38 → AL00.A1.20 (2×)",
            "Robotics: Tue 6 Oct 08:30–10:00 → 09:30–11:00",
            "Workshop: added, Tue 6 Oct 08:30–10:00",
            "Statistics: teachers J. Jansen → P. de Vries",
            "Robotics: status tentative → confirmed",
        ], t.Body.Split('\n'));

        var many = Enumerable.Range(1, 12).Select(i => Item(View(i, "changed", "rooms", "D1.05", "D2.12", name: $"Lesson {i}"))).ToArray();
        var lines = Text(Changes("nl", Amsterdam, 30, Group(1, "Minor", many))).Body.Split('\n');
        Assert.Equal((11, "Lesson 1: D1.05 → D2.12", "en nog 32 wijzigingen"), (lines.Length, lines[0], lines[^1]));
        Assert.Equal("12 timetable changes in 2 calendars", Text(Changes("en", Amsterdam, 0, Group(1, "A", many[..6]), Group(2, "B", many[6..]))).Title);
    }

    [Theory]
    [InlineData("en", "Notifications work", "Timetable changes will appear here.")]
    [InlineData("nl", "Meldingen werken", "Roosterwijzigingen verschijnen hier.")]
    public void TestMessage(string language, string title, string body)
    {
        var t = Text(EmailChannelTests.Test(language));
        Assert.Equal((title, body, "/notifications"), (t.Title, t.Body, t.Path));
    }

    // FR-008: whatever the school writes, the message fits in 4 KB, stays readable, and is plain text on its own line.
    [Theory]
    [InlineData("a")]
    [InlineData("word ")]
    [InlineData("👩‍👩‍👧‍👦")]
    [InlineData("漢")]
    [InlineData("\"\\")]
    [InlineData("\u0001")]
    [InlineData("<b>&\n")]
    public void LongAndOddText(string piece)
    {
        var text = "Start " + string.Concat(Enumerable.Repeat(piece, 400));
        var item = Item(View(1, "changed", "details." + text, text, text + "!", name: text), true);
        // Every line different, so none are taken together.
        var many = Enumerable.Range(0, 50).Select(i => Item(View(i, "changed", "description", $"{i} {text}", text, name: text))).ToArray();
        foreach (var m in new[] { One("en", item), Changes("nl", Amsterdam, 5, Group(1, text, many)) })
        {
            var t = Text(m);
            Assert.InRange(t.Bytes, 1, 3993);
            Assert.InRange(t.Body.Split('\n').Length, 1, 11);
            Assert.DoesNotContain('\uFFFD', t.Title + t.Body);
            Assert.DoesNotContain(t.Title + t.Body, c => char.IsControl(c) && c != '\n');
        }
        Assert.Contains("Start", Text(One("en", item)).Title);
    }

    [Fact]
    public void Cutting()
    {
        Assert.Equal("short", WebPushChannel.Cut(" short ", 5));
        Assert.Equal("one two…", WebPushChannel.Cut("one two three", 10));
        Assert.Equal("abcdefghi…", WebPushChannel.Cut("abcdefghijklm", 10));
        Assert.Equal("ab…", WebPushChannel.Cut("ab👩‍👩‍👧‍👦cd", 8)); // never half a character
    }
}
