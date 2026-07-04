using Application.Common;
using Application.DTOs.NotificationDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class NotificationApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<PagedResult<GetNotificationDto>> GetMyAsync(NotificationFilterDto filter) =>
        GetPagedAsync<GetNotificationDto>($"api/notifications/my{QueryStringBuilder.Build(filter)}");

    public Task<Result<string>> MarkAsReadAsync(int id) => PutAsync<object?>($"api/notifications/{id}/read", null);

    public Task<Result<string>> MarkAllAsReadAsync() => PutAsync<object?>("api/notifications/read-all", null);
}
