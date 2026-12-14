
using System.Security.Claims;
using ListingsApi.Auth;
using ListingsApi.Contracts;
using ListingsApi.Services;
using ListingsApi.Validators;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ListingsApi.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth")
            .WithTags("Auth");

        group.MapPost("/register", async (RegisterRequest r, AuthService auth) =>
            TypedResults.Ok(await auth.RegisterAsync(r)))
            .AddEndpointFilter<ValidationFilter<RegisterRequest>>()
            .ProducesValidationProblem();

        group.MapPost("/login", async Task<Results<Ok<AuthResponse>, ProblemHttpResult>>
            (LoginRequest r, AuthService auth) =>
            await auth.LoginAsync(r) is { } res
                ? TypedResults.Ok(res)
                : TypedResults.Problem(
                    "Неверный email или пароль",
                    statusCode: 401))
            .RequireRateLimiting("login");

        // Обновление Access Token через Refresh Token
        group.MapPost("/refresh",
            async Task<Results<Ok<AuthResponse>, ProblemHttpResult>>
            (RefreshRequest r, AuthService auth) =>
            await auth.RefreshAsync(r.RefreshToken) is { } res
                ? TypedResults.Ok(res)
                : TypedResults.Problem(
                    "Refresh Token недействителен или истёк",
                    statusCode: 401));

        group.MapPost("/change-password", async Task<Results<NoContent, ProblemHttpResult>>
            (ChangePasswordRequest r, ClaimsPrincipal user, AuthService auth) =>
            await auth.ChangePasswordAsync(user.GetUserId(), r)
                ? TypedResults.NoContent()
                : TypedResults.Problem(
                    "Неверный текущий пароль",
                    statusCode: 400))
            .RequireAuthorization();

        group.MapGet("/me", (ClaimsPrincipal user) =>
            TypedResults.Ok(new MeResponse(
                user.GetUserId(),
                user.FindFirstValue(JwtRegisteredClaimNames.Email)!)))
            .RequireAuthorization();
    }
}
