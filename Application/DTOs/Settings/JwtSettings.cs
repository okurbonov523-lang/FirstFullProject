namespace Application.DTOs.Settings;

public class JwtSettings
{
    public string Secret { get; set; } = "";
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public double ExpiryInMinutes { get; set; }
    public int RefreshTokenExpiryDays { get; set; } = 7;
}