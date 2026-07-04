using Application.DTOs.ReviewDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Controllers;

[Route("api/courses/{courseId:int}/reviews")]
[ApiController]
public class ReviewController : BaseController
{
    private readonly IReviewService _reviewService;

    public ReviewController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(int courseId, [FromQuery] ReviewFilterDto filter)
    {
        filter.CourseId = courseId;
        var result = await _reviewService.GetFilteredAsync(filter);
        return Ok(result);
    }

    [Authorize(Roles = "Student")]
    [HttpPost]
    public async Task<IActionResult> Create(int courseId, [FromBody] CreateReviewDto dto)
    {
        dto.CourseId = courseId;
        var result = await _reviewService.CreateAsync(dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Student")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateReviewDto dto)
    {
        var result = await _reviewService.UpdateAsync(id, dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Student")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _reviewService.DeleteAsync(id, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}