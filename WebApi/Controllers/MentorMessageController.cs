using Application.DTOs.MentorMessageDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/mentor-messages")]
[ApiController]
[Authorize(Roles = "Instructor,Student")]
public class MentorMessageController(IMentorDirectMessageService mentorMessageService) : BaseController
{
    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations()
    {
        var result = await mentorMessageService.GetMyConversationsAsync(CurrentUserId);
        return Ok(result);
    }

    [HttpGet("partners")]
    public async Task<IActionResult> GetPartners()
    {
        var result = await mentorMessageService.GetAvailablePartnersAsync(CurrentUserId, CurrentUserRole);
        return Ok(result);
    }

    [HttpGet("{otherUserId:int}")]
    public async Task<IActionResult> GetThread(int otherUserId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var result = await mentorMessageService.GetThreadAsync(otherUserId, CurrentUserId, page, pageSize);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Send([FromForm] SendMentorMessageDto dto, IFormFile? file)
    {
        var result = await mentorMessageService.SendAsync(dto, CurrentUserId, file);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [HttpPut("{otherUserId:int}/read")]
    public async Task<IActionResult> MarkRead(int otherUserId)
    {
        var result = await mentorMessageService.MarkThreadAsReadAsync(otherUserId, CurrentUserId);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}
