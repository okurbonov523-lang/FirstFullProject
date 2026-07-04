using Application.DTOs.PasswordsDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class AuthApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<Result<UserInfoDto>> LoginAsync(LoginDto dto) => PostAsync<LoginDto, UserInfoDto>("api/auth/login", dto);

    public Task<Result<string>> RegisterAsync(RegisterDto dto) => PostAsync("api/auth/register", dto);

    public Task<Result<string>> LogoutAsync(string refreshToken) =>
        PostAsync("api/auth/logout", new RefreshTokenRequestDto { RefreshToken = refreshToken });

    public Task<Result<string>> ChangePasswordAsync(ChangePasswordDto dto) => PostAsync("api/auth/change-password", dto);

    public Task<Result<string>> ForgotPasswordAsync(ForgotPasswordDto dto) => PostAsync("api/auth/forgot-password", dto);

    public Task<Result<bool>> VerifyCodeAsync(VerifyCodeDto dto) => PostAsync<VerifyCodeDto, bool>("api/auth/verify-code", dto);

    public Task<Result<string>> ResetPasswordAsync(ResetPasswordDto dto) => PostAsync("api/auth/reset-password", dto);
}
