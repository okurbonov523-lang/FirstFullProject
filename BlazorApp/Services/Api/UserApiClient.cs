using Application.Common;
using Application.DTOs.UserDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class UserApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<PagedResult<GetUserDto>> GetFilteredAsync(UserFilterDto filter) =>
        GetPagedAsync<GetUserDto>($"api/users{QueryStringBuilder.Build(filter)}");

    public Task<Result<GetUserDto?>> GetByIdAsync(int id) => GetResultAsync<GetUserDto?>($"api/users/{id}");

    public Task<Result<string>> CreateAsync(CreateUserDto dto) => PostAsync("api/users", dto);

    public Task<Result<string>> UpdateAsync(int id, UpdateUserDto dto) => PutAsync($"api/users/{id}", dto);

    public Task<Result<string>> DeleteAsync(int id) => DeleteAsync($"api/users/{id}");
}
