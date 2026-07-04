using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/groups/{groupId:int}/journal")]
[ApiController]
[Authorize(Roles = "Admin,Instructor")]
public class GroupJournalController : BaseController
{
    private readonly IExamService _examService;

    public GroupJournalController(IExamService examService)
    {
        _examService = examService;
    }

    [HttpGet("weekly-averages")]
    public async Task<IActionResult> GetWeeklyAverages(int groupId)
    {
        var result = await _examService.GetWeeklyAveragesAsync(groupId, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}
