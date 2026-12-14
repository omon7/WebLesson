
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ListingsApi.Data.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ListingsApi.Auth;

public class TokenService(IOptions<JwtOptions> options)
{
    private readonly JwtOptions _jwt = options.Value;

    // Создание Access Token
    public (string Token, DateTime ExpiresAt) Create(User user)
    {
        var expires = DateTime.UtcNow.AddMinutes(_jwt.ExpiresMinutes);
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwt.Key));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("role", user.Role),
            ]),
            Expires = expires,
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            SigningCredentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256),
        };

        return (
            new JsonWebTokenHandler().CreateToken(descriptor),
            expires
        );
    }

    // Генерация Refresh Token на 7 дней
    public (string Token, string TokenHash, DateTime ExpiresAt)
        CreateRefreshToken()
    {
        var token = Convert.ToBase64String(
            RandomNumberGenerator.GetBytes(64));

        var tokenHash = HashRefreshToken(token);

        var expiresAt = DateTime.UtcNow.AddDays(7);

        return (token, tokenHash, expiresAt);
    }

    // SHA-256 хеширование Refresh Token
    public string HashRefreshToken(string token)
    {
        var bytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(token));

        return Convert.ToHexString(bytes);
    }
}
