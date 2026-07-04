using Application.DTOs.EnrollmentDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Controllers;

[Route("api/enrollments")]
[ApiController]
public class EnrollmentController : BaseController
{
    private readonly IEnrollmentService _enrollmentService;

    public EnrollmentController(IEnrollmentService enrollmentService)
    {
        _enrollmentService = enrollmentService;
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] EnrollmentFilterDto filter)
    {
        var result = await _enrollmentService.GetFilteredAsync(filter);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Student")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEnrollmentDto dto)
    {
        var result = await _enrollmentService.CreateAsync(dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Student")]
    [HttpPut("{id:int}/progress")]
    public async Task<IActionResult> UpdateProgress(int id, [FromBody] UpdateEnrollmentDto dto)
    {
        var result = await _enrollmentService.UpdateAsync(id, dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Student")]
    [HttpGet("my")]
    public async Task<IActionResult> GetMyEnrollments([FromQuery] EnrollmentFilterDto filter)
    {
        var result = await _enrollmentService.GetMyAsync(CurrentUserId, filter);
        return Ok(result);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _enrollmentService.DeleteAsync(id);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}