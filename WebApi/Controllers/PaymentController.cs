using Application.DTOs.PaymentDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Route("api/payments")]
[ApiController]
[Authorize]
public class PaymentController : BaseController
{
    private readonly IPaymentService _paymentService;

    public PaymentController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaymentFilterDto filter)
    {
        var result = await _paymentService.GetFilteredAsync(filter);
        return Ok(result);
    }

    [Authorize(Roles = "Student")]
    [HttpGet("my")]
    public async Task<IActionResult> GetMy([FromQuery] PaymentFilterDto filter)
    {
        var result = await _paymentService.GetMyAsync(CurrentUserId, filter);
        return Ok(result);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _paymentService.GetByIdAsync(id);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePaymentDto dto)
    {
        var result = await _paymentService.CreateAsync(dto);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdatePaymentStatusDto dto)
    {
        var result = await _paymentService.UpdateStatusAsync(id, dto);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _paymentService.DeleteAsync(id);
        if (!result.IsSuccess) return HandleError(result);
        return Ok(result);
    }
}
