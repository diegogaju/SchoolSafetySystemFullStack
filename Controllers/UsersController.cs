using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolSafetyManagementSystem.Models;
using SchoolSafetyManagementSystem.ViewModels;

namespace SchoolSafetyManagementSystem.Controllers;

[Authorize(Roles = "Administrator")]
public class UsersController : Controller
{
    private static readonly string[] SupportedRoles = ["Administrator", "SafetyStaff"];
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UsersController(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    /// <summary>
    /// Displays a list of all users with their assigned roles.
    /// </summary>
    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(user => user.DisplayName)
            .ToListAsync();
        var items = new List<UserListItemViewModel>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            items.Add(new UserListItemViewModel
            {
                UserId = user.Id,
                Email = user.Email ?? user.UserName ?? string.Empty,
                DisplayName = user.DisplayName,
                Role = roles.FirstOrDefault() ?? "Unassigned",
                EmailConfirmed = user.EmailConfirmed
            });
        }

        return View(items);
    }

    /// <summary>
    /// Renders the user creation form with available roles.
    /// </summary>
    public async Task<IActionResult> Create()
    {
        var model = new UserFormViewModel();
        await PopulateRolesAsync(model);
        return View(model);
    }

    /// <summary>
    /// Handles user creation form submission, creates the Identity user, and assigns the selected role.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        await PopulateRolesAsync(model);
        await ValidateRoleAsync(model.Role);

        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "A password is required for a new user.");
        }

        if (!string.IsNullOrWhiteSpace(model.Email) &&
            await _userManager.FindByEmailAsync(model.Email.Trim()) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "A user with this email already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            DisplayName = model.DisplayName.Trim(),
            EmailConfirmed = true
        };
        var createResult = await _userManager.CreateAsync(user, model.Password!);
        if (!createResult.Succeeded)
        {
            AddIdentityErrors(createResult);
            return View(model);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, model.Role);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            AddIdentityErrors(roleResult);
            return View(model);
        }

        TempData["SuccessMessage"] = $"User {user.DisplayName} was created successfully.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Renders the edit form pre-populated with the existing user data and current role.
    /// </summary>
    public async Task<IActionResult> Edit(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var roles = await _userManager.GetRolesAsync(user);
        var model = new UserFormViewModel
        {
            UserId = user.Id,
            Email = user.Email ?? user.UserName ?? string.Empty,
            DisplayName = user.DisplayName,
            Role = roles.FirstOrDefault() ?? "SafetyStaff"
        };
        await PopulateRolesAsync(model);
        return View(model);
    }

    /// <summary>
    /// Handles the edit form submission, updates user details, and reassigns the role if changed.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, UserFormViewModel model)
    {
        if (id != model.UserId)
        {
            return NotFound();
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        await PopulateRolesAsync(model);
        await ValidateRoleAsync(model.Role);
        var duplicate = string.IsNullOrWhiteSpace(model.Email)
            ? null
            : await _userManager.FindByEmailAsync(model.Email.Trim());
        if (duplicate is not null && duplicate.Id != user.Id)
        {
            ModelState.AddModelError(nameof(model.Email), "A user with this email already exists.");
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (currentUserId == user.Id && model.Role != "Administrator")
        {
            ModelState.AddModelError(nameof(model.Role), "You cannot remove your own Administrator role.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        user.Email = model.Email.Trim();
        user.UserName = model.Email.Trim();
        user.DisplayName = model.DisplayName.Trim();
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            AddIdentityErrors(updateResult);
            return View(model);
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        var rolesToRemove = currentRoles.Except([model.Role]).ToArray();
        if (rolesToRemove.Length > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
            {
                AddIdentityErrors(removeResult);
                return View(model);
            }
        }

        if (!currentRoles.Contains(model.Role))
        {
            var addResult = await _userManager.AddToRoleAsync(user, model.Role);
            if (!addResult.Succeeded)
            {
                AddIdentityErrors(addResult);
                return View(model);
            }
        }

        TempData["SuccessMessage"] = $"User {user.DisplayName} was updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateRolesAsync(UserFormViewModel model)
    {
        var roles = await _roleManager.Roles
            .Where(role => role.Name == "Administrator" || role.Name == "SafetyStaff")
            .OrderBy(role => role.Name)
            .Select(role => role.Name!)
            .ToListAsync();
        model.Roles = roles.Select(role => new SelectListItem(role, role, role == model.Role));
    }

    private async Task ValidateRoleAsync(string role)
    {
        if (!SupportedRoles.Contains(role) || !await _roleManager.RoleExistsAsync(role))
        {
            ModelState.AddModelError(nameof(UserFormViewModel.Role), "Select a supported system role.");
        }
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
