using Application.DTOs.UserDto;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Application.Common;
using Application.DTOs.PasswordsDto;
using Application.DTOs.Settings;
using Application.Interfaces;
using Application.Interfaces.Repository;
using Domain.Constants;

namespace Application.Services;

public partial class AuthService(
    IUserRepository userRepository,
    IStudentRepository studentRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IUnitOfWork unitOfWork,
    IOptions<JwtSettings> jwtSettings,
    IJwtTokenService jwtTokenService,
    IEmailService emailService,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly JwtSettings _jwtSettings = jwtSettings.Value;
    private const int MaxResetCodeAttempts = 5;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    public async Task<Result<string>> RegisterAsync(RegisterDto dto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.FullName))
                return Result<string>.Fail("FullName is required", ErrorType.Validation);

            if (string.IsNullOrWhiteSpace(dto.Email) || !EmailRegex().IsMatch(dto.Email))
                return Result<string>.Fail("A valid email is required", ErrorType.Validation);

            if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
                return Result<string>.Fail("Password must be at least 6 characters", ErrorType.Validation);

            var existing = await userRepository.GetByEmailAsync(dto.Email);
            if (existing != null)
                return Result<string>.Fail("User with this email already exists", ErrorType.Conflict);

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var user = new User
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = passwordHash,
                Role = Roles.Student,
                IsActive = true
            };

            await unitOfWork.ExecuteTransactionAsync(async () =>
            {
                await userRepository.AddAsync(user);
                await studentRepository.AddAsync(new Student { UserId = user.Id });
            });

            return Result<string>.Ok("Registered successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during registration");
            return Result<string>.Fail("Registration failed", ErrorType.Unknown);
        }
    }

    public async Task<Result<UserInfoDto>> LoginAsync(LoginDto dto)
    {
        try
        {
            var user = await userRepository.GetByEmailAsync(dto.Email);
            if (user == null)
                return Result<UserInfoDto>.Fail("Invalid email or password", ErrorType.Unauthorized);

            bool isPasswordValid = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
            if (!isPasswordValid)
                return Result<UserInfoDto>.Fail("Invalid email or password", ErrorType.Unauthorized);

            if (!user.IsActive)
                return Result<UserInfoDto>.Fail("Account is deactivated", ErrorType.Forbidden);

            var accessToken = jwtTokenService.GenerateToken(user);
            var refreshToken = await IssueRefreshTokenAsync(user.Id);

            return Result<UserInfoDto>.Ok(BuildUserInfo(user, accessToken, refreshToken));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during login");
            return Result<UserInfoDto>.Fail("Login failed", ErrorType.Unknown);
        }
    }

    public async Task<Result<UserInfoDto>> RefreshTokenAsync(RefreshTokenRequestDto dto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.RefreshToken))
                return Result<UserInfoDto>.Fail("Refresh token is required", ErrorType.Validation);

            var tokenHash = HashToken(dto.RefreshToken);
            var existingToken = await refreshTokenRepository.GetByTokenHashAsync(tokenHash);

            if (existingToken == null || !existingToken.IsActive)
                return Result<UserInfoDto>.Fail("Invalid or expired refresh token", ErrorType.Unauthorized);

            if (!existingToken.User.IsActive)
                return Result<UserInfoDto>.Fail("Account is deactivated", ErrorType.Forbidden);

            existingToken.RevokedAt = DateTime.UtcNow;
            var newRefreshToken = await IssueRefreshTokenAsync(existingToken.UserId);
            existingToken.ReplacedByTokenHash = HashToken(newRefreshToken);
            await refreshTokenRepository.UpdateAsync(existingToken);

            var accessToken = jwtTokenService.GenerateToken(existingToken.User);

            return Result<UserInfoDto>.Ok(BuildUserInfo(existingToken.User, accessToken, newRefreshToken));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error refreshing token");
            return Result<UserInfoDto>.Fail("Error refreshing token", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> LogoutAsync(RefreshTokenRequestDto dto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.RefreshToken))
                return Result<string>.Fail("Refresh token is required", ErrorType.Validation);

            var tokenHash = HashToken(dto.RefreshToken);
            var existingToken = await refreshTokenRepository.GetByTokenHashAsync(tokenHash);

            if (existingToken is { RevokedAt: null })
            {
                existingToken.RevokedAt = DateTime.UtcNow;
                await refreshTokenRepository.UpdateAsync(existingToken);
            }

            return Result<string>.Ok("Logged out successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during logout");
            return Result<string>.Fail("Error during logout", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> ChangePasswordAsync(int id, ChangePasswordDto dto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword.Length < 6)
                return Result<string>.Fail("New password must be at least 6 characters", ErrorType.Validation);

            var user = await userRepository.GetByIdAsync(id);
            if (user == null)
                return Result<string>.Fail("User not found", ErrorType.NotFound);

            if (string.IsNullOrWhiteSpace(dto.OldPassword) || !BCrypt.Net.BCrypt.Verify(dto.OldPassword, user.PasswordHash))
                return Result<string>.Fail("Old password is incorrect", ErrorType.Unauthorized);

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);

            await userRepository.UpdateAsync(user);
            await refreshTokenRepository.RevokeAllForUserAsync(user.Id);

            return Result<string>.Ok("Password changed successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error changing password");
            return Result<string>.Fail("Error changing password", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        try
        {
            var user = await userRepository.GetByEmailAsync(dto.Email);
            // Do not reveal whether the email exists in the system.
            if (user == null)
                return Result<string>.Ok("If this email is registered, a reset code has been sent");

            var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

            user.ResetCode = code;
            user.ResetCodeExpiresAt = DateTime.UtcNow.AddMinutes(15);
            user.ResetCodeAttempts = 0;

            await userRepository.UpdateAsync(user);

            await emailService.SendAsync(new EmailMessageDto
            {
                To = dto.Email,
                Subject = "Password reset code",
                Body = $"Your password reset code is: {code}. It will expire in 15 minutes. " +
                       "If you did not request a password reset, please ignore this email."
            });

            return Result<string>.Ok("If this email is registered, a reset code has been sent");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error in ForgotPassword");
            return Result<string>.Fail("Error sending reset code", ErrorType.Unknown);
        }
    }

    public async Task<Result<bool>> VerifyCodeAsync(VerifyCodeDto dto)
    {
        try
        {
            var user = await userRepository.GetByEmailAsync(dto.Email);
            if (user == null)
                return Result<bool>.Fail("Invalid code", ErrorType.Validation);

            var attemptsResult = CheckResetAttempts(user);
            if (attemptsResult != null)
            {
                await userRepository.UpdateAsync(user);
                return Result<bool>.Fail(attemptsResult, ErrorType.Forbidden);
            }

            if (string.IsNullOrEmpty(user.ResetCode) || user.ResetCode != dto.Code)
            {
                user.ResetCodeAttempts++;
                await userRepository.UpdateAsync(user);
                return Result<bool>.Fail("Invalid code", ErrorType.Validation);
            }

            if (user.ResetCodeExpiresAt is null || user.ResetCodeExpiresAt < DateTime.UtcNow)
                return Result<bool>.Fail("Code expired", ErrorType.Validation);

            return Result<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error in VerifyCode");
            return Result<bool>.Fail("Error verifying code", ErrorType.Unknown);
        }
    }

    public async Task<Result<string>> ResetPasswordAsync(ResetPasswordDto dto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword.Length < 6)
                return Result<string>.Fail("New password must be at least 6 characters", ErrorType.Validation);

            var user = await userRepository.GetByEmailAsync(dto.Email);
            if (user == null)
                return Result<string>.Fail("Invalid code", ErrorType.Validation);

            var attemptsResult = CheckResetAttempts(user);
            if (attemptsResult != null)
            {
                await userRepository.UpdateAsync(user);
                return Result<string>.Fail(attemptsResult, ErrorType.Forbidden);
            }

            if (string.IsNullOrEmpty(user.ResetCode) || user.ResetCode != dto.Code)
            {
                user.ResetCodeAttempts++;
                await userRepository.UpdateAsync(user);
                return Result<string>.Fail("Invalid code", ErrorType.Validation);
            }

            if (user.ResetCodeExpiresAt is null || user.ResetCodeExpiresAt < DateTime.UtcNow)
                return Result<string>.Fail("Code expired", ErrorType.Validation);

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            user.ResetCode = null;
            user.ResetCodeExpiresAt = null;
            user.ResetCodeAttempts = 0;

            await userRepository.UpdateAsync(user);
            await refreshTokenRepository.RevokeAllForUserAsync(user.Id);

            return Result<string>.Ok("Password reset successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error in ResetPassword");
            return Result<string>.Fail("Error resetting password", ErrorType.Unknown);
        }
    }

    private static string? CheckResetAttempts(User user)
    {
        return user.ResetCodeAttempts >= MaxResetCodeAttempts
            ? "Too many attempts. Please request a new code"
            : null;
    }

    private async Task<string> IssueRefreshTokenAsync(int userId)
    {
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        await refreshTokenRepository.AddAsync(new RefreshToken
        {
            UserId = userId,
            TokenHash = HashToken(rawToken),
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiryDays)
        });

        return rawToken;
    }

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes);
    }

    private static UserInfoDto BuildUserInfo(User user, string accessToken, string refreshToken) => new()
    {
        AccessToken = accessToken,
        RefreshToken = refreshToken,
        User = new GetUserDto
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Role = user.Role,
            AvatarUrl = user.AvatarUrl,
            IsActive = user.IsActive,
            RegisteredAt = user.RegisteredAt
        }
    };
}
