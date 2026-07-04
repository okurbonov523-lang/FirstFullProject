using Application.Common;
using Application.DTOs.LessonMaterialDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace Application.Services;

public class LessonMaterialService(
    ILessonMaterialRepository materialRepository,
    ILessonRepository lessonRepository,
    IFileService fileService) : ILessonMaterialService
{
    private static readonly string[] VideoExtensions = [".mp4", ".mov", ".avi", ".webm", ".mkv"];

    public async Task<Result<List<GetLessonMaterialDto>>> GetByLessonAsync(int lessonId)
    {
        var materials = await materialRepository.GetByLessonAsync(lessonId);

        var dtos = materials.Select(m => new GetLessonMaterialDto
        {
            Id = m.Id,
            LessonId = m.LessonId,
            FileName = m.FileName,
            FileUrl = m.FileUrl,
            Type = m.Type.ToString(),
            SizeBytes = m.SizeBytes,
            UploadedAt = m.UploadedAt
        }).ToList();

        return Result<List<GetLessonMaterialDto>>.Ok(dtos);
    }

    public async Task<Result<string>> UploadAsync(int lessonId, IFormFile file, int currentUserId, string currentUserRole)
    {
        var lesson = await lessonRepository.GetByIdAsync(lessonId);
        if (lesson == null)
            return Result<string>.Fail("Lesson not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && lesson.Course.InstructorId != currentUserId)
            return Result<string>.Fail("You can only add materials to your own courses", ErrorType.Forbidden);

        if (file == null || file.Length == 0)
            return Result<string>.Fail("File is empty or not provided", ErrorType.Validation);

        try
        {
            var (path, size) = await fileService.UploadLessonMaterialAsync(file, lessonId);
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            var material = new LessonMaterial
            {
                LessonId = lessonId,
                FileName = file.FileName,
                FileUrl = path,
                SizeBytes = size,
                Type = VideoExtensions.Contains(extension) ? LessonMaterialType.Video : LessonMaterialType.Document
            };

            await materialRepository.AddAsync(material);

            return Result<string>.Ok("Material uploaded successfully");
        }
        catch (ArgumentException ex)
        {
            return Result<string>.Fail(ex.Message, ErrorType.Validation);
        }
    }

    public async Task<Result<string>> DeleteAsync(int id, int currentUserId, string currentUserRole)
    {
        var material = await materialRepository.GetByIdAsync(id);
        if (material == null)
            return Result<string>.Fail("Material not found", ErrorType.NotFound);

        if (currentUserRole == Roles.Instructor && material.Lesson.Course.InstructorId != currentUserId)
            return Result<string>.Fail("You can only delete materials of your own courses", ErrorType.Forbidden);

        await fileService.DeleteFileAsync(material.FileUrl);
        await materialRepository.DeleteAsync(material);

        return Result<string>.Ok("Material deleted successfully");
    }
}
