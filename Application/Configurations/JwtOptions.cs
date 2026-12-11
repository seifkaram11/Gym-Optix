namespace Application.Configurations;
public class JwtOptions
{
    public string Issuer { get; set; } = null!;
    public string Audience { get; set; } = null!;
    public string Token { get; set; } = null!;
    public double ExpiryMinutes { get; set; }
}
