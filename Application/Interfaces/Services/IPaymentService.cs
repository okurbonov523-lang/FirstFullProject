using Application.Common;
using Application.DTOs.PaymentDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface IPaymentService
{
    Task<PagedResult<GetPaymentDto>> GetFilteredAsync(PaymentFilterDto filter);
    Task<PagedResult<GetPaymentDto>> GetMyAsync(int currentUserId, PaymentFilterDto filter);
    Task<Result<GetPaymentDto?>> GetByIdAsync(int id);

    Task<Result<string>> CreateAsync(CreatePaymentDto dto);
    Task<Result<string>> UpdateStatusAsync(int id, UpdatePaymentStatusDto dto);
    Task<Result<string>> DeleteAsync(int id);
}
