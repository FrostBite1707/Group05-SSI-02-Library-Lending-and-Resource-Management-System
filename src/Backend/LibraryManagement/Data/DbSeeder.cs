using LibraryManagement.Data;
using LibraryManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, ILogger logger)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        try
        {
            if (!await db.Database.CanConnectAsync())
            {
                logger.LogInformation("Database not reachable during startup; skipping seeding.");
                return;
            }

            await SeedRolesAsync(db);
            await SeedMembershipTypesAsync(db);
            await SeedAdminUserAsync(db, passwordHasher);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Database seeding skipped or failed (ensure migrations have been applied).");
        }
    }

    private static async Task SeedRolesAsync(LibraryDbContext db)
    {
        var requiredRoles = new[]
        {
            new Role { RoleName = nameof(RoleName.ADMINISTRATOR), Description = "Full system administration access" },
            new Role { RoleName = nameof(RoleName.LIBRARIAN), Description = "Catalogue, reader, lending, returns, and payment operations" },
            new Role { RoleName = nameof(RoleName.READER), Description = "Catalogue search, self-reservations, and own loans/renewals" },
            new Role { RoleName = nameof(RoleName.LIBRARY_MANAGER), Description = "Reporting, oversight, and penalty waiver approval" }
        };

        var existingNames = await db.Roles
            .Select(r => r.RoleName)
            .ToListAsync();

        var missing = requiredRoles
            .Where(r => !existingNames.Contains(r.RoleName))
            .ToList();

        if (missing.Count > 0)
        {
            db.Roles.AddRange(missing);
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedMembershipTypesAsync(LibraryDbContext db)
    {
        if (await db.MembershipTypes.AnyAsync())
        {
            return;
        }

        db.MembershipTypes.AddRange(
            new MembershipType
            {
                Name = "Standard",
                MaxActiveLoans = 5,
                LoanDays = 14,
                MaxRenewals = 2,
                RenewalDays = 7,
                MaxReservations = 3,
                FinePerDay = 1.00m,
                MaxFinePerLoan = 25.00m,
                AnnualFee = 20.00m,
                BlockThreshold = 10.00m
            },
            new MembershipType
            {
                Name = "Student",
                MaxActiveLoans = 8,
                LoanDays = 21,
                MaxRenewals = 3,
                RenewalDays = 7,
                MaxReservations = 5,
                FinePerDay = 0.50m,
                MaxFinePerLoan = 15.00m,
                AnnualFee = 10.00m,
                BlockThreshold = 15.00m
            },
            new MembershipType
            {
                Name = "Premium",
                MaxActiveLoans = 12,
                LoanDays = 30,
                MaxRenewals = 3,
                RenewalDays = 14,
                MaxReservations = 8,
                FinePerDay = 0.50m,
                MaxFinePerLoan = 20.00m,
                AnnualFee = 50.00m,
                BlockThreshold = 25.00m
            });

        await db.SaveChangesAsync();
    }

    private static async Task SeedAdminUserAsync(LibraryDbContext db, IPasswordHasher<User> passwordHasher)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        var adminRole = await db.Roles.FirstOrDefaultAsync(r => r.RoleName == nameof(RoleName.ADMINISTRATOR));
        if (adminRole is null)
        {
            return;
        }

        var admin = new User
        {
            RoleId = adminRole.RoleId,
            Username = "admin",
            FullName = "System Administrator",
            Email = "admin@library.local",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, "Admin@1234");

        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }
}

