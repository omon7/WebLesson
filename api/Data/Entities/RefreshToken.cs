
namespace ListingsApi.Data.Entities;

public class RefreshToken
{
    public int Id { get; set; }

    // Храним SHA-256 хеш токена, а не сам токен
    public string TokenHash { get; set; } = "";

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    // Заполняется при отзыве токена
    public DateTime? RevokedAt { get; set; }
}
