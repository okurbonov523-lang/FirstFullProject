using Application.Interfaces.Services;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.Persistense.Services;

public class FileService : IFileService
{
    private readonly string _rootPath;
    private readonly string _thumbnailPath;
    private readonly string _avatarPath;
    private readonly string _materialPath;
    private readonly string _chatPath;

    private static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly string[] DocumentExtensions = [".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".txt"];
    private static readonly string[] VideoExtensions = [".mp4", ".mov", ".avi", ".webm", ".mkv"];
    private static readonly string[] ChatExtensions = [.. ImageExtensions, .. DocumentExtensions, .. VideoExtensions, ".zip", ".rar"];

    private const long MaxImageSize = 5 * 1024 * 1024;
    private const long MaxMaterialSize = 200 * 1024 * 1024;
    private const long MaxChatFileSize = 50 * 1024 * 1024;

    public FileService()
    {
        _rootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        _thumbnailPath = Path.Combine(_rootPath, "uploads", "thumbnails");
        _avatarPath = Path.Combine(_rootPath, "uploads", "avatars");
        _materialPath = Path.Combine(_rootPath, "uploads", "materials");
        _chatPath = Path.Combine(_rootPath, "uploads", "chat");

        Directory.CreateDirectory(_thumbnailPath);
        Directory.CreateDirectory(_avatarPath);
        Directory.CreateDirectory(_materialPath);
        Directory.CreateDirectory(_chatPath);
    }

    public async Task<string> UploadThumbnailAsync(IFormFile file, int courseId)
    {
        ValidateFile(file, ImageExtensions, MaxImageSize);
        return await SaveFileAsync(file, _thumbnailPath, "uploads/thumbnails", $"course-{courseId}");
    }

    public async Task<string> UploadAvatarAsync(IFormFile file, int userId)
    {
        ValidateFile(file, ImageExtensions, MaxImageSize);
        return await SaveFileAsync(file, _avatarPath, "uploads/avatars", $"user-{userId}");
    }

    public async Task<(string Path, long SizeBytes)> UploadLessonMaterialAsync(IFormFile file, int lessonId)
    {
        ValidateFile(file, [.. DocumentExtensions, .. VideoExtensions], MaxMaterialSize);
        var path = await SaveFileAsync(file, _materialPath, "uploads/materials", $"lesson-{lessonId}");
        return (path, file.Length);
    }

    public async Task<string> UploadChatFileAsync(IFormFile file, string contextKey)
    {
        ValidateFile(file, ChatExtensions, MaxChatFileSize);
        return await SaveFileAsync(file, _chatPath, "uploads/chat", contextKey);
    }

    public Task<bool> DeleteFileAsync(string filePath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return Task.FromResult(false);

            var relativePath = filePath.TrimStart('/', '\\');
            var fullPath = Path.GetFullPath(Path.Combine(_rootPath, relativePath));

            var allowedRoots = new[] { _thumbnailPath, _avatarPath, _materialPath, _chatPath };
            if (!allowedRoots.Any(root => fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase)))
                return Task.FromResult(false);

            if (File.Exists(fullPath))
                File.Delete(fullPath);

            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    private static void ValidateFile(IFormFile file, string[] allowedExtensions, long maxSize)
    {
        if (file == null! || file.Length == 0)
            throw new ArgumentException("File is empty or not provided.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
            throw new ArgumentException($"File type '{extension}' is not allowed. Allowed: {string.Join(", ", allowedExtensions)}");

        if (file.Length > maxSize)
            throw new ArgumentException($"File size must be less than {maxSize / 1024 / 1024}MB");
    }

    private static async Task<string> SaveFileAsync(IFormFile file, string physicalFolder, string publicFolder, string prefix)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{prefix}_{DateTime.UtcNow.Ticks}{extension}";
        var fullPath = Path.Combine(physicalFolder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/{publicFolder}/{fileName}";
    }
}
