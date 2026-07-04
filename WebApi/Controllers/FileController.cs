using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/files")]
[Authorize(Roles = "Admin,Instructor")]
public class FileController : BaseController
{
    private readonly IFileService _fileService;
    private readonly ICourseRepository _courseRepository;

    public FileController(IFileService fileService, ICourseRepository courseRepository)
    {
        _fileService = fileService;
        _courseRepository = courseRepository;
    }

    [HttpPost("thumbnail/{courseId:int}")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadThumbnail(int courseId, IFormFile file)
    {
        var course = await _courseRepository.GetByIdAsync(courseId);
        if (course == null)
            return NotFound(new { message = "Course not found." });

        if (CurrentUserRole == Roles.Instructor && course.InstructorId != CurrentUserId)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "You can only manage files of your own courses." });

        if (file == null || file.Length == 0)
            return BadRequest("File is empty or not provided.");

        try
        {
            var path = await _fileService.UploadThumbnailAsync(file, courseId);

            if (string.IsNullOrEmpty(path))
                return BadRequest("File could not be uploaded.");

            return Ok(new { filePath = path });
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("delete/{courseId:int}")]
    public async Task<IActionResult> DeleteFile(int courseId, [FromQuery] string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return BadRequest("filePath is required.");

        var course = await _courseRepository.GetByIdAsync(courseId);
        if (course == null)
            return NotFound(new { message = "Course not found." });

        if (CurrentUserRole == Roles.Instructor && course.InstructorId != CurrentUserId)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "You can only manage files of your own courses." });

        var result = await _fileService.DeleteFileAsync(filePath);

        if (!result)
            return NotFound(new { message = "File not found or could not be deleted." });

        return Ok(new { message = "File deleted successfully." });
    }
}