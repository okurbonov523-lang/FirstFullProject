using Application.Common;
using Application.DTOs.LessonMaterialDto;
using Application.Results;
using Microsoft.AspNetCore.Http;

namespace Application.Interfaces.Services;

public interface ILessonMaterialService
{
    Task<Result<List<GetLessonMaterialDto>>> GetByLessonAsync(int lessonId);
    Task<Result<string>> UploadAsync(int lessonId, IFormFile file, int currentUserId, string currentUserRole);
    Task<Result<string>> DeleteAsync(int id, int currentUserId, string currentUserRole);
}
