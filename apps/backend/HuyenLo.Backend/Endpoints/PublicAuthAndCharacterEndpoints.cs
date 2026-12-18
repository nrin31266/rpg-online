using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Dapper;
using HuyenLo.Backend.Auth;
using HuyenLo.Backend.Contracts;
using HuyenLo.Backend.Data;
using Npgsql;

namespace HuyenLo.Backend.Endpoints;

public static class PublicAuthAndCharacterEndpoints
{
    private const int MaxCharactersPerAccount = 5;

    public static void MapPublicAuthAndCharacters(this WebApplication app)
    {
        app.MapPost("/api/v1/auth/register", async (AuthRequest req, NpgsqlDataSource db, JwtTokenService jwt) =>
        {
            if (!ValidationRules.IsValidCredential(req.Username, "Tên tài khoản", out string userErr))
                return Results.BadRequest(new ApiError("VALIDATION_FAILED", userErr));
            if (!ValidationRules.IsValidCredential(req.Password, "Mật khẩu", out string passErr))
                return Results.BadRequest(new ApiError("VALIDATION_FAILED", passErr));

            string hash = BCrypt.Net.BCrypt.HashPassword(req.Password, workFactor: 10);
            await using var conn = await db.OpenConnectionAsync();

            long accountId;
            try
            {
                accountId = await conn.QuerySingleAsync<long>(
                    "INSERT INTO accounts(username, password_hash) VALUES(@Username, @hash) RETURNING id;",
                    new { req.Username, hash });
            }
            catch (PostgresException pg) when (pg.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return Results.Conflict(new ApiError("USERNAME_EXISTS", $"Tài khoản \"{req.Username}\" đã tồn tại."));
            }

            var (access, exp) = jwt.IssueAccessToken(accountId, req.Username);
            var (refreshRaw, refreshHash) = JwtTokenService.IssueRefreshToken();
            await conn.ExecuteAsync(
                "INSERT INTO refresh_tokens(token_hash, account_id, expires_at) VALUES(@refreshHash, @accountId, NOW() + INTERVAL '7 days');",
                new { refreshHash, accountId });

            return Results.Created($"/api/v1/accounts/{accountId}",
                new AuthResponse(accountId, req.Username, access, refreshRaw, exp, Array.Empty<CharacterSummaryDto>()));
        });

        app.MapPost("/api/v1/auth/login", async (AuthRequest req, NpgsqlDataSource db, JwtTokenService jwt) =>
        {
            if (!ValidationRules.IsValidCredential(req.Username, "Tên tài khoản", out string userErr))
                return Results.BadRequest(new ApiError("VALIDATION_FAILED", userErr));
            if (!ValidationRules.IsValidCredential(req.Password, "Mật khẩu", out string passErr))
                return Results.BadRequest(new ApiError("VALIDATION_FAILED", passErr));

            await using var conn = await db.OpenConnectionAsync();
            var account = await conn.QuerySingleOrDefaultAsync<(long Id, string Username, string PasswordHash, bool Enabled)>(
                "SELECT id, username, password_hash, enabled FROM accounts WHERE username = @Username;",
                new { req.Username });

            if (account.Id == 0 || !BCrypt.Net.BCrypt.Verify(req.Password, account.PasswordHash))
                return Results.Json(new ApiError("INVALID_CREDENTIALS", "Sai tên tài khoản hoặc mật khẩu."), statusCode: 401);

            if (!account.Enabled)
                return Results.Json(new ApiError("ACCOUNT_DISABLED", "Tài khoản đã bị khóa."), statusCode: 403);

            var (access, exp) = jwt.IssueAccessToken(account.Id, account.Username);
            var (refreshRaw, refreshHash) = JwtTokenService.IssueRefreshToken();
            await conn.ExecuteAsync(
                "INSERT INTO refresh_tokens(token_hash, account_id, expires_at) VALUES(@refreshHash, @accountId, NOW() + INTERVAL '7 days');",
                new { refreshHash, accountId = account.Id });

            var chars = await CharacterRepository.ListSummariesByAccountAsync(conn, account.Id);
            return Results.Ok(new AuthResponse(account.Id, account.Username, access, refreshRaw, exp, chars));
        });

        app.MapPost("/api/v1/auth/refresh", async (RefreshRequest req, NpgsqlDataSource db, JwtTokenService jwt) =>
        {
            if (string.IsNullOrWhiteSpace(req.RefreshToken))
                return Results.Json(new ApiError("TOKEN_REVOKED", "Refresh token không hợp lệ."), statusCode: 401);

            string tokenHash = JwtTokenService.HashToken(req.RefreshToken);
            await using var conn = await db.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();

            var row = await conn.QuerySingleOrDefaultAsync<(long AccountId, DateTime ExpiresAt, DateTime? RevokedAt, string Username, bool Enabled)>(
                """
                SELECT rt.account_id, rt.expires_at, rt.revoked_at, a.username, a.enabled
                FROM refresh_tokens rt
                JOIN accounts a ON a.id = rt.account_id
                WHERE rt.token_hash = @tokenHash
                FOR UPDATE OF rt;
                """,
                new { tokenHash }, tx);

            if (row.AccountId == 0 || row.RevokedAt != null || row.ExpiresAt <= DateTime.UtcNow || !row.Enabled)
                return Results.Json(new ApiError("TOKEN_REVOKED", "Phiên đăng nhập đã hết hạn hoặc bị thu hồi."), statusCode: 401);

            await conn.ExecuteAsync(
                "UPDATE refresh_tokens SET revoked_at = NOW() WHERE token_hash = @tokenHash;",
                new { tokenHash }, tx);

            var (access, exp) = jwt.IssueAccessToken(row.AccountId, row.Username);
            var (nextRaw, nextHash) = JwtTokenService.IssueRefreshToken();
            await conn.ExecuteAsync(
                "INSERT INTO refresh_tokens(token_hash, account_id, expires_at) VALUES(@nextHash, @accountId, NOW() + INTERVAL '7 days');",
                new { nextHash, accountId = row.AccountId }, tx);

            await tx.CommitAsync();
            var chars = await CharacterRepository.ListSummariesByAccountAsync(conn, row.AccountId);
            return Results.Ok(new AuthResponse(row.AccountId, row.Username, access, nextRaw, exp, chars));
        });

        app.MapPost("/api/v1/auth/logout", async (LogoutRequest req, NpgsqlDataSource db) =>
        {
            if (!string.IsNullOrWhiteSpace(req.RefreshToken))
            {
                string tokenHash = JwtTokenService.HashToken(req.RefreshToken);
                await using var conn = await db.OpenConnectionAsync();
                await conn.ExecuteAsync(
                    "UPDATE refresh_tokens SET revoked_at = COALESCE(revoked_at, NOW()) WHERE token_hash = @tokenHash;",
                    new { tokenHash });
            }
            return Results.Ok(new { ok = true });
        });

        app.MapGet("/api/v1/auth/me", async (ClaimsPrincipal user, NpgsqlDataSource db) =>
        {
            long accountId = ParseAccountId(user);
            string username = user.FindFirstValue(JwtRegisteredClaimNames.UniqueName)
                ?? user.FindFirstValue(ClaimTypes.Name)
                ?? string.Empty;
            await using var conn = await db.OpenConnectionAsync();
            var chars = await CharacterRepository.ListSummariesByAccountAsync(conn, accountId);
            return Results.Ok(new { accountId, username, characters = chars });
        }).RequireAuthorization();

        var authed = app.MapGroup("/api/v1/characters").RequireAuthorization();

        authed.MapGet("/", async (ClaimsPrincipal user, NpgsqlDataSource db) =>
        {
            long accountId = ParseAccountId(user);
            await using var conn = await db.OpenConnectionAsync();
            return Results.Ok(await CharacterRepository.ListSummariesByAccountAsync(conn, accountId));
        });

        authed.MapPost("/", async (ClaimsPrincipal user, CreateCharacterRequest req, NpgsqlDataSource db) =>
        {
            long accountId = ParseAccountId(user);
            if (!ValidationRules.IsValidCharacterName(req.Name, out string trimmedName, out string err))
                return Results.BadRequest(new ApiError("VALIDATION_FAILED", err));
            if (req.HeadIndex < 0 || req.HeadIndex > 2)
                return Results.BadRequest(new ApiError("VALIDATION_FAILED", "Kiểu tóc chỉ hỗ trợ 0..2."));

            await using var conn = await db.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();
            try
            {
                // Serialize per-account character creation so concurrent requests cannot exceed MaxCharactersPerAccount.
                await conn.ExecuteAsync("SELECT id FROM accounts WHERE id = @accountId FOR UPDATE;", new { accountId }, tx);
                int existingCount = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM characters WHERE account_id = @accountId;", new { accountId }, tx);
                if (existingCount >= MaxCharactersPerAccount)
                    return Results.Conflict(new ApiError("CHARACTER_LIMIT_REACHED", $"Mỗi tài khoản tối đa {MaxCharactersPerAccount} nhân vật."));

                var summary = await CharacterRepository.CreateStarterCharacterInternalAsync(conn, tx, accountId, trimmedName, req.HeadIndex);
                await tx.CommitAsync();
                return Results.Created($"/api/v1/characters/{summary.CharacterId}", summary);
            }
            catch (PostgresException pg) when (pg.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await tx.RollbackAsync();
                return Results.Conflict(new ApiError("NAME_TAKEN", $"Tên nhân vật \"{trimmedName}\" đã có người sử dụng."));
            }
        });

        authed.MapPost("/{characterId:long}/ticket", async (long characterId, ClaimsPrincipal user, NpgsqlDataSource db, IConfiguration config, WorldReadiness world) =>
        {
            if (!string.IsNullOrEmpty(config["HuyenLo:WorldServerId"]) && !world.Ready)
                return Results.Json(new ApiError("WORLD_UNAVAILABLE", "Máy chủ trò chơi chưa sẵn sàng."), statusCode: 503);
            long accountId = ParseAccountId(user);
            await using var conn = await db.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();

            long? ownerId = await conn.QuerySingleOrDefaultAsync<long?>(
                "SELECT account_id FROM characters WHERE id = @characterId FOR SHARE;",
                new { characterId }, tx);

            if (ownerId == null || ownerId.Value != accountId)
                return Results.Json(new ApiError("CHARACTER_NOT_OWNED", "Không tìm thấy nhân vật thuộc tài khoản này."), statusCode: 403);

            bool activeLease = await conn.QuerySingleOrDefaultAsync<bool>(
                "SELECT EXISTS(SELECT 1 FROM character_leases WHERE character_id = @characterId AND expires_at > NOW());",
                new { characterId }, tx);

            if (activeLease)
                return Results.Conflict(new ApiError("LEASE_ACTIVE", "Nhân vật đang trực tuyến ở phiên khác. Vui lòng thử lại sau giây lát."));

            Guid ticketId = Guid.NewGuid();
            string nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            DateTimeOffset expiresAt = DateTimeOffset.UtcNow.AddSeconds(60);

            await conn.ExecuteAsync(
                """
                INSERT INTO game_tickets(ticket_id, account_id, character_id, nonce, expires_at)
                VALUES(@ticketId, @accountId, @characterId, @nonce, @expiresAt);
                """,
                new { ticketId, accountId, characterId, nonce, expiresAt }, tx);

            await tx.CommitAsync();

            string host = config["HuyenLo:PublicGameServerHost"] ?? "127.0.0.1";
            int port = config.GetValue("HuyenLo:PublicGameServerPort", 7770);
            return Results.Ok(new TicketResponse(ticketId, characterId, expiresAt, host, port));
        });
    }

    private static long ParseAccountId(ClaimsPrincipal user)
    {
        string? raw = user.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.TryParse(raw, out long id) ? id : throw new InvalidOperationException("Missing accountId claim.");
    }
}
