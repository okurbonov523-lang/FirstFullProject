using Application.DTOs.ChatDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/course-groups")]
[ApiController]
[Authorize]
public class CourseGroupController(ICourseGroupService courseGroupService) : BaseController
{
    [HttpGet("my")]
    public async Task<IActionResult> GetMy()
    {
        var result = await courseGroupService.GetMyGroupsAsync(CurrentUserId);
        return Ok(result);
    }

    [HttpGet("{id:int}/messages")]
    public async Task<IActionResult> GetMessages(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var result = await courseGroupService.GetMessagesAsync(id, CurrentUserId, page, pageSize);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [HttpPost("{id:int}/messages")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> SendMessage(int id, [FromForm] SendGroupMessageDto dto, IFormFile? file)
    {
        var result = await courseGroupService.SendMessageAsync(id, CurrentUserId, dto, file);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpGet("by-course/{courseId:int}")]
    public async Task<IActionResult> GetByCourse(int courseId)
    {
        var result = await courseGroupService.GetByCourseAsync(courseId, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCourseGroupDto dto)
    {
        var result = await courseGroupService.CreateGroupAsync(dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpGet("{id:int}/members")]
    public async Task<IActionResult> GetMembers(int id)
    {
        var result = await courseGroupService.GetMembersAsync(id, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost("{id:int}/members/{userId:int}")]
    public async Task<IActionResult> AddMember(int id, int userId)
    {
        var result = await courseGroupService.AddMemberAsync(id, userId, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpDelete("{id:int}/members/{userId:int}")]
    public async Task<IActionResult> RemoveMember(int id, int userId)
    {
        var result = await courseGroupService.RemoveMemberAsync(id, userId, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}
