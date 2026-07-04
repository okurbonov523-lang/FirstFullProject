namespace Application.DTOs.Settings;

public class EmailSettings
{
    public string SmtpServer { get; set; } = null !;
    public int Port { get; set; }
    public string Email { get; set; } = null !;
    public string Password { get; set; } = null !;
}