using Application.DTOs.ExamDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/groups/{groupId:int}/exams")]
[ApiController]
[Authorize]
public class ExamController : BaseController
{
    private readonly IExamService _examService;

    public ExamController(IExamService examService)
    {
        _examService = examService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(int groupId)
    {
        var result = await _examService.GetByGroupAsync(groupId, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost]
    public async Task<IActionResult> Create(int groupId, [FromBody] CreateExamDto dto)
    {
        var result = await _examService.CreateAsync(groupId, dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpDelete("{examId:int}")]
    public async Task<IActionResult> Delete(int groupId, int examId)
    {
        var result = await _examService.DeleteAsync(examId, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost("{examId:int}/results")]
    public async Task<IActionResult> Grade(int groupId, int examId, [FromBody] GradeExamDto dto)
    {
        var result = await _examService.GradeAsync(examId, dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [HttpGet("{examId:int}/results")]
    public async Task<IActionResult> GetResults(int groupId, int examId)
    {
        var result = await _examService.GetResultsAsync(examId, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}
