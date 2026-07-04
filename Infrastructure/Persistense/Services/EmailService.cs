using System.Net;
using System.Net.Mail;
using Application.DTOs.Settings;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Persistense.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendAsync(EmailMessageDto message)
    {
        try
        {
            using var smtpClient = new SmtpClient(_settings.SmtpServer, _settings.Port);
            smtpClient.Credentials = new NetworkCredential(_settings.Email, _settings.Password);
            smtpClient.EnableSsl = true;

            var mailMessage = new MailMessage
            {
                From = new MailAddress(_settings.Email, "Online Courses"),
                Subject = message.Subject,
                Body = message.Body,
                IsBodyHtml = message.IsHtml
            };

            mailMessage.To.Add(message.To);

            await smtpClient.SendMailAsync(mailMessage);

            _logger.LogInformation("Email successfully sent to {To}", message.To);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To}", message.To);
            throw; 
        }
    }
}