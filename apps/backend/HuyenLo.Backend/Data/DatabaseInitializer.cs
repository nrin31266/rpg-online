using Dapper;
using HuyenLo.Backend.Contracts;
using Npgsql;

namespace HuyenLo.Backend.Data;

public sealed class DatabaseInitializer(NpgsqlDataSource dataSource, IConfiguration config, IWebHostEnvironment env, ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await MigrateOnlyAsync(ct);

        if (config.GetValue("HuyenLo:SeedDemoAccounts", true))
            await SeedDemoOnlyAsync(ct);
    }

    public async Task MigrateOnlyAsync(CancellationToken ct = default)
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;

        string sqlDir = Path.Combine(AppContext.BaseDirectory, "Sql");
        if (!Directory.Exists(sqlDir))
            sqlDir = Path.Combine(env.ContentRootPath, "Sql");

        string[] migrationFiles = Directory.Exists(sqlDir)
            ? Directory.GetFiles(sqlDir, "V*.sql").OrderBy(Path.GetFileName, StringComparer.Ordinal).ToArray()
            : Array.Empty<string>();

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        foreach (string file in migrationFiles)
        {
            string ddl = await File.ReadAllTextAsync(file, ct);
            await conn.ExecuteAsync(ddl);

            string name = Path.GetFileNameWithoutExtension(file);
            int sep = name.IndexOf("__", StringComparison.Ordinal);
            string version = sep > 0 ? name[..sep] : name;
            await conn.ExecuteAsync(
                "INSERT INTO schema_migrations(version) VALUES(@version) ON CONFLICT(version) DO NOTHING;",
                new { version });
            logger.LogInformation("PostgreSQL schema {Version} verified.", version);
        }
    }

    public async Task SeedDemoOnlyAsync(CancellationToken ct = default)
    {
        var demos = new (string User, string CharName, int Head)[]
        {
            ("demo1", "Hàn Phong", 0),
            ("demo2", "Bạch Lộ", 1),
            ("demo3", "Thanh Trúc", 2),
            ("demo4", "Lăng Tiêu", 0)
        };

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        string? cachedHash = null;

        foreach (var (user, charName, head) in demos)
        {
            long? accountId = await conn.QuerySingleOrDefaultAsync<long?>(
                "SELECT id FROM accounts WHERE username = @user;", new { user });

            if (accountId == null)
            {
                cachedHash ??= BCrypt.Net.BCrypt.HashPassword("1234", workFactor: 10);
                accountId = await conn.QuerySingleAsync<long>(
                    "INSERT INTO accounts(username, password_hash) VALUES(@user, @cachedHash) RETURNING id;",
                    new { user, cachedHash });
            }

            long? charId = await conn.QuerySingleOrDefaultAsync<long?>(
                "SELECT id FROM characters WHERE account_id = @accountId ORDER BY id LIMIT 1;",
                new { accountId });

            if (charId == null)
            {
                await CharacterRepository.CreateStarterCharacterInternalAsync(
                    conn, tx: null, accountId.Value, charName, head);
            }
        }
        logger.LogInformation("Demo accounts seed verified (demo1..demo4).");
    }

    public async Task<long> AdminCreateOrUpdateUserAsync(string username, string password, CancellationToken ct = default)
    {
        if (!ValidationRules.IsValidCredential(username, "Tên tài khoản", out string userErr))
            throw new ArgumentException(userErr, nameof(username));
        if (!ValidationRules.IsValidCredential(password, "Mật khẩu", out string passErr))
            throw new ArgumentException(passErr, nameof(password));

        string hash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 10);
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        return await conn.QuerySingleAsync<long>(
            """
            INSERT INTO accounts(username, password_hash, enabled)
            VALUES(@username, @hash, TRUE)
            ON CONFLICT(username) DO UPDATE
            SET password_hash = EXCLUDED.password_hash,
                enabled = TRUE
            RETURNING id;
            """,
            new { username, hash });
    }
}
