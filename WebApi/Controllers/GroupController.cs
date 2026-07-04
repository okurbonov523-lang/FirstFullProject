using Application.DTOs.GroupDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/groups")]
[ApiController]
[Authorize]
public class GroupController : BaseController
{
    private readonly IGroupService _groupService;

    public GroupController(IGroupService groupService)
    {
        _groupService = groupService;
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] GroupFilterDto filter)
    {
        var result = await _groupService.GetFilteredAsync(filter);
        return Ok(result);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMy([FromQuery] GroupFilterDto filter)
    {
        var result = await _groupService.GetMyAsync(CurrentUserId, CurrentUserRole, filter);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _groupService.GetByIdAsync(id, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [HttpGet("{id:int}/students")]
    public async Task<IActionResult> GetStudents(int id)
    {
        var result = await _groupService.GetStudentsAsync(id, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGroupDto dto)
    {
        var result = await _groupService.CreateAsync(dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateGroupDto dto)
    {
        var result = await _groupService.UpdateAsync(id, dto, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _groupService.DeleteAsync(id, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost("{id:int}/students/{studentId:int}")]
    public async Task<IActionResult> AddStudent(int id, int studentId)
    {
        var result = await _groupService.AddStudentAsync(id, studentId, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpDelete("{id:int}/students/{studentId:int}")]
    public async Task<IActionResult> RemoveStudent(int id, int studentId)
    {
        var result = await _groupService.RemoveStudentAsync(id, studentId, CurrentUserId, CurrentUserRole);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}
