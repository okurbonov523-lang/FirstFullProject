using Application.DTOs.MeDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/me")]
[ApiController]
[Authorize]
public class MeController : BaseController
{
    private readonly IMeService _meService;

    public MeController(IMeService meService)
    {
        _meService = meService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMe()
    {
        var result = await _meService.GetMeAsync(CurrentUserId);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateMeDto dto)
    {
        var result = await _meService.UpdateMeAsync(CurrentUserId, CurrentUserRole, dto);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [HttpPost("avatar")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadAvatar(IFormFile file)
    {
        var result = await _meService.UploadAvatarAsync(CurrentUserId, file);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(new { avatarUrl = result.Data });
    }
}
