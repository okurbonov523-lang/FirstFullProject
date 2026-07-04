using Application.Common;
using Application.DTOs.UserDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface IUserService
{
    Task<PagedResult<GetUserDto>> GetAllAsync();
    Task<PagedResult<GetUserDto>> GetFilteredAsync(UserFilterDto filter);

    Task<Result<GetUserDto?>> GetByIdAsync(int id);
    Task<Result<string>> CreateAsync(CreateUserDto dto);
    Task<Result<string>> UpdateAsync(int id, UpdateUserDto dto);
    Task<Result<string>> DeleteAsync(int id);
}

