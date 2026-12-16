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

        await Endpoints.PvpEscrows.RefundAbandoned(conn, ct);
    }
}
