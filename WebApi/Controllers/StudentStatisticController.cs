using Application.DTOs.StudentStatisticDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/students")]
[ApiController]
[Authorize]
public class StudentStatisticController(IStudentStatisticService statisticService) : BaseController
{
    [HttpGet("me/statistic")]
    public async Task<IActionResult> GetMy()
    {
        var result = await statisticService.GetMyAsync(CurrentUserId);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [HttpGet("{studentId:int}/statistic")]
    public async Task<IActionResult> GetByStudentId(int studentId)
    {
        var result = await statisticService.GetByStudentIdAsync(studentId, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost("{studentId:int}/statistic/assignment-outcome")]
    public async Task<IActionResult> RecordAssignmentOutcome(int studentId, [FromBody] RecordAssignmentOutcomeDto dto)
    {
        await statisticService.RecordAssignmentOutcomeAsync(studentId, dto.OnTime);
        return Ok();
    }
}
