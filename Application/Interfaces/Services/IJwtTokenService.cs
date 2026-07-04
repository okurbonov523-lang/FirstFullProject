using Domain.Entities;

namespace Application.Interfaces.Services;

public interface IJwtTokenService
{
    string GenerateToken(User user);
}