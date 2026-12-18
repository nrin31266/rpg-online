using Dapper;
using HuyenLo.Backend.Auth;
using HuyenLo.Backend.Contracts;
using HuyenLo.Backend.Data;
using HuyenLo.Backend.Endpoints;
using HuyenLo.Backend.Workers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

bool cliMigrateOnly = args.Any(a => string.Equals(a, "--migrate-only", StringComparison.OrdinalIgnoreCase));
bool cliSeedOnly = args.Any(a => string.Equals(a, "--seed-only", StringComparison.OrdinalIgnoreCase));
int adminCreateIdx = Array.FindIndex(args, a => string.Equals(a, "--admin-create-user", StringComparison.OrdinalIgnoreCase));
bool cliOneShot = cliMigrateOnly || cliSeedOnly || adminCreateIdx >= 0;

var builder = WebApplication.CreateBuilder(args);

string connString = builder.Configuration.GetConnectionString("Postgres")
    ?? "Host=127.0.0.1;Port=5433;Database=huyenlo;Username=huyenlo;Password=huyenlo_dev";

var jwtService = new JwtTokenService(builder.Configuration);

builder.Services.AddSingleton(_ => new NpgsqlDataSourceBuilder(connString).Build());
builder.Services.AddSingleton(jwtService);
builder.Services.AddSingleton<DatabaseInitializer>();
builder.Services.AddSingleton<WorldReadiness>();
if (!cliOneShot)
    builder.Services.AddHostedService<OrphanReconcilerWorker>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "HuyenLo.Backend",
            ValidateAudience = true,
            ValidAudience = "HuyenLo.Client",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwtService.SigningKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(10)
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbInit = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    if (cliMigrateOnly)
    {
        await dbInit.MigrateOnlyAsync();
        Console.WriteLine("OK: Migrations applied.");
        return;
    }
    if (cliSeedOnly)
    {
        await dbInit.MigrateOnlyAsync();
        await dbInit.SeedDemoOnlyAsync();
        Console.WriteLine("OK: Migrations & demo seed (demo1..demo4) applied.");
        return;
    }
    if (adminCreateIdx >= 0)
    {
        if (adminCreateIdx + 2 >= args.Length)
        {
            Console.Error.WriteLine("Usage: --admin-create-user <username> <password>");
            Environment.ExitCode = 1;
            return;
        }
        await dbInit.MigrateOnlyAsync();
        long accId = await dbInit.AdminCreateOrUpdateUserAsync(args[adminCreateIdx + 1], args[adminCreateIdx + 2]);
        Console.WriteLine($"OK: Account #{accId} ({args[adminCreateIdx + 1]}) ready.");
        return;
    }

    await dbInit.InitializeAsync();
}

app.UseExceptionHandler(errApp =>
{
    errApp.Run(async ctx =>
    {
        var ex = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
        if (ex is BadHttpRequestException)
        {
            ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsJsonAsync(new ApiError("INVALID_REQUEST", "Dữ liệu JSON không hợp lệ."));
            return;
        }

        ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsJsonAsync(new ApiError("INTERNAL_ERROR", "Lỗi hệ thống nội bộ."));
    });
});

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (NpgsqlDataSource db, WorldReadiness world, CancellationToken ct) =>
{
    try
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        int migrations = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM schema_migrations;");
        // DB liveness starts Dedicated in Compose. Its heartbeat gates player
        // entry independently, so service startup has no circular dependency.
        return Results.Ok(new { ok = true, service = "huyenlo-backend", database = "ok", migrations,
            world = app.Configuration["HuyenLo:WorldServerId"], protocol = WorldReadiness.Protocol, worldReady = world.Ready });
    }
    catch
    {
        return Results.Json(new ApiError("DB_UNAVAILABLE", "Không thể kết nối PostgreSQL."), statusCode: 503);
    }
});

app.MapPublicAuthAndCharacters();
app.MapInternalLeaseAndCheckpoints();
app.MapInternalGameplayCommits();
if (app.Environment.IsEnvironment("Demo") && app.Configuration.GetValue<bool>("HuyenLo:DemoEnabled"))
    await DemoOperations.MapAsync(app);

app.Run();

public partial class Program { }
