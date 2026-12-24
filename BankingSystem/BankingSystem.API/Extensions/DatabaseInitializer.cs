using BankingSystem.Core.Models;
using BankingSystem.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BankingSystem.API.Extensions
{
    public static class DatabaseInitializer
    {
        public const string AdminRole = "Admin";
        public const string CustomerRole = "Customer";
        public const string SuperAdminRole = "SuperAdmin";

        public static async Task InitializeAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var sp = scope.ServiceProvider;
            var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("BankingSystem.API.DatabaseInitializer");

            if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
            {
                logger.LogInformation("Applying pending database migrations");
                await sp.GetRequiredService<AppDbContext>().Database.MigrateAsync();
            }

            await SeedRolesAsync(sp, logger);
            await SeedAdminAsync(sp, app.Configuration, logger);
        }

        private static async Task SeedRolesAsync(IServiceProvider sp, ILogger logger)
        {
            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var role in new[] { AdminRole, CustomerRole, SuperAdminRole })
            {
                if (await roleManager.RoleExistsAsync(role))
                    continue;

                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded)
                    throw new InvalidOperationException(
                        $"Could not create role '{role}': {string.Join("; ", result.Errors.Select(e => e.Description))}");

                logger.LogInformation("Created role {Role}", role);
            }
        }

        private static async Task EnsureRolesAsync(UserManager<AppUser> userManager, AppUser user, ILogger logger)
        {
            foreach (var role in new[] { AdminRole, SuperAdminRole })
            {
                if (await userManager.IsInRoleAsync(user, role))
                    continue;

                var result = await userManager.AddToRoleAsync(user, role);
                if (!result.Succeeded)
                    throw new InvalidOperationException(
                        $"Could not assign the {role} role: {string.Join("; ", result.Errors.Select(e => e.Description))}");

                logger.LogWarning("Seed account {UserId} granted the {Role} role", user.Id, role);
            }
        }

        private static async Task SeedAdminAsync(IServiceProvider sp, IConfiguration config, ILogger logger)
        {
            var email = config["Seed:AdminEmail"];
            var password = config["Seed:AdminPassword"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogInformation("No admin seed configured (Seed:AdminEmail / Seed:AdminPassword); skipping");
                return;
            }

            var userManager = sp.GetRequiredService<UserManager<AppUser>>();

            var existing = await userManager.FindByEmailAsync(email);
            if (existing is not null)
            {
                // Anyone can register any address, so an unconfirmed account may not belong to the administrator.
                if (!existing.EmailConfirmed && !await userManager.IsInRoleAsync(existing, AdminRole))
                {
                    logger.LogError(
                        "Seed:AdminEmail belongs to the unconfirmed account {UserId}; it was not made an administrator. Confirm its email or use another address",
                        existing.Id);
                    return;
                }

                await EnsureRolesAsync(userManager, existing, logger);
                return;
            }

            var admin = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = config["Seed:AdminFullName"] ?? "Administrator",
                Birthday = new DateTime(1990, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            var create = await userManager.CreateAsync(admin, password);
            if (!create.Succeeded)
                throw new InvalidOperationException(
                    $"Could not create the seed admin: {string.Join("; ", create.Errors.Select(e => e.Description))}");

            await EnsureRolesAsync(userManager, admin, logger);

            logger.LogWarning("Seed admin {UserId} created", admin.Id);
        }
    }
}
