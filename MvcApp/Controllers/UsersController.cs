using Application.DTOs.UserDto;
using Application.Interfaces.Services;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using MvcApp.Models;

namespace MvcApp.Controllers;

public class UsersController : Controller
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    // GET /Users
    public async Task<IActionResult> Index(UserFilterDto filter)
    {
        var result = await _userService.GetFilteredAsync(filter);

        var vm = new UserPageViewModel
        {
            Users = result.Items.Select(u => new User
            {
                Id           = u.Id,
                FullName     = u.FullName,
                Email        = u.Email,
                Role         = u.Role,
                PhoneNumber  = u.PhoneNumber,
                IsActive     = u.IsActive,
                RegisteredAt = u.RegisteredAt
            }).ToList(),
            Dto  = new CreateUserDto(),
            UpDto = new UpdateUserDto(),
        };

        ViewBag.Filter     = filter;
        ViewBag.TotalCount = result.TotalCount;

        if (TempData["Error"] is string err)
            vm.ErrorMessage = err;

        return View(vm);
    }

    // POST /Users/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserDto Dto, UserFilterDto filter)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"]     = "Please fill all required fields.";
            TempData["ShowModal"] = "create";
            return RedirectToAction(nameof(Index), filter);
        }

        var result = await _userService.CreateAsync(Dto);

        if (!result.IsSuccess)
        {
            TempData["Error"]     = result.Error;
            TempData["ShowModal"] = "create";
        }
        else
        {
            TempData["Success"] = "User created successfully.";
        }

        return RedirectToAction(nameof(Index), filter);
    }

    // POST /Users/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateUserDto UpDto, UserFilterDto filter)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"]     = "Please fill all required fields.";
            TempData["ShowModal"] = $"edit-{id}";
            return RedirectToAction(nameof(Index), filter);
        }

        var result = await _userService.UpdateAsync(id, UpDto);

        if (!result.IsSuccess)
        {
            TempData["Error"]     = result.Error;
            TempData["ShowModal"] = $"edit-{id}";
        }
        else
        {
            TempData["Success"] = "User updated successfully.";
        }

        return RedirectToAction(nameof(Index), filter);
    }

    // POST /Users/Delete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, UserFilterDto filter)
    {
        var result = await _userService.DeleteAsync(id);

        if (!result.IsSuccess)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "User deleted.";

        return RedirectToAction(nameof(Index), filter);
    }
}
