using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Xunit;
using static InTheKnow.Tests.LinkIdentityTests;

namespace InTheKnow.Tests;

// specs/019 contracts/api.md and research R3, R4: turning a device on, keeping it with its session, and stopping it.
public class DeviceTests
{
    static CancellationToken Ct => TestContext.Current.CancellationToken;
    static readonly string Url = MtLink();

    sealed class Host(DeliveryHost d, PushUnderTest push) : IAsyncDisposable
    {
        public DeliveryHost D => d;
        public FakePush Push => push.Push;
        public SignedIn S1 => d.S1;

        public static async Task<Host> CreateAsync(params IChannelUnderTest[] more)
        {
            var push = new PushUnderTest();
            return new(await DeliveryHost.CreateAsync([.. more, push]), push);
        }

        // Another session of the same account, as on a second device.
        public Task<SignedIn> SecondSessionAsync(SignedIn who) => d.H.SignInViaAsync("password", who.Email);

        public async Task<long> TurnOnAsync(SignedIn who, FakeDevice device)
        {
            var r = await d.PostAsync(who, "/api/me/devices", device.Body);
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            return JsonNode.Parse(await r.Content.ReadAsStringAsync(Ct))!["id"]!.GetValue<long>();
        }

        public async Task<bool> LinkAsync(SignedIn who, FakeDevice device)
        {
            var r = await d.PostAsync(who, "/api/me/devices/link", device.Body);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            return JsonNode.Parse(await r.Content.ReadAsStringAsync(Ct))!["linked"]!.GetValue<bool>();
        }

        public async Task<List<JsonNode>> ListAsync(SignedIn who) => [.. (await who.JsonAsync("/api/me/channels"))["items"]!.AsArray().Select(i => i!)];

        public async Task<List<long>> IdsAsync() =>
            [.. (await d.Db.RowsAsync("SELECT id FROM channel WHERE type = 'web-push' ORDER BY id")).Select(r => (long)r[0]!)];

        // A device whose session ended through disuse.
        public Task LapseAsync(SignedIn who) => d.Db.ExecAsync("UPDATE session SET last_used_at = $2 WHERE id = $1", who.SessionId, d.Now - TimeSpan.FromDays(31));
        public Task CleanAsync() => d.H.Factory.Services.GetService(typeof(Accounts)) is Accounts a ? a.CleanupAsync(d.Now, Ct) : throw new InvalidOperationException();

        // Records changes and returns the devices that got a notification about them.
        public async Task<List<FakeDevice>> ChangeAsync(string fixture = "mt-nl-edited.ics")
        {
            await d.NotifyAsync(3);
            Push.Received.Clear();
            await d.RecordChangesAsync(Url, fixture);
            await d.AdvanceAndNotifyAsync(d.Window, 3);
            return [.. Push.Received.Select(p => p.Device)];
        }

        public ValueTask DisposeAsync() => d.DisposeAsync();
    }

    static async Task Expect(HttpResponseMessage r, HttpStatusCode status, string? reason = null) =>
        Assert.Equal((status, reason), (r.StatusCode, reason is null ? null : await TestHost.ReasonAsync(r)));

    [Fact]
    public async Task TurnOnAndGetAChange()
    {
        await using var h = await Host.CreateAsync();
        await h.D.SubscribeAsync(h.S1, Url);
        var phone = h.Push.Add();
        h.S1.Client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Mobile Safari/537.36");
        var r = await h.D.PostAsync(h.S1, "/api/me/devices", phone.Body);
        var text = await r.Content.ReadAsStringAsync(Ct);
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var c = JsonNode.Parse(text)!;
        Assert.Equal(("web-push", "Chrome on Android", "active", true, false), (c["type"]!.GetValue<string>(), c["target"]!.GetValue<string>(),
            c["status"]!.GetValue<string>(), c["current"]!.GetValue<bool>(), c["accountAddress"]!.GetValue<bool>()));

        // FR-004: the first notification comes at once and shows that it works.
        await h.D.NotifyAsync(1);
        Assert.Equal("Notifications work", Assert.Single(h.Push.Received).Notification["title"]!.GetValue<string>());

        Assert.Equal([phone], await h.ChangeAsync());
        Assert.Contains("timetable changes", h.Push.Received.Single().Notification["title"]!.GetValue<string>());

        // FR-022: no response holds the address, its hash or a key.
        var id = c["id"]!.GetValue<long>();
        foreach (var body in new[]
        {
            text, (await h.S1.JsonAsync("/api/me/channels")).ToJsonString(),
            await (await h.D.PostAsync(h.S1, $"/api/me/channels/{id}/pause")).Content.ReadAsStringAsync(Ct),
            await (await h.D.PostAsync(h.S1, $"/api/me/channels/{id}/resume")).Content.ReadAsStringAsync(Ct),
            await (await h.D.PostAsync(h.S1, "/api/me/devices/link", phone.Body)).Content.ReadAsStringAsync(Ct),
            await h.S1.Client.GetStringAsync("/api/me/channel-types", Ct),
        })
            foreach (var secret in new[] { "googleapis", phone.Target, phone.Auth, phone.P256dh, FakePush.Key }) Assert.DoesNotContain(secret, body);
        // Nor does a log line (SC-006).
        foreach (var line in h.D.H.Logs.Lines)
            foreach (var secret in new[] { phone.Address, phone.Target, phone.Auth, phone.P256dh, FakePush.Key }) Assert.DoesNotContain(secret, line);
    }

    [Fact]
    public async Task TurnOnAgainIsTheSameDevice()
    {
        await using var h = await Host.CreateAsync();
        var phone = h.Push.Add();
        var id = await h.TurnOnAsync(h.S1, phone);
        Assert.Equal(id, await h.TurnOnAsync(h.S1, phone));
        var moved = h.Push.Add();
        Assert.Equal(id, await h.TurnOnAsync(h.S1, moved)); // the same session with a new address
        Assert.Equal([id], await h.IdsAsync());

        // Paused or gone, turning on again makes it active.
        await Expect(await h.D.PostAsync(h.S1, $"/api/me/channels/{id}/pause"), HttpStatusCode.OK);
        await h.TurnOnAsync(h.S1, moved);
        Assert.Equal("active", (await h.ListAsync(h.S1)).Single()["status"]!.GetValue<string>());

        // FR-004: the first notifications count as tests, at most 5 a day.
        for (var i = 0; i < 4; i++) await h.TurnOnAsync(h.S1, moved);
        Assert.Equal(5, await h.D.Db.ScalarAsync("SELECT count(*) FROM channel_message"));
    }

    // FR-019.
    [Fact]
    public async Task ADeviceHasOneAccount()
    {
        await using var h = await Host.CreateAsync();
        var phone = h.Push.Add();
        await h.TurnOnAsync(h.S1, phone);
        await h.TurnOnAsync(h.D.S2, phone);
        Assert.Empty(await h.ListAsync(h.S1));
        Assert.True((await h.ListAsync(h.D.S2)).Single()["current"]!.GetValue<bool>());

        // Only using it while signed in to another account ends it too, without turning it on there.
        Assert.False(await h.LinkAsync(h.D.S3, phone));
        Assert.Empty(await h.IdsAsync());
    }

    // FR-003a: 5 devices, and addresses do not count.
    [Fact]
    public async Task Limits()
    {
        await using var h = await Host.CreateAsync(await EmailUnderTest.CreateAsync());
        for (var i = 0; i < 5; i++) await h.D.AddActiveChannelAsync(h.S1, $"{i}@example.nl", "email");
        for (var i = 0; i < 5; i++) await h.TurnOnAsync(await h.SecondSessionAsync(h.S1), h.Push.Add());
        await Expect(await h.D.PostAsync(h.S1, "/api/me/devices", h.Push.Add().Body), HttpStatusCode.Conflict, "channel_limit");
        Assert.Equal(5, (await h.IdsAsync()).Count);
        await Expect(await h.D.PostAsync(h.S1, "/api/me/channels", new { type = "email", target = "x@example.nl" }), HttpStatusCode.Conflict, "channel_limit");
    }

    [Fact]
    public async Task Refusals()
    {
        await using var h = await Host.CreateAsync();
        var phone = h.Push.Add();
        foreach (var path in new[] { "/api/me/devices", "/api/me/devices/link" })
        {
            await Expect(await h.D.PostAsync(h.S1, path, new { }), HttpStatusCode.BadRequest, "invalid_device");
            await Expect(await h.D.PostAsync(h.S1, path, new { endpoint = 1, p256dh = phone.P256dh, auth = phone.Auth }), HttpStatusCode.BadRequest, "invalid_device");
            await Expect(await h.D.PostAsync(h.S1, path, new { endpoint = "https://example.com/x", p256dh = phone.P256dh, auth = phone.Auth }), HttpStatusCode.BadRequest, "unknown_push_service");
        }
        await Expect(await h.D.PostAsync(h.S1, "/api/me/channels", new { type = "web-push", target = phone.Address }), HttpStatusCode.BadRequest, "invalid_type");
        Assert.Empty(await h.IdsAsync());
        var id = await h.TurnOnAsync(h.S1, phone);
        await Expect(await h.D.PostAsync(h.S1, $"/api/me/channels/{id}/confirmation"), HttpStatusCode.Conflict, "invalid_status");
    }

    // FR-025: without a key nothing is offered and nothing can be turned on.
    [Fact]
    public async Task NotConfigured()
    {
        await using var h = await ApiHost.CreateAsync();
        var s = await h.SignInAsync();
        Assert.Equal("""{"items":[]}""", (await s.JsonAsync("/api/me/channel-types")).ToJsonString());
        foreach (var path in new[] { "/api/me/devices", "/api/me/devices/link" })
            await Expect(await s.Client.PostJsonAsync(path, FakeDevice.New().Body), HttpStatusCode.ServiceUnavailable, "type_unavailable");
        var admin = await h.SignInAsync(admin: true, secondFactor: true);
        Assert.Equal([("email", false), ("web-push", false)], (await admin.JsonAsync("/api/admin/channel-types"))["items"]!.AsArray()
            .Select(t => (t!["type"]!.GetValue<string>(), t["configured"]!.GetValue<bool>())));
    }

    [Fact]
    public async Task ConfiguredTypeCarriesThePublicKey()
    {
        await using var h = await ApiHost.CreateAsync(FakePush.Settings);
        var type = Assert.Single((await (await h.SignInAsync()).JsonAsync("/api/me/channel-types"))["items"]!.AsArray())!;
        var expected = FakeDevice.New();
        Assert.Equal(("web-push", 87), (type["type"]!.GetValue<string>(), type["publicKey"]!.GetValue<string>().Length));
        Assert.Null(WebPushChannel.Parse(expected.Address, type["publicKey"]!.GetValue<string>(), expected.Auth).Error); // a point on the curve
    }

    // US3-2: from another device of the account.
    [Fact]
    public async Task ManageFromAnotherSession()
    {
        await using var h = await Host.CreateAsync();
        await h.D.SubscribeAsync(h.S1, Url);
        var (phone, tablet) = (h.Push.Add(), h.Push.Add());
        var id = await h.TurnOnAsync(h.S1, phone);
        var other = await h.SecondSessionAsync(h.S1);
        await h.TurnOnAsync(other, tablet);
        Assert.Equal([false, true], (await h.ListAsync(other)).Select(c => c["current"]!.GetValue<bool>()));

        await h.D.NotifyAsync(1);
        h.Push.Received.Clear();
        await Expect(await h.D.PostAsync(other, $"/api/me/channels/{id}/test"), HttpStatusCode.Accepted);
        await h.D.NotifyAsync(1);
        Assert.Same(phone, Assert.Single(h.Push.Received).Device);

        await Expect(await h.D.PostAsync(other, $"/api/me/channels/{id}/pause"), HttpStatusCode.OK);
        Assert.Equal([tablet], await h.ChangeAsync());
        await Expect(await h.D.PostAsync(other, $"/api/me/channels/{id}/resume"), HttpStatusCode.OK);
        Assert.Equal(2, (await h.ChangeAsync("mt-nl.ics")).Count);
        await Expect(await other.Client.DeleteAsync($"/api/me/channels/{id}", Ct), HttpStatusCode.NoContent);
        Assert.Equal([tablet], await h.ChangeAsync());

        // Removed on purpose: opening the app there does not bring it back (research R4), and the session stays.
        Assert.False(await h.LinkAsync(h.S1, phone));
        Assert.Single(await h.IdsAsync());
    }

    public static TheoryData<string> Ways =>
        ["signOut", "endOther", "everywhere", "changePassword", "reset", "twoFactorOff", "twoFactorOffByAdmin", "disable", "delete", "removeMethod"];

    // FR-017, FR-018, SC-005: three devices of one account (this session's, another session's, and one whose session had
    // lapsed) and which are left after each way to end sessions.
    [Theory, MemberData(nameof(Ways))]
    public async Task EndingSessionsStopsDevices(string way)
    {
        await using var h = await Host.CreateAsync(way == "reset" ? [await EmailUnderTest.CreateAsync()] : []);
        var db = h.D.Db;
        await h.D.SubscribeAsync(h.S1, Url);
        var other = await h.SecondSessionAsync(h.S1);
        var lapsed = await h.SecondSessionAsync(h.S1);
        var (mine, theirs, old) = (h.Push.Add(), h.Push.Add(), h.Push.Add());
        await h.TurnOnAsync(h.S1, mine);
        await h.TurnOnAsync(other, theirs);
        await h.TurnOnAsync(lapsed, old);
        await h.LapseAsync(lapsed);
        await h.CleanAsync();
        Assert.Equal(3, (await h.ChangeAsync()).Count); // US4-3: disuse stops nothing

        await db.ExecAsync("UPDATE session SET reauthenticated_at = $1", h.D.Now);
        var admin = await h.D.H.SignInAsync(admin: true, secondFactor: true);
        if (way.StartsWith("twoFactor", StringComparison.Ordinal))
            await db.ExecAsync("INSERT INTO two_factor (account_id, secret, enabled_at) VALUES ($1, $2, $3)", h.S1.AccountId, new byte[20], h.D.Now);
        var c = h.S1.Client;
        var response = way switch
        {
            "signOut" => await c.PostAsync("/api/auth/sign-out", null, Ct),
            "endOther" => await c.DeleteAsync($"/api/me/sessions/{other.SessionId}", Ct),
            "everywhere" => await c.PostAsync("/api/auth/sign-out-everywhere", null, Ct),
            "changePassword" => await c.PutAsJsonAsync("/api/me/password", new { password = "another-long-password" }, Ct),
            "reset" => await ResetAsync(h),
            "twoFactorOff" => await c.DeleteAsync("/api/me/2fa", Ct),
            "twoFactorOffByAdmin" => await admin.Client.DeleteAsync($"/api/admin/accounts/{h.S1.AccountId}/2fa", Ct),
            "disable" => await admin.Client.PostAsync($"/api/admin/accounts/{h.S1.AccountId}/disable", null, Ct),
            "delete" => await c.DeleteAsync("/api/me", Ct),
            _ => null,
        };
        if (response is null)
        {
            await db.ExecAsync("INSERT INTO sign_in_method (account_id, type, key, created_at) VALUES ($1, 'test', 'k', now())", h.S1.AccountId);
            await db.ExecAsync("DELETE FROM sign_in_method WHERE account_id = $1 AND type = 'password'", h.S1.AccountId); // its sessions go by the database
        }
        else Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode} {await response.Content.ReadAsStringAsync(Ct)}");

        FakeDevice[] left = way switch
        {
            "signOut" => [theirs, old],
            "endOther" => [mine, old],
            "changePassword" or "twoFactorOff" => [mine], // this session stays signed in
            "removeMethod" => [old],
            _ => [],
        };
        Assert.Equal(left.Length, (await h.IdsAsync()).Count);
        Assert.Equal(left.Length, await db.ScalarAsync("SELECT count(*) FROM push_device"));
        if (way != "delete") Assert.Equal(left.Select(d => d.Address).Order(), (await h.ChangeAsync("mt-nl.ics")).Select(d => d.Address).Order());
    }

    static async Task<HttpResponseMessage> ResetAsync(Host h)
    {
        await h.D.H.Client.PostJsonAsync("/api/auth/password-reset", new { email = h.S1.Email });
        await h.D.NotifyAsync(5);
        var link = SignUpTests.Mails(h.D, "reset").Single().Message.Link!;
        return await h.D.H.Client.PostJsonAsync("/api/auth/password-reset/complete", new { token = link[(link.IndexOf('=') + 1)..], password = "another-long-password" });
    }

    // FR-018, research R4: signing in again after disuse ties the device to the new session.
    [Fact]
    public async Task LinkAfterDisuse()
    {
        await using var h = await Host.CreateAsync();
        var phone = h.Push.Add();
        var id = await h.TurnOnAsync(h.S1, phone);
        await h.LapseAsync(h.S1);
        await h.CleanAsync();
        var again = await h.SecondSessionAsync(h.S1);
        Assert.False((await h.ListAsync(again)).Single()["current"]!.GetValue<bool>());
        Assert.True(await h.LinkAsync(again, phone));
        Assert.True((await h.ListAsync(again)).Single()["current"]!.GetValue<bool>());
        await again.Client.PostAsync("/api/auth/sign-out", null, Ct);
        Assert.Empty(await h.IdsAsync());
        Assert.NotEqual(0, id);
    }

    // Edge case: the browser changed the address by itself, which made the old one fail.
    [Fact]
    public async Task LinkWithANewAddress()
    {
        await using var h = await Host.CreateAsync();
        var phone = h.Push.Add();
        var id = await h.TurnOnAsync(h.S1, phone);
        await Expect(await h.D.PostAsync(h.S1, $"/api/me/channels/{id}/pause"), HttpStatusCode.OK);
        var second = h.Push.Add();
        Assert.True(await h.LinkAsync(h.S1, second));
        Assert.Equal("paused", (await h.ListAsync(h.S1)).Single()["status"]!.GetValue<string>()); // a pause stays a pause

        await h.D.Db.ExecAsync("UPDATE channel SET status = 'failing', failure_reason = 'device_gone' WHERE id = $1", id);
        Assert.True(await h.LinkAsync(h.S1, second));
        Assert.Equal("failing", (await h.ListAsync(h.S1)).Single()["status"]!.GetValue<string>()); // the same address is still gone
        Assert.True(await h.LinkAsync(h.S1, h.Push.Add()));
        Assert.Equal((id, "active"), ((await h.IdsAsync()).Single(), (await h.ListAsync(h.S1)).Single()["status"]!.GetValue<string>()));

        // A session without a device: nothing is turned on.
        Assert.False(await h.LinkAsync(h.D.S2, h.Push.Add()));
    }

    // FR-020: failing with a reason, nothing more is sent, deleted after 30 days unless it was turned on again.
    [Fact]
    public async Task ADeviceThatIsGone()
    {
        await using var h = await Host.CreateAsync();
        await h.D.SubscribeAsync(h.S1, Url);
        var phone = h.Push.Add();
        var id = await h.TurnOnAsync(h.S1, phone);
        await h.D.NotifyAsync(1);
        h.Push.Answers[phone.Address] = HttpStatusCode.Gone;
        Assert.Empty(await h.ChangeAsync());
        var c = (await h.ListAsync(h.S1)).Single();
        Assert.Equal(("failing", "device_gone"), (c["status"]!.GetValue<string>(), c["failureReason"]!.GetValue<string>()));
        Assert.All((await h.D.DeliveryStatusesAsync(id)).Values, s => Assert.Equal("expired", s.Status));
        var requests = h.Push.Requests;
        await h.ChangeAsync("mt-nl.ics");
        Assert.Equal(requests, h.Push.Requests);

        await h.D.Channels.CleanupAsync(h.D.Now + TimeSpan.FromDays(29), Ct);
        Assert.Single(await h.IdsAsync());
        h.Push.Answers.Clear();
        await h.TurnOnAsync(h.S1, phone);
        Assert.Equal([phone], await h.ChangeAsync());

        h.Push.Answers[phone.Address] = HttpStatusCode.Gone;
        await h.ChangeAsync("mt-nl.ics");
        await h.D.Channels.CleanupAsync(h.D.Now + TimeSpan.FromDays(31), Ct);
        Assert.Empty(await h.IdsAsync());
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) SamsungBrowser/29.0 Chrome/136.0.0.0 Mobile Safari/537.36", "Samsung Internet on Android")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_6 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Mobile/15E148", "InTheKnow app on iOS")]
    [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko)", "InTheKnow app")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:146.0) Gecko/20100101 Firefox/146.0", "Firefox on Windows")]
    [InlineData(null, "Unknown browser")]
    public void Names(string? userAgent, string name) => Assert.Equal(name, Devices.NameOf(userAgent));
}
