using Application.DTOs.CourseDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Controllers;

[Route("api/courses")]
[ApiController]
public class CourseController : BaseController
{
    private readonly ICourseService _courseService;

    public CourseController(ICourseService courseService)
    {
        _courseService = courseService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] CourseFilterDto filter)
    {
        var result = await _courseService.GetFilteredAsync(filter);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _courseService.GetByIdAsync(id);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCourseDto dto)
    {
        var result = await _courseService.CreateAsync(dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCourseDto dto)
    {
        var result = await _courseService.UpdateAsync(id, dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPatch("{id:int}/publish")]
    public async Task<IActionResult> SetPublished(int id, [FromBody] bool isPublished)
    {
        var result = await _courseService.SetPublishedAsync(id, isPublished, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _courseService.DeleteAsync(id, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}