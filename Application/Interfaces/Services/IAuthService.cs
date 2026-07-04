using Application.Common;
using Application.DTOs.PasswordsDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface IAuthService
{
    Task<Result<string>> RegisterAsync(RegisterDto dto);
    Task<Result<UserInfoDto>> LoginAsync(LoginDto dto);
    Task<Result<UserInfoDto>> RefreshTokenAsync(RefreshTokenRequestDto dto);
    Task<Result<string>> LogoutAsync(RefreshTokenRequestDto dto);
    Task<Result<string>> ChangePasswordAsync(int id, ChangePasswordDto dto);
    Task<Result<string>> ForgotPasswordAsync(ForgotPasswordDto dto);
    Task<Result<bool>> VerifyCodeAsync(VerifyCodeDto dto);
    Task<Result<string>> ResetPasswordAsync(ResetPasswordDto dto);
}
