
using ListingsApi.Auth;
using ListingsApi.Contracts;
using ListingsApi.Data;
using ListingsApi.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ListingsApi.Services;

public class AuthService(
    AppDbContext db,
    IPasswordHasher<User> hasher,
    TokenService tokens)
{
    public static string Normalize(string email) =>
        email.Trim().ToLowerInvariant();

    public async Task<AuthResponse> RegisterAsync(RegisterRequest r)
    {
        var user = new User
        {
            Email = Normalize(r.Email),
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = hasher.HashPassword(user, r.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return await IssueAsync(user);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest r)
    {
        var email = Normalize(r.Email);

        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Email == email);

        if (user is null)
            return null;

        var result = hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            r.Password);

        if (result == PasswordVerificationResult.Failed)
            return null;

        return await IssueAsync(user);
    }

    public async Task<AuthResponse?> RefreshAsync(string refreshToken)
    {
        var tokenHash = tokens.HashRefreshToken(refreshToken);

        var storedToken = await db.RefreshTokens
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.TokenHash == tokenHash);

        if (storedToken is null ||
            storedToken.RevokedAt != null ||
            storedToken.ExpiresAt <= DateTime.UtcNow)
        {
            return null;
        }

        // Отзываем использованный Refresh Token
        storedToken.RevokedAt = DateTime.UtcNow;

        // Выдаём новую пару токенов
        var user = storedToken.User;

        var (newRefreshToken, newHash, refreshExpires) =
            tokens.CreateRefreshToken();

        var (accessToken, accessExpires) = tokens.Create(user);

        db.RefreshTokens.Add(new RefreshToken
        {
            TokenHash = newHash,
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = refreshExpires
        });

        await db.SaveChangesAsync();

        return new AuthResponse(
            accessToken,
            accessExpires,
            user.Id,
            user.Email,
            newRefreshToken,
            refreshExpires);
    }

    public async Task<bool> ChangePasswordAsync(
        int userId,
        ChangePasswordRequest r)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null)
            return false;

        var result = hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            r.CurrentPassword);

        if (result == PasswordVerificationResult.Failed)
            return false;

        user.PasswordHash = hasher.HashPassword(
            user,
            r.NewPassword);

        await db.SaveChangesAsync();

        return true;
    }

    private async Task<AuthResponse> IssueAsync(User user)
    {
        var (accessToken, accessExpires) = tokens.Create(user);

        var (refreshToken, refreshHash, refreshExpires) =
            tokens.CreateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            TokenHash = refreshHash,
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = refreshExpires
        });

        await db.SaveChangesAsync();

        return new AuthResponse(
            accessToken,
            accessExpires,
            user.Id,
            user.Email,
            refreshToken,
            refreshExpires);
    }
}
