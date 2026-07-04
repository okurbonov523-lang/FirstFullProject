using Application.DTOs.Settings;

namespace Application.Interfaces.Services;

public interface IEmailService
{
    Task SendAsync(EmailMessageDto message);
}