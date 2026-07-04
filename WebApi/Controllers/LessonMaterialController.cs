using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/lessons/{lessonId:int}/materials")]
[ApiController]
public class LessonMaterialController : BaseController
{
    private readonly ILessonMaterialService _materialService;

    public LessonMaterialController(ILessonMaterialService materialService)
    {
        _materialService = materialService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(int lessonId)
    {
        var result = await _materialService.GetByLessonAsync(lessonId);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(210_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 210_000_000)]
    public async Task<IActionResult> Upload(int lessonId, IFormFile file)
    {
        var result = await _materialService.UploadAsync(lessonId, file, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int lessonId, int id)
    {
        var result = await _materialService.DeleteAsync(id, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}
