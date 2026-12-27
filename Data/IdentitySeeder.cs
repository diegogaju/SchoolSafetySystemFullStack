using Microsoft.AspNetCore.Identity;
using SchoolSafetyManagementSystem.Models;

namespace SchoolSafetyManagementSystem.Data;

/// <summary>
/// Runs once at startup to ensure the required roles and default
/// admin/staff accounts exist. Credentials are read from configuration
/// so they are never hardcoded in source.
/// </summary>
public static class IdentitySeeder
{
    /// <summary>
    /// Creates the Administrator and SafetyStaff roles if they are missing,
    /// then seeds the two default users defined in appsettings or user secrets.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        var roles = new[] { "Administrator", "SafetyStaff" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                EnsureSuccess(result, $"creating role {role}");
            }
        }

        await SeedUserAsync(
            userManager,
            configuration["SeedUsers:Administrator:Email"],
            configuration["SeedUsers:Administrator:Password"],
            "System Administrator",
            "Administrator");

        await SeedUserAsync(
            userManager,
            configuration["SeedUsers:SafetyStaff:Email"],
            configuration["SeedUsers:SafetyStaff:Password"],
            "Safety Staff",
            "SafetyStaff");
    }

    private static async Task SeedUserAsync(
        UserManager<ApplicationUser> userManager,
        string? email,
        string? password,
        string displayName,
        string role)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException($"Seed user settings for {role} are missing.");
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = userManager.Users.FirstOrDefault(existingUser => existingUser.DisplayName == displayName);
            if (user is not null)
            {
                user.Email = email;
                user.UserName = email;
                user.EmailConfirmed = true;
                var updateResult = await userManager.UpdateAsync(user);
                EnsureSuccess(updateResult, $"updating {role} user email");
            }
            else
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    DisplayName = displayName,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(user, password);
                EnsureSuccess(createResult, $"creating {role} user");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            EnsureSuccess(roleResult, $"assigning {role} role");
        }
    }

    private static void EnsureSuccess(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Error {operation}: {errors}");
        }
    }
}
