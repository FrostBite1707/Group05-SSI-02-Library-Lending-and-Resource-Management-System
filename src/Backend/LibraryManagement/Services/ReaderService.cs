using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services;

public interface IReaderService
{
    Task<ReaderResponse> GetReaderResponseAsync(long readerId, CancellationToken ct = default);
    Task<ReaderResponse> RegisterReaderAsync(RegisterReaderRequest request, long staffUserId, CancellationToken ct = default);
    Task<(User User, long ReaderId)> RegisterAccountAsync(RegisterAccountRequest request, CancellationToken ct = default);
    Task<ReaderResponse> RenewMembershipAsync(long readerId, RenewMembershipRequest request, CancellationToken ct = default);
}

public class ReaderService : IReaderService
{
    private readonly LibraryDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;

    public ReaderService(LibraryDbContext db, IPasswordHasher<User> passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    public async Task<ReaderResponse> GetReaderResponseAsync(long readerId, CancellationToken ct = default)
    {
        var reader = await _db.Readers
            .AsNoTracking()
            .Include(r => r.Memberships)
                .ThenInclude(m => m.MembershipType)
            .FirstOrDefaultAsync(r => r.ReaderId == readerId, ct)
            ?? throw ApiException.NotFound("READER_NOT_FOUND", $"Reader {readerId} was not found.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var activeMembership = reader.Memberships
            .Where(m => m.Status == MembershipStatus.ACTIVE)
            .OrderByDescending(m => m.EndDate)
            .FirstOrDefault();

        var activeLoanCount = await _db.Loans
            .CountAsync(l => l.ReaderId == readerId && l.Status == LoanStatus.ACTIVE, ct);

        var activeReservationCount = await _db.Reservations
            .CountAsync(r => r.ReaderId == readerId && (r.Status == ReservationStatus.PENDING || r.Status == ReservationStatus.READY), ct);

        var unpaidPenaltyTotal = await _db.Penalties
            .Where(p => p.ReaderId == readerId && (p.Status == PenaltyStatus.UNPAID || p.Status == PenaltyStatus.PARTIALLY_PAID))
            .Select(p => p.Amount - p.AmountPaid)
            .SumAsync(ct);

        var (canBorrow, blockReason) = EvaluateBorrowEligibility(
            reader,
            activeMembership,
            activeLoanCount,
            unpaidPenaltyTotal,
            today);

        var maxLoans = activeMembership?.MembershipType.MaxActiveLoans ?? 0;
        var borrowLimitRemaining = Math.Max(0, maxLoans - activeLoanCount);

        var memberships = reader.Memberships
            .OrderByDescending(m => m.StartDate)
            .ThenByDescending(m => m.MembershipId)
            .Select(m => new MembershipResponse
            {
                MembershipId = m.MembershipId,
                MembershipType = m.MembershipType.Name,
                StartDate = m.StartDate,
                EndDate = m.EndDate,
                Status = m.Status,
                FeePaid = m.FeePaid,
                MaxActiveLoans = m.MembershipType.MaxActiveLoans,
                LoanDays = m.MembershipType.LoanDays,
                MaxRenewals = m.MembershipType.MaxRenewals,
                RenewalDays = m.MembershipType.RenewalDays,
                MaxReservations = m.MembershipType.MaxReservations,
                FinePerDay = m.MembershipType.FinePerDay,
                MaxFinePerLoan = m.MembershipType.MaxFinePerLoan
            })
            .ToArray();

        return new ReaderResponse
        {
            ReaderId = reader.ReaderId,
            CardNumber = reader.CardNumber,
            FullName = reader.FullName,
            Email = reader.Email,
            Phone = reader.Phone,
            Address = reader.Address,
            DateOfBirth = reader.DateOfBirth,
            Status = reader.Status,
            RegisteredAt = reader.RegisteredAt,
            CurrentMembership = activeMembership is null
                ? null
                : memberships.FirstOrDefault(m => m.MembershipId == activeMembership.MembershipId),
            Memberships = memberships,
            ActiveLoanCount = activeLoanCount,
            BorrowLimitRemaining = borrowLimitRemaining,
            ActiveReservationCount = activeReservationCount,
            UnpaidPenaltyTotal = unpaidPenaltyTotal,
            CanBorrow = canBorrow,
            BlockReason = blockReason
        };
    }

    public async Task<ReaderResponse> RegisterReaderAsync(
        RegisterReaderRequest request,
        long staffUserId,
        CancellationToken ct = default)
    {
        if (await _db.Readers.AnyAsync(r => r.Email == request.Email, ct))
        {
            throw ApiException.Conflict("DUPLICATE_EMAIL", $"A reader with email '{request.Email}' already exists.");
        }

        var membershipType = await ResolveMembershipTypeAsync(request.MembershipTypeId, request.Tier, defaultToStandard: true, ct);

        string? requestedCardNumber = string.IsNullOrWhiteSpace(request.ReaderCode)
            ? null
            : request.ReaderCode.Trim();
        if (requestedCardNumber is not null &&
            await _db.Readers.AnyAsync(r => r.CardNumber == requestedCardNumber, ct))
        {
            throw ApiException.Conflict("DUPLICATE_READER_CODE", $"A reader with code '{requestedCardNumber}' already exists.");
        }

        Role? readerRole = null;
        if (request.CreateLoginAccount)
        {
            if (await _db.Users.AnyAsync(u => u.Username == request.Username, ct))
            {
                throw ApiException.Conflict("DUPLICATE_USERNAME", $"Username '{request.Username}' is already taken.");
            }

            if (await _db.Users.AnyAsync(u => u.Email == request.Email, ct))
            {
                throw ApiException.Conflict("DUPLICATE_EMAIL", $"A user account with email '{request.Email}' already exists.");
            }

            readerRole = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == nameof(RoleName.READER), ct)
                ?? throw ApiException.Conflict("ROLE_NOT_CONFIGURED", "READER role is not seeded in the database.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        User? createdUser = null;
        if (request.CreateLoginAccount && readerRole is not null)
        {
            createdUser = new User
            {
                RoleId = readerRole.RoleId,
                Username = request.Username!.Trim(),
                FullName = request.FullName.Trim(),
                Email = request.Email.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            createdUser.PasswordHash = _passwordHasher.HashPassword(createdUser, request.Password!);

            _db.Users.Add(createdUser);
            await _db.SaveChangesAsync(ct);
        }

        var cardNumber = requestedCardNumber ?? await GenerateUniqueCardNumberAsync(ct);
        var startDate = request.StartDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var endDate = startDate.AddYears(1);

        var reader = new Reader
        {
            UserId = createdUser?.UserId,
            CardNumber = cardNumber,
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim(),
            Phone = request.Phone?.Trim(),
            Address = request.Address?.Trim(),
            DateOfBirth = request.DateOfBirth,
            Status = ReaderStatus.ACTIVE,
            RegisteredAt = DateTime.UtcNow,
            RegisteredBy = staffUserId
        };

        _db.Readers.Add(reader);
        await _db.SaveChangesAsync(ct);

        var membership = new Membership
        {
            ReaderId = reader.ReaderId,
            MembershipTypeId = membershipType.MembershipTypeId,
            StartDate = startDate,
            EndDate = endDate,
            Status = MembershipStatus.ACTIVE,
            FeePaid = request.FeePaid ?? membershipType.AnnualFee
        };

        _db.Memberships.Add(membership);
        await _db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        return await GetReaderResponseAsync(reader.ReaderId, ct);
    }

    public async Task<(User User, long ReaderId)> RegisterAccountAsync(
        RegisterAccountRequest request,
        CancellationToken ct = default)
    {
        var username = request.Username.Trim();
        var email = request.Email.Trim();

        if (await _db.Users.AnyAsync(u => u.Username == username, ct))
        {
            throw ApiException.Conflict("DUPLICATE_USERNAME", $"Username '{username}' is already taken.");
        }

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
        {
            throw ApiException.Conflict("DUPLICATE_EMAIL", $"A user account with email '{email}' already exists.");
        }

        var existingReader = await _db.Readers.FirstOrDefaultAsync(r => r.Email == email, ct);
        if (existingReader is not null && existingReader.UserId.HasValue)
        {
            throw ApiException.Conflict("DUPLICATE_EMAIL", $"A reader account with email '{email}' already has a login account.");
        }

        var readerRole = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == nameof(RoleName.READER), ct)
            ?? throw ApiException.Conflict("ROLE_NOT_CONFIGURED", "READER role is not seeded in the database.");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var now = DateTime.UtcNow;
        var user = new User
        {
            RoleId = readerRole.RoleId,
            Username = username,
            FullName = request.FullName.Trim(),
            Email = email,
            IsActive = true,
            CreatedAt = now,
            LastLoginAt = now
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        Reader reader;
        if (existingReader is not null)
        {
            existingReader.UserId = user.UserId;
            reader = existingReader;
        }
        else
        {
            reader = new Reader
            {
                UserId = user.UserId,
                CardNumber = await GenerateUniqueCardNumberAsync(ct),
                FullName = request.FullName.Trim(),
                Email = email,
                Phone = request.Phone?.Trim(),
                Address = request.Address?.Trim(),
                DateOfBirth = request.DateOfBirth,
                Status = ReaderStatus.ACTIVE,
                RegisteredAt = now,
                RegisteredBy = null
            };
            _db.Readers.Add(reader);
        }

        await _db.SaveChangesAsync(ct);

        var hasActiveMembership = await _db.Memberships
            .AnyAsync(m => m.ReaderId == reader.ReaderId && m.Status == MembershipStatus.ACTIVE, ct);
        if (!hasActiveMembership)
        {
            var standardType = await ResolveMembershipTypeAsync(null, "Standard", defaultToStandard: true, ct);
            var today = DateOnly.FromDateTime(now);
            _db.Memberships.Add(new Membership
            {
                ReaderId = reader.ReaderId,
                MembershipTypeId = standardType.MembershipTypeId,
                StartDate = today,
                EndDate = today.AddYears(1),
                Status = MembershipStatus.ACTIVE,
                FeePaid = 0m
            });
            await _db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);

        user.Role = readerRole;
        return (user, reader.ReaderId);
    }

    public async Task<ReaderResponse> RenewMembershipAsync(
        long readerId,
        RenewMembershipRequest request,
        CancellationToken ct = default)
    {
        var reader = await _db.Readers
            .Include(r => r.Memberships)
            .FirstOrDefaultAsync(r => r.ReaderId == readerId, ct)
            ?? throw ApiException.NotFound("READER_NOT_FOUND", $"Reader {readerId} was not found.");

        if (reader.Status == ReaderStatus.CLOSED)
        {
            throw ApiException.Conflict("READER_CLOSED", "Cannot renew membership for a closed reader account.");
        }

        var membershipType = await ResolveMembershipTypeAsync(request.MembershipTypeId, request.Tier, defaultToStandard: true, ct);

        var activeMemberships = reader.Memberships
            .Where(m => m.Status == MembershipStatus.ACTIVE)
            .ToList();

        foreach (var existing in activeMemberships)
        {
            existing.Status = MembershipStatus.EXPIRED;
        }

        var startDate = request.StartDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var durationMonths = request.DurationMonths ?? 12;
        var newMembership = new Membership
        {
            ReaderId = reader.ReaderId,
            MembershipTypeId = membershipType.MembershipTypeId,
            StartDate = startDate,
            EndDate = startDate.AddMonths(durationMonths),
            Status = MembershipStatus.ACTIVE,
            FeePaid = request.FeePaid ?? membershipType.AnnualFee
        };

        if (reader.Status == ReaderStatus.EXPIRED)
        {
            reader.Status = ReaderStatus.ACTIVE;
        }

        _db.Memberships.Add(newMembership);
        await _db.SaveChangesAsync(ct);

        return await GetReaderResponseAsync(reader.ReaderId, ct);
    }

    private async Task<MembershipType> ResolveMembershipTypeAsync(
        short? membershipTypeId,
        string? tier,
        bool defaultToStandard,
        CancellationToken ct)
    {
        if (membershipTypeId.HasValue)
        {
            return await _db.MembershipTypes
                .FirstOrDefaultAsync(mt => mt.MembershipTypeId == membershipTypeId.Value, ct)
                ?? throw ApiException.NotFound("MEMBERSHIP_TYPE_NOT_FOUND", $"Membership type {membershipTypeId.Value} was not found.");
        }

        if (!string.IsNullOrWhiteSpace(tier))
        {
            var normalizedTier = tier.Trim();
            var allTypes = await _db.MembershipTypes.ToListAsync(ct);
            var matched = allTypes.FirstOrDefault(mt => string.Equals(mt.Name, normalizedTier, StringComparison.OrdinalIgnoreCase));
            if (matched is not null)
            {
                return matched;
            }

            throw ApiException.NotFound("MEMBERSHIP_TYPE_NOT_FOUND", $"Membership tier '{normalizedTier}' was not found.");
        }

        if (defaultToStandard)
        {
            var allTypes = await _db.MembershipTypes.OrderBy(mt => mt.MembershipTypeId).ToListAsync(ct);
            var standard = allTypes.FirstOrDefault(mt => string.Equals(mt.Name, "Standard", StringComparison.OrdinalIgnoreCase))
                ?? allTypes.FirstOrDefault();
            if (standard is not null)
            {
                return standard;
            }
        }

        throw ApiException.Conflict("MEMBERSHIP_TYPE_NOT_CONFIGURED", "No membership types are configured in the database.");
    }

    private async Task<string> GenerateUniqueCardNumberAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var candidate = $"LIB-{DateTime.UtcNow:yyyy}-{Random.Shared.Next(100000, 999999)}";
            if (!await _db.Readers.AnyAsync(r => r.CardNumber == candidate, ct))
            {
                return candidate;
            }
        }

        return $"LIB-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}";
    }

    private static (bool CanBorrow, string? BlockReason) EvaluateBorrowEligibility(
        Reader reader,
        Membership? activeMembership,
        int activeLoanCount,
        decimal unpaidPenaltyTotal,
        DateOnly today)
    {
        if (reader.Status != ReaderStatus.ACTIVE)
        {
            return (false, $"Reader status is {reader.Status}.");
        }

        if (activeMembership is null || activeMembership.EndDate < today || activeMembership.StartDate > today)
        {
            return (false, "Membership expired or inactive.");
        }

        if (activeLoanCount >= activeMembership.MembershipType.MaxActiveLoans)
        {
            return (false, "Borrowing limit reached.");
        }

        var threshold = activeMembership.MembershipType.BlockThreshold;
        if (threshold.HasValue && unpaidPenaltyTotal >= threshold.Value)
        {
            return (false, "Unpaid penalties exceed limit.");
        }

        return (true, null);
    }
}

