using System.Security.Cryptography;
using System.Text;
using HuyenLo.Backend.Contracts;

namespace HuyenLo.Backend.Auth;

public sealed class InternalSecretFilter(IConfiguration config) : IEndpointFilter
{
    private readonly string expectedSecret = config["HuyenLo:InternalSecret"] ?? "dev-only-internal-server-secret";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        // Use the listener, never a caller-controlled Host or forwarding header.
        if (config.GetValue<int?>("HuyenLo:InternalPort") is int port &&
            context.HttpContext.Connection.LocalPort != port)
            return Results.NotFound();

        if (!context.HttpContext.Request.Headers.TryGetValue("X-Server-Secret", out var supplied))
            return Results.Json(new ApiError("UNAUTHORIZED_INTERNAL", "Missing X-Server-Secret"), statusCode: 401);

        byte[] a = Encoding.UTF8.GetBytes(supplied.ToString());
        byte[] b = Encoding.UTF8.GetBytes(expectedSecret);
        if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b))
            return Results.Json(new ApiError("FORBIDDEN_INTERNAL", "Invalid X-Server-Secret"), statusCode: 403);

        return await next(context);
    }
}
