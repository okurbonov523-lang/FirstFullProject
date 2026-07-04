using Application.DTOs.UserDto;

namespace Application.DTOs.PasswordsDto;

public class UserInfoDto
{
    public GetUserDto? User { get; set; }
    public string AccessToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";
}