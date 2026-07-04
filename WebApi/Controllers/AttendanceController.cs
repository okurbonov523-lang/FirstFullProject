using Application.DTOs.AttendanceDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/groups/{groupId:int}/attendance")]
[ApiController]
[Authorize]
public class AttendanceController : BaseController
{
    private readonly IAttendanceService _attendanceService;

    public AttendanceController(IAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost]
    public async Task<IActionResult> Mark(int groupId, [FromBody] MarkAttendanceDto dto)
    {
        var result = await _attendanceService.MarkAsync(groupId, dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetJournal(int groupId, [FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var result = await _attendanceService.GetJournalAsync(groupId, CurrentUserId, CurrentUserRole, from, to);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}
