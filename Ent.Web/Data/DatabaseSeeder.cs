using Ent.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Ent.Web.Data
{
    public static class DatabaseSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // Apply migrations
            await context.Database.MigrateAsync();

            // Seed Roles
            string[] roles = { "Administrator", "IT_Support", "Manager" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Seed Admin User (optional).
            // Credentials come only from configuration, e.g. the environment variables
            // AdminSeed__Email and AdminSeed__Password. Nothing is hardcoded.
            // If either value is missing, admin seeding is skipped entirely.
            // An existing user is never modified, so a rotated password is never reset.
            await SeedAdminUserAsync(scope.ServiceProvider, userManager);
        }

        private static async Task SeedAdminUserAsync(IServiceProvider services, UserManager<ApplicationUser> userManager)
        {
            var config = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseSeeder).FullName!);

            var adminEmail = config["AdminSeed:Email"]?.Trim();
            var adminPassword = config["AdminSeed:Password"];

            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            {
                logger.LogInformation("AdminSeed is not configured; skipping admin user seeding.");
                return;
            }

            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser != null)
            {
                // Never touch an existing account (password, lockout or roles).
                return;
            }

            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "System Administrator",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(adminUser, adminPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Administrator");
                logger.LogInformation("Seeded initial administrator account.");
            }
            else
            {
                // Log Identity error codes only; never the credential values.
                logger.LogWarning("Admin user seeding failed: {ErrorCodes}",
                    string.Join(", ", result.Errors.Select(e => e.Code)));
            }
        }
    }
}
