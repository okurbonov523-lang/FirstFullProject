using Application.DTOs.ReviewDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/reviews")]
[ApiController]
[Authorize(Roles = "Admin")]
public class ReviewsController : BaseController
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ReviewFilterDto filter)
    {
        var result = await _reviewService.GetFilteredAsync(filter);
        return Ok(result);
    }
}
