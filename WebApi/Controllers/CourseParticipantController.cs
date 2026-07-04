using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/courses")]
[ApiController]
[Authorize]
public class CourseParticipantController(ICourseParticipantService participantService) : BaseController
{
    [HttpGet("{courseId:int}/participants")]
    public async Task<IActionResult> GetByCourse(int courseId)
    {
        var result = await participantService.GetByCourseAsync(courseId, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}
