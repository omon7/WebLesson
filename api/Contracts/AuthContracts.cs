
namespace ListingsApi.Contracts;

public record RegisterRequest(string Email, string Password);

public record LoginRequest(string Email, string Password);

public record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);

public record RefreshRequest(string RefreshToken);

public record AuthResponse(
    string Token,
    DateTime ExpiresAt,
    int UserId,
    string Email,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt);

public record MeResponse(int Id, string Email);
