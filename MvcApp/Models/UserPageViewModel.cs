using Application.DTOs.UserDto;
using Domain.Entities;

namespace MvcApp.Models;

public class UserPageViewModel
{
    public List<User>? Users { get; set; }
    public CreateUserDto? Dto { get; set; }
    public UpdateUserDto? UpDto { get; set; }
    public string? ErrorMessage { get; set; }
    public bool ShowModel { get; set; }
}