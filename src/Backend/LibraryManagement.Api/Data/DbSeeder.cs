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
            if (db.Database.IsRelational())
            {
                await db.Database.MigrateAsync();
            }

            if (!await db.Database.CanConnectAsync())
            {
                logger.LogInformation("Database not reachable during startup; skipping seeding.");
                return;
            }

            await SeedRolesAsync(db);
            await SeedMembershipTypesAsync(db);
            await SeedDemoUsersAsync(db, passwordHasher);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Database migration or seeding skipped or failed.");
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

    private static async Task SeedDemoUsersAsync(LibraryDbContext db, IPasswordHasher<User> passwordHasher)
    {
        var rolesByName = await db.Roles.ToDictionaryAsync(r => r.RoleName);
        var existingUsernames = (await db.Users.Select(u => u.Username).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var now = DateTime.UtcNow;
        var demoAccounts = new[]
        {
            (Username: "admin", FullName: "System Administrator", Email: "admin@library.local", Role: nameof(RoleName.ADMINISTRATOR), Password: "Admin@1234"),
            (Username: "librarian", FullName: "Head Librarian", Email: "librarian@library.local", Role: nameof(RoleName.LIBRARIAN), Password: "Librarian@1234"),
            (Username: "manager", FullName: "Library Manager", Email: "manager@library.local", Role: nameof(RoleName.LIBRARY_MANAGER), Password: "Manager@1234"),
            (Username: "reader1", FullName: "Demo Reader", Email: "reader1@library.local", Role: nameof(RoleName.READER), Password: "Reader@1234")
        };

        var addedUsers = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);
        foreach (var account in demoAccounts)
        {
            if (existingUsernames.Contains(account.Username) || !rolesByName.TryGetValue(account.Role, out var role))
            {
                continue;
            }

            var user = new User
            {
                RoleId = role.RoleId,
                Username = account.Username,
                FullName = account.FullName,
                Email = account.Email,
                IsActive = true,
                CreatedAt = now
            };
            user.PasswordHash = passwordHasher.HashPassword(user, account.Password);
            db.Users.Add(user);
            addedUsers[account.Username] = user;
        }

        if (addedUsers.Count > 0)
        {
            await db.SaveChangesAsync();
        }

        var readerUser = addedUsers.GetValueOrDefault("reader1")
            ?? await db.Users.FirstOrDefaultAsync(u => u.Username == "reader1");

        if (readerUser is not null && !await db.Readers.AnyAsync(r => r.UserId == readerUser.UserId))
        {
            var reader = new Reader
            {
                UserId = readerUser.UserId,
                CardNumber = "LIB-2026-000001",
                FullName = readerUser.FullName,
                Email = readerUser.Email,
                Phone = "0900000001",
                Status = ReaderStatus.ACTIVE,
                RegisteredAt = now
            };
            db.Readers.Add(reader);
            await db.SaveChangesAsync();

            var standardType = await db.MembershipTypes.FirstOrDefaultAsync(mt => mt.Name == "Standard")
                ?? await db.MembershipTypes.OrderBy(mt => mt.MembershipTypeId).FirstOrDefaultAsync();

            if (standardType is not null)
            {
                var startDate = DateOnly.FromDateTime(now);
                db.Memberships.Add(new Membership
                {
                    ReaderId = reader.ReaderId,
                    MembershipTypeId = standardType.MembershipTypeId,
                    StartDate = startDate,
                    EndDate = startDate.AddYears(1),
                    Status = MembershipStatus.ACTIVE,
                    FeePaid = standardType.AnnualFee
                });
                await db.SaveChangesAsync();
            }
        }
    }
}

