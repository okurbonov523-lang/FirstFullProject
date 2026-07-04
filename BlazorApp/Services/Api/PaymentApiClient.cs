using Application.Common;
using Application.DTOs.PaymentDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class PaymentApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<PagedResult<GetPaymentDto>> GetFilteredAsync(PaymentFilterDto filter) =>
        GetPagedAsync<GetPaymentDto>($"api/payments{QueryStringBuilder.Build(filter)}");

    public Task<Result<string>> UpdateStatusAsync(int id, string status) =>
        PutAsync($"api/payments/{id}/status", new UpdatePaymentStatusDto { Status = status });
}
