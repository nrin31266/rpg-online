using Dapper;
using Npgsql;

namespace HuyenLo.Backend.Workers;

public sealed class OrphanReconcilerWorker(
    NpgsqlDataSource dataSource,
    IConfiguration config,
    ILogger<OrphanReconcilerWorker> logger) : BackgroundService
{
    private readonly TimeSpan interval = TimeSpan.FromSeconds(Math.Max(5, config.GetValue("HuyenLo:ReconcileIntervalSeconds", 15)));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, stoppingToken);
                await ReconcileOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "OrphanReconcilerWorker iteration failed.");
            }
        }
    }

    public async Task ReconcileOnceAsync(CancellationToken ct = default)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);

        await conn.ExecuteAsync(
            "DELETE FROM game_tickets WHERE expires_at < NOW() - INTERVAL '5 minutes';");

        await conn.ExecuteAsync(
            "DELETE FROM world_loot WHERE claimed_by IS NULL AND expires_at < NOW() - INTERVAL '1 hour';");

        // Reconcile unbound HELD escrows > 60s or ACTIVE escrows whose leases expired (> 90s server outage).
        await using var tx = await conn.BeginTransactionAsync(ct);
        var orphans = (await conn.QueryAsync<(Guid InviteId, long CharAId, long CharBId, long StakeEach)>(
            """
            SELECT e.invite_id, e.char_a_id, e.char_b_id, e.stake_each
            FROM pvp_escrows e
            WHERE e.settled_at IS NULL
              AND (
                    (e.phase = 'HELD' AND e.created_at < NOW() - INTERVAL '60 seconds')
                 OR (e.phase = 'ACTIVE' AND e.active_at < NOW() - INTERVAL '90 seconds'
                     AND NOT EXISTS (
                         SELECT 1 FROM character_leases l
                         WHERE l.character_id IN (e.char_a_id, e.char_b_id)
                           AND l.expires_at > NOW()
                     ))
              )
            FOR UPDATE OF e SKIP LOCKED;
            """, transaction: tx)).AsList();

        foreach (var o in orphans)
        {
            if (o.StakeEach > 0)
            {
                await conn.ExecuteAsync(
                    "SELECT id FROM characters WHERE id = ANY(@Ids) ORDER BY id ASC FOR UPDATE;",
                    new { Ids = new[] { o.CharAId, o.CharBId } }, tx);

                await conn.ExecuteAsync(
                    "UPDATE characters SET gold = gold + @StakeEach, revision = revision + 1 WHERE id = ANY(@Ids);",
                    new { o.StakeEach, Ids = new[] { o.CharAId, o.CharBId } }, tx);
            }

            await conn.ExecuteAsync(
                "UPDATE pvp_escrows SET phase = 'ABORTED', outcome = 'ORPHAN_REFUND', settled_at = NOW() WHERE invite_id = @InviteId;",
                new { o.InviteId }, tx);
        }

        await tx.CommitAsync(ct);
        if (orphans.Count > 0)
            logger.LogInformation("Reconciled {Count} orphan PvP escrows.", orphans.Count);
    }
}
