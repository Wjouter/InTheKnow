using System.Buffers.Text;
using Npgsql;

namespace InTheKnow;

// Turning on notifications for a device and keeping it tied to its session (specs/019 contracts/api.md, research R3, R4).
// Pausing, testing and removing are Channels', the same as for an email address.
sealed class Devices(NpgsqlDataSource db, IEnumerable<IChannelType> types, Channels channels, TimeProvider time)
{
    bool Configured => types.Any(t => t is { Name: WebPushChannel.TypeName, Configured: true });

    // FR-004: active at once, because the permission and the sign-in on this same device are the consent. The entry that this
    // session or this address already had is reused, so a device is never listed twice; on another account it ends (FR-019).
    public async Task<ChannelResult> TurnOnAsync(long accountId, long sessionId, PushSubscription s, string? userAgent, CancellationToken ct)
    {
        if (!Configured) return new(null, "type_unavailable");
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        if (!await LockAsync(conn, tx, sessionId, s, ct)) return new(null, "not_found"); // signed out meanwhile
        var now = time.GetUtcNow();
        long id;
        if (await FindAsync(conn, tx, accountId, sessionId, s, ct) is { } found)
        {
            id = found.Id;
            await UpdateAsync(conn, tx, id, sessionId, s, ct);
            await ActivateAsync(conn, tx, id, now, ct);
        }
        else
        {
            try
            {
                id = (long)(await ScalarAsync(conn, tx, """
                    INSERT INTO channel (subscriber, type, target, status, status_since, activated_at, unsubscribe_token, created_at)
                    VALUES ($1, $2, $3, 'active', $4, $4, $5, $4) RETURNING id
                    """, ct, accountId, WebPushChannel.TypeName, Target(s), now, Channels.NewToken()))!;
            }
            catch (PostgresException e) when (e is { SqlState: PostgresErrorCodes.CheckViolation, ConstraintName: "channel_limit" }) { return new(null, "channel_limit"); }
            await ScalarAsync(conn, tx, """
                INSERT INTO push_device (channel_id, session_id, endpoint, endpoint_hash, p256dh, auth, name) VALUES ($1, $2, $3, $4, $5, $6, $7)
                """, ct, id, sessionId, s.Endpoint.AbsoluteUri, s.Hash, s.P256dh, s.Auth, NameOf(userAgent));
        }
        await channels.QueueFirstTestAsync(conn, tx, id, now, ct);
        await tx.CommitAsync(ct);
        return new((await channels.ListAsync(accountId, ct)).SingleOrDefault(c => c.Id == id), null);
    }

    // research R4: called by a browser that has a subscription. Never turns anything on: a device that was removed elsewhere
    // stays removed. True when this account has the device.
    public async Task<(bool Linked, string? Error)> LinkAsync(long accountId, long sessionId, PushSubscription s, CancellationToken ct)
    {
        if (!Configured) return (false, "type_unavailable");
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        if (!await LockAsync(conn, tx, sessionId, s, ct)) return (false, null);
        var found = await FindAsync(conn, tx, accountId, sessionId, s, ct);
        if (found is { } device)
        {
            await UpdateAsync(conn, tx, device.Id, sessionId, s, ct);
            // The browser changed its address by itself, which is why the old one failed.
            if (!device.SameAddress && device.Status == "failing") await ActivateAsync(conn, tx, device.Id, time.GetUtcNow(), ct);
        }
        await tx.CommitAsync(ct); // also without a device: another account's may have ended
        return (found is not null, null);
    }

    static string Target(PushSubscription s) => Base64Url.EncodeToString(s.Hash);

    // Two requests for one address or one session run one after the other. False when the session is gone.
    static async Task<bool> LockAsync(NpgsqlConnection conn, NpgsqlTransaction tx, long sessionId, PushSubscription s, CancellationToken ct)
    {
        await ScalarAsync(conn, tx, "SELECT pg_advisory_xact_lock(hashtext('device:' || $1))", ct, Target(s));
        return await ScalarAsync(conn, tx, "SELECT 1 FROM session WHERE id = $1 FOR UPDATE", ct, sessionId) is not null;
    }

    // This account's entry for the address, else for the session. Every other entry for either is removed.
    static async Task<(long Id, string Status, bool SameAddress)?> FindAsync(NpgsqlConnection conn, NpgsqlTransaction tx, long accountId, long sessionId,
                                                                            PushSubscription s, CancellationToken ct)
    {
        await using var find = Command(conn, tx, """
            SELECT ch.id, ch.status, d.endpoint_hash = $2 FROM push_device d JOIN channel ch ON ch.id = d.channel_id
            WHERE ch.subscriber = $1 AND (d.endpoint_hash = $2 OR d.session_id = $3) ORDER BY d.endpoint_hash = $2 DESC LIMIT 1
            """, accountId, s.Hash, sessionId);
        (long, string, bool)? found;
        await using (var r = await find.ExecuteReaderAsync(ct))
            found = await r.ReadAsync(ct) ? (r.GetInt64(0), r.GetString(1), r.GetBoolean(2)) : null;
        await ScalarAsync(conn, tx, "DELETE FROM push_device WHERE (endpoint_hash = $1 OR session_id = $2) AND channel_id <> $3",
            ct, s.Hash, sessionId, found?.Item1 ?? 0L);
        return found;
    }

    static async Task UpdateAsync(NpgsqlConnection conn, NpgsqlTransaction tx, long id, long sessionId, PushSubscription s, CancellationToken ct)
    {
        await ScalarAsync(conn, tx, "UPDATE push_device SET session_id = $2, endpoint = $3, endpoint_hash = $4, p256dh = $5, auth = $6 WHERE channel_id = $1",
            ct, id, sessionId, s.Endpoint.AbsoluteUri, s.Hash, s.P256dh, s.Auth);
        await ScalarAsync(conn, tx, "UPDATE channel SET target = $2 WHERE id = $1", ct, id, Target(s));
    }

    static Task ActivateAsync(NpgsqlConnection conn, NpgsqlTransaction tx, long id, DateTimeOffset now, CancellationToken ct) =>
        ScalarAsync(conn, tx, """
            UPDATE channel SET status = 'active', status_since = $2, activated_at = $2, failure_reason = NULL, failed_attempts = 0, next_attempt_at = NULL
            WHERE id = $1 AND status <> 'active'
            """, ct, id, now);

    // Like a session's name (004). Opened from the Home Screen, an iPhone or iPad does not name a browser, and an iPad says it
    // is a Mac.
    internal static string NameOf(string? userAgent) => SignIn.Device(userAgent) switch
    {
        "Unknown browser on iOS" => "InTheKnow app on iOS",
        "Unknown browser on macOS" => "InTheKnow app",
        var name => name,
    };

    static NpgsqlCommand Command(NpgsqlConnection conn, NpgsqlTransaction tx, string sql, params object[] args)
    {
        var cmd = new NpgsqlCommand(sql, conn, tx);
        foreach (var a in args) cmd.Parameters.Add(new() { Value = a });
        return cmd;
    }

    static async Task<object?> ScalarAsync(NpgsqlConnection conn, NpgsqlTransaction tx, string sql, CancellationToken ct, params object[] args)
    {
        await using var cmd = Command(conn, tx, sql, args);
        return await cmd.ExecuteScalarAsync(ct);
    }
}
