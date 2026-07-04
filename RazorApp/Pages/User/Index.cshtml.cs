using Application.DTOs.UserDto;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace RazorApp.Pages.User;

public class Index(IUserService userService) : PageModel
{
    public List<GetUserDto> Users { get; set; } = [];

    [BindProperty]
    public CreateUserDto NewUser { get; set; } = new();

    [BindProperty]
    public string? ConfirmPassword { get; set; }

    [BindProperty]
    public UpdateUserDto EditUser { get; set; } = new();

    [BindProperty]
    public int EditUserId { get; set; }

    [BindProperty]
    public int DeleteUserId { get; set; }

    [BindProperty]
    public int BlockDuration { get; set; } = 0;

    public string? ErrorMessage { get; set; }
    public string? SuccessMessage { get; set; }
    public string? ReopenModal { get; set; }

    public async Task OnGetAsync()
    {
        await LoadUsersAsync();
        SuccessMessage = TempData["SuccessMessage"] as string;
        ErrorMessage = TempData["ErrorMessage"] as string;
    }

    public async Task<IActionResult> OnPostCreateUserAsync()
    {
        if (NewUser.Password != ConfirmPassword)
        {
            ReopenModal = "create";
            ErrorMessage = "Password ва Confirm Password бояд якхела бошанд.";
            await LoadUsersAsync();
            return Page();
        }

        var result = await userService.CreateAsync(NewUser);
        if (!result.IsSuccess)
        {
            ReopenModal = "create";
            ErrorMessage = result.Error;
            await LoadUsersAsync();
            return Page();
        }

        TempData["SuccessMessage"] = "Корбар бомуваффақият сабт шуд.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditUserAsync()
    {
        // Обработка блокировки
        
        var result = await userService.UpdateAsync(EditUserId, EditUser);

        if (!result.IsSuccess)
        {
            ReopenModal = "edit";
            ErrorMessage = result.Error;
            await LoadUsersAsync();
            return Page();
        }

        TempData["SuccessMessage"] = "Маълумоти корбар нав карда шуд.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteUserAsync()
    {
        var result = await userService.DeleteAsync(DeleteUserId);

        if (!result.IsSuccess)
            TempData["ErrorMessage"] = result.Error;
        else
            TempData["SuccessMessage"] = "Корбар нест карда шуд.";

        return RedirectToPage();
    }

    private async Task LoadUsersAsync()
    {
        var paged = await userService.GetAllAsync();
        Users = paged.Items.ToList();
    }
}
