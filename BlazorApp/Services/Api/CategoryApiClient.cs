using Application.Common;
using Application.DTOs.CategoryDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class CategoryApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<PagedResult<GetCategoryDto>> GetFilteredAsync(CategoryFilterDto filter) =>
        GetPagedAsync<GetCategoryDto>($"api/categories{QueryStringBuilder.Build(filter)}");

    public Task<Result<string>> CreateAsync(CreateCategoryDto dto) => PostAsync("api/categories", dto);

    public Task<Result<string>> UpdateAsync(int id, UpdateCategoryDto dto) => PutAsync($"api/categories/{id}", dto);

    public Task<Result<string>> DeleteAsync(int id) => DeleteAsync($"api/categories/{id}");
}
