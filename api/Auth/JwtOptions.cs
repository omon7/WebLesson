
namespace ListingsApi.Auth;

public class JwtOptions
{
    public string Issuer { get; init; } = "";
    public string Audience { get; init; } = "";
    public string Key { get; init; } = "";

    // Access Token действует 10 минут
    public int ExpiresMinutes { get; init; } = 10;
}
