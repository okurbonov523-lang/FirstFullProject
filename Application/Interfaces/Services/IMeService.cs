using Application.Common;
using Application.DTOs.MeDto;
using Application.Results;
using Microsoft.AspNetCore.Http;

namespace Application.Interfaces.Services;

public interface IMeService
{
    Task<Result<GetMeDto>> GetMeAsync(int currentUserId);
    Task<Result<string>> UpdateMeAsync(int currentUserId, string currentUserRole, UpdateMeDto dto);
    Task<Result<string>> UploadAvatarAsync(int currentUserId, IFormFile file);
}
