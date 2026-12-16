using System.Collections.Concurrent;
using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services;

public interface ICirculationService
{
    Task<PagedResponse<LoanResponse>> SearchLoansAsync(LoanSearchRequest request, long? scopedReaderId, CancellationToken ct = default);
    Task<LoanResponse> GetLoanAsync(long loanId, long? scopedReaderId, CancellationToken ct = default);
    Task<IReadOnlyList<LoanStatusHistoryItem>> GetLoanStatusHistoryAsync(long loanId, long? scopedReaderId, CancellationToken ct = default);
    Task<LoanResponse> CreateLoanAsync(CreateLoanRequest request, long staffUserId, CancellationToken ct = default);
    Task<RenewalResponse> RenewLoanAsync(long loanId, long actorUserId, long? scopedReaderId, CancellationToken ct = default);
    Task<IReadOnlyList<RenewalHistoryItem>> GetRenewalHistoryAsync(long loanId, long? scopedReaderId, CancellationToken ct = default);

    Task<PagedResponse<ReturnResponse>> SearchReturnsAsync(PagedRequest request, CancellationToken ct = default);
    Task<ReturnResponse> GetReturnAsync(long returnId, CancellationToken ct = default);
    Task<ReturnResponse> ReturnLoanAsync(long? pathLoanId, ReturnLoanRequest request, long staffUserId, CancellationToken ct = default);

    Task<PagedResponse<ReservationResponse>> SearchReservationsAsync(ReservationSearchRequest request, long? scopedReaderId, CancellationToken ct = default);
    Task<ReservationResponse> GetReservationAsync(long reservationId, long? scopedReaderId, CancellationToken ct = default);
    Task<ReservationResponse> CreateReservationAsync(CreateReservationRequest request, long? jwtReaderId, bool isReaderOnly, CancellationToken ct = default);
    Task<ReservationResponse> CancelReservationAsync(long reservationId, CancelReservationRequest? request, long? scopedReaderId, CancellationToken ct = default);

    Task<PagedResponse<PenaltyResponse>> SearchPenaltiesAsync(PenaltySearchRequest request, long? scopedReaderId, CancellationToken ct = default);
    Task<PenaltyResponse> GetPenaltyAsync(long penaltyId, long? scopedReaderId, CancellationToken ct = default);
    Task<CalculatePenaltiesResponse> CalculatePenaltiesAsync(CalculatePenaltiesRequest request, CancellationToken ct = default);
    Task<PenaltyResponse> WaivePenaltyAsync(long penaltyId, WaivePenaltyRequest request, long staffUserId, CancellationToken ct = default);
    Task<CreatePaymentResponse> CreatePaymentAsync(long penaltyId, CreatePaymentRequest request, long staffUserId, CancellationToken ct = default);
    Task<IReadOnlyList<PaymentResponse>> GetPaymentsByPenaltyAsync(long penaltyId, long? scopedReaderId, CancellationToken ct = default);
}

public class CirculationService : ICirculationService
{
    private const int HoldExpirationDays = 3;
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> InMemoryLocks = new();
    private readonly LibraryDbContext _db;

    public CirculationService(LibraryDbContext db)
    {
        _db = db;
    }

    private static async Task<IDisposable> AcquireInMemoryLocksAsync(CancellationToken ct, params string[] keys)
    {
        var ordered = keys
            .Where(k => !string.IsNullOrWhiteSpace(k))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(k => k, StringComparer.Ordinal)
            .ToArray();

        var acquired = new List<SemaphoreSlim>(ordered.Length);
        try
        {
            foreach (var key in ordered)
            {
                var sem = InMemoryLocks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
                await sem.WaitAsync(ct);
                acquired.Add(sem);
            }

            return new MultiLockReleaser(acquired);
        }
        catch
        {
            for (var i = acquired.Count - 1; i >= 0; i--)
            {
                acquired[i].Release();
            }
            throw;
        }
    }

    private sealed class MultiLockReleaser(List<SemaphoreSlim> locks) : IDisposable
    {
        public void Dispose()
        {
            for (var i = locks.Count - 1; i >= 0; i--)
            {
                locks[i].Release();
            }
        }
    }

    public async Task<PagedResponse<LoanResponse>> SearchLoansAsync(
        LoanSearchRequest request,
        long? scopedReaderId,
        CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var query = BuildLoanQuery();

        if (scopedReaderId.HasValue)
        {
            query = query.Where(l => l.ReaderId == scopedReaderId.Value);
        }
        else if (request.ReaderId.HasValue)
        {
            query = query.Where(l => l.ReaderId == request.ReaderId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.CopyCode))
        {
            query = query.Where(l => l.Copy.CopyCode == request.CopyCode);
        }

        if (request.BookId.HasValue)
        {
            query = query.Where(l => l.Copy.BookId == request.BookId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            switch (request.Status.Trim().ToUpperInvariant())
            {
                case "ACTIVE":
                    query = query.Where(l => l.Status == LoanStatus.ACTIVE);
                    break;
                case "RETURNED":
                    query = query.Where(l => l.Status == LoanStatus.RETURNED);
                    break;
                case "LOST":
                    query = query.Where(l => l.Status == LoanStatus.LOST);
                    break;
                case "OVERDUE":
                    query = query.Where(l => l.Status == LoanStatus.ACTIVE && l.DueDate < today);
                    break;
                case "RENEWED":
                    query = query.Where(l => l.Status == LoanStatus.ACTIVE && l.RenewalCount > 0);
                    break;
                default:
                    throw ApiException.BadRequest(
                        "INVALID_STATUS_FILTER",
                        $"Unsupported loan status filter '{request.Status}'. Allowed values: ACTIVE, RENEWED, OVERDUE, RETURNED, LOST.");
            }
        }

        if (request.OverdueOnly == true)
        {
            query = query.Where(l => l.Status == LoanStatus.ACTIVE && l.DueDate < today);
        }

        if (request.DueFrom.HasValue)
        {
            query = query.Where(l => l.DueDate >= request.DueFrom.Value);
        }

        if (request.DueTo.HasValue)
        {
            query = query.Where(l => l.DueDate <= request.DueTo.Value);
        }

        var effectiveLoanFrom = request.LoanFrom ?? request.FromDate;
        if (effectiveLoanFrom.HasValue)
        {
            var fromDt = effectiveLoanFrom.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(l => l.LoanDate >= fromDt);
        }

        var effectiveLoanTo = request.LoanTo ?? request.ToDate;
        if (effectiveLoanTo.HasValue)
        {
            var toDt = effectiveLoanTo.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(l => l.LoanDate <= toDt);
        }

        var total = await query.LongCountAsync(ct);
        var loans = await query
            .OrderByDescending(l => l.LoanDate)
            .Skip(request.SkipCount)
            .Take(request.EffectivePageSize)
            .ToListAsync(ct);

        var items = await MapLoansAsync(loans, today, ct);
        return MappingHelpers.ToPagedResponse(items, request.EffectivePage, request.EffectivePageSize, total);
    }

    public async Task<LoanResponse> GetLoanAsync(long loanId, long? scopedReaderId, CancellationToken ct = default)
    {
        var loan = await BuildLoanQuery()
            .FirstOrDefaultAsync(l => l.LoanId == loanId, ct)
            ?? throw ApiException.NotFound("LOAN_NOT_FOUND", $"Loan {loanId} was not found.");

        EnsureOwnership(loan.ReaderId, scopedReaderId);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var mapped = await MapLoansAsync([loan], today, ct);
        return mapped[0];
    }

    public async Task<IReadOnlyList<LoanStatusHistoryItem>> GetLoanStatusHistoryAsync(
        long loanId,
        long? scopedReaderId,
        CancellationToken ct = default)
    {
        var loan = await _db.Loans
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.LoanId == loanId, ct)
            ?? throw ApiException.NotFound("LOAN_NOT_FOUND", $"Loan {loanId} was not found.");

        EnsureOwnership(loan.ReaderId, scopedReaderId);

        var history = await _db.LoanStatusHistories
            .AsNoTracking()
            .Include(h => h.ChangedByUser)
            .Where(h => h.LoanId == loanId)
            .OrderBy(h => h.ChangedAt)
            .ThenBy(h => h.HistoryId)
            .ToListAsync(ct);

        return history.Select(MapStatusHistoryItem).ToArray();
    }

    public async Task<LoanResponse> CreateLoanAsync(CreateLoanRequest request, long staffUserId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var initialReader = await ResolveReaderAsync(request.ReaderId, request.CardNumber, ct);
        var initialCopy = await ResolveCopyAsync(request.CopyId, request.CopyCode, ct);

        using var inMemoryLock = _db.Database.IsSqlServer()
            ? null
            : await AcquireInMemoryLocksAsync(ct, $"reader:{initialReader.ReaderId}", $"copy:{initialCopy.CopyId}");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        if (_db.Database.IsSqlServer())
        {
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT reader_id FROM readers WITH (UPDLOCK, HOLDLOCK) WHERE reader_id = {initialReader.ReaderId}",
                ct);
        }

        var reader = await _db.Readers.FirstOrDefaultAsync(r => r.ReaderId == initialReader.ReaderId, ct)
            ?? throw ApiException.NotFound("READER_NOT_FOUND", "Specified reader was not found.");

        if (reader.Status != ReaderStatus.ACTIVE)
        {
            throw ApiException.Conflict("READER_NOT_ACTIVE", $"Reader account is {reader.Status} and cannot borrow.");
        }

        var membership = await _db.Memberships
            .Include(m => m.MembershipType)
            .Where(m => m.ReaderId == reader.ReaderId && m.Status == MembershipStatus.ACTIVE)
            .OrderByDescending(m => m.EndDate)
            .FirstOrDefaultAsync(ct);

        if (membership is null || membership.StartDate > today || membership.EndDate < today)
        {
            if (membership is not null && membership.EndDate < today)
            {
                membership.Status = MembershipStatus.EXPIRED;
                await _db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }

            throw ApiException.Conflict("MEMBERSHIP_EXPIRED", "Reader does not have an active, valid membership.");
        }

        var activeLoansCount = await _db.Loans
            .CountAsync(l => l.ReaderId == reader.ReaderId && l.Status == LoanStatus.ACTIVE, ct);

        if (activeLoansCount >= membership.MembershipType.MaxActiveLoans)
        {
            throw ApiException.Conflict(
                "BORROW_LIMIT_EXCEEDED",
                $"Reader has reached the maximum of {membership.MembershipType.MaxActiveLoans} active loans.");
        }

        var unpaidPenalties = await _db.Penalties
            .Where(p => p.ReaderId == reader.ReaderId && (p.Status == PenaltyStatus.UNPAID || p.Status == PenaltyStatus.PARTIALLY_PAID))
            .Select(p => p.Amount - p.AmountPaid)
            .SumAsync(ct);

        if (membership.MembershipType.BlockThreshold.HasValue &&
            unpaidPenalties >= membership.MembershipType.BlockThreshold.Value)
        {
            throw ApiException.Conflict(
                "UNPAID_PENALTIES_BLOCKED",
                $"Unpaid penalties ({unpaidPenalties:F2}) meet or exceed the block threshold ({membership.MembershipType.BlockThreshold.Value:F2}).");
        }

        var copy = await _db.Copies
            .Include(c => c.Book)
            .FirstOrDefaultAsync(c => c.CopyId == initialCopy.CopyId, ct)
            ?? throw ApiException.NotFound("COPY_NOT_FOUND", "Specified copy was not found.");

        Reservation? fulfilledReservation = null;
        if (request.ReservationId.HasValue)
        {
            fulfilledReservation = await _db.Reservations
                .FirstOrDefaultAsync(r => r.ReservationId == request.ReservationId.Value, ct)
                ?? throw ApiException.NotFound("RESERVATION_NOT_FOUND", $"Reservation {request.ReservationId.Value} was not found.");

            if (fulfilledReservation.ReaderId != reader.ReaderId ||
                fulfilledReservation.BookId != copy.BookId ||
                fulfilledReservation.Status != ReservationStatus.READY)
            {
                throw ApiException.Conflict(
                    "RESERVATION_INVALID",
                    "The specified reservation is not READY for this reader and title.");
            }
        }

        CopyStatus expectedCopyStatus;
        if (copy.Status == CopyStatus.ON_HOLD)
        {
            fulfilledReservation ??= await _db.Reservations
                .FirstOrDefaultAsync(
                    r => r.AssignedCopyId == copy.CopyId &&
                         r.ReaderId == reader.ReaderId &&
                         r.Status == ReservationStatus.READY,
                    ct);

            if (fulfilledReservation is null)
            {
                throw ApiException.Conflict("COPY_NOT_AVAILABLE", $"Copy '{copy.CopyCode}' is currently on hold for another reader.");
            }

            expectedCopyStatus = CopyStatus.ON_HOLD;
        }
        else if (copy.Status == CopyStatus.AVAILABLE)
        {
            expectedCopyStatus = CopyStatus.AVAILABLE;
        }
        else
        {
            throw ApiException.Conflict("COPY_NOT_AVAILABLE", $"Copy '{copy.CopyCode}' is currently {copy.Status} and cannot be borrowed.");
        }

        var now = DateTime.UtcNow;
        if (_db.Database.IsSqlServer())
        {
            var affected = await _db.Copies
                .Where(c => c.CopyId == copy.CopyId && c.Status == expectedCopyStatus)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(c => c.Status, CopyStatus.ON_LOAN)
                    .SetProperty(c => c.UpdatedAt, now), ct);

            if (affected != 1)
            {
                throw ApiException.Conflict("COPY_NOT_AVAILABLE", $"Copy '{copy.CopyCode}' is no longer available.");
            }

            _db.Entry(copy).State = EntityState.Detached;
        }
        else
        {
            var alreadyOpenLoan = await _db.Loans.AnyAsync(l => l.CopyId == copy.CopyId && l.Status == LoanStatus.ACTIVE, ct);
            if (alreadyOpenLoan)
            {
                throw ApiException.Conflict("COPY_NOT_AVAILABLE", $"Copy '{copy.CopyCode}' already has an active loan.");
            }

            copy.Status = CopyStatus.ON_LOAN;
            copy.UpdatedAt = now;
        }

        var loan = new Loan
        {
            ReaderId = reader.ReaderId,
            CopyId = copy.CopyId,
            MembershipId = membership.MembershipId,
            ReservationId = fulfilledReservation?.ReservationId,
            LoanDate = now,
            DueDate = today.AddDays(membership.MembershipType.LoanDays),
            RenewalCount = 0,
            Status = LoanStatus.ACTIVE,
            IssuedBy = staffUserId
        };

        var creationNote = !string.IsNullOrWhiteSpace(request.Note)
            ? request.Note.Trim()
            : fulfilledReservation is not null
                ? $"Loan created from reservation #{fulfilledReservation.ReservationId}"
                : "Loan created";

        loan.StatusHistory.Add(new LoanStatusHistory
        {
            FromStatus = null,
            ToStatus = nameof(LoanStatus.ACTIVE),
            ChangedAt = now,
            ChangedBy = staffUserId,
            Note = creationNote
        });

        if (fulfilledReservation is not null)
        {
            fulfilledReservation.Status = ReservationStatus.FULFILLED;
            fulfilledReservation.QueuePosition = null;
        }

        _db.Loans.Add(loan);
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return await GetLoanAsync(loan.LoanId, null, ct);
    }

    public async Task<RenewalResponse> RenewLoanAsync(
        long loanId,
        long actorUserId,
        long? scopedReaderId,
        CancellationToken ct = default)
    {
        using var inMemoryLock = _db.Database.IsSqlServer()
            ? null
            : await AcquireInMemoryLocksAsync(ct, $"loan:{loanId}");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var loan = await _db.Loans
            .Include(l => l.Reader)
            .Include(l => l.Copy)
            .Include(l => l.Membership)
                .ThenInclude(m => m.MembershipType)
            .FirstOrDefaultAsync(l => l.LoanId == loanId, ct)
            ?? throw ApiException.NotFound("LOAN_NOT_FOUND", $"Loan {loanId} was not found.");

        EnsureOwnership(loan.ReaderId, scopedReaderId);

        if (loan.Status != LoanStatus.ACTIVE)
        {
            throw ApiException.Conflict("LOAN_NOT_ACTIVE", "Only active loans can be renewed.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (today > loan.DueDate)
        {
            throw ApiException.Conflict("RENEWAL_BLOCKED_OVERDUE", "Overdue loans cannot be renewed.");
        }

        var membershipType = loan.Membership.MembershipType;
        if (loan.RenewalCount >= membershipType.MaxRenewals)
        {
            throw ApiException.Conflict(
                "MAX_RENEWALS_REACHED",
                $"Maximum renewals ({membershipType.MaxRenewals}) reached for this loan.");
        }

        var anotherReaderWaiting = await _db.Reservations
            .AnyAsync(
                r => r.BookId == loan.Copy.BookId &&
                     r.Status == ReservationStatus.PENDING &&
                     r.ReaderId != loan.ReaderId,
                ct);

        if (anotherReaderWaiting)
        {
            throw ApiException.Conflict(
                "RENEWAL_BLOCKED_RESERVED",
                "This title has a pending reservation from another reader.");
        }

        if (loan.Reader.Status != ReaderStatus.ACTIVE)
        {
            throw ApiException.Conflict("READER_NOT_ACTIVE", "Reader account is not active.");
        }

        if (loan.Membership.Status != MembershipStatus.ACTIVE || loan.Membership.EndDate < today)
        {
            throw ApiException.Conflict("MEMBERSHIP_EXPIRED", "Reader membership is expired or inactive.");
        }

        var now = DateTime.UtcNow;
        var previousStatus = loan.RenewalCount > 0 ? "RENEWED" : nameof(LoanStatus.ACTIVE);
        var previousDueDate = loan.DueDate;
        var newDueDate = previousDueDate.AddDays(membershipType.RenewalDays);
        loan.RenewalCount++;
        loan.DueDate = newDueDate;

        var renewal = new Renewal
        {
            LoanId = loan.LoanId,
            RenewedAt = now,
            PreviousDueDate = previousDueDate,
            NewDueDate = newDueDate,
            RenewalNumber = loan.RenewalCount,
            ProcessedBy = actorUserId
        };

        _db.Renewals.Add(renewal);
        _db.LoanStatusHistories.Add(new LoanStatusHistory
        {
            LoanId = loan.LoanId,
            FromStatus = previousStatus,
            ToStatus = "RENEWED",
            ChangedAt = now,
            ChangedBy = actorUserId,
            Note = $"Renewal #{loan.RenewalCount}: due date extended from {previousDueDate:yyyy-MM-dd} to {newDueDate:yyyy-MM-dd}"
        });

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var actor = await _db.Users.AsNoTracking().FirstAsync(u => u.UserId == actorUserId, ct);

        return new RenewalResponse
        {
            RenewalId = renewal.RenewalId,
            LoanId = renewal.LoanId,
            RenewalNumber = renewal.RenewalNumber,
            PreviousDueDate = renewal.PreviousDueDate,
            NewDueDate = renewal.NewDueDate,
            RenewedAt = renewal.RenewedAt,
            ProcessedBy = MappingHelpers.ToUserSummary(actor),
            RenewalsRemaining = Math.Max(0, membershipType.MaxRenewals - loan.RenewalCount)
        };
    }

    public async Task<IReadOnlyList<RenewalHistoryItem>> GetRenewalHistoryAsync(
        long loanId,
        long? scopedReaderId,
        CancellationToken ct = default)
    {
        var loan = await _db.Loans
            .AsNoTracking()
            .Include(l => l.Membership)
                .ThenInclude(m => m.MembershipType)
            .FirstOrDefaultAsync(l => l.LoanId == loanId, ct)
            ?? throw ApiException.NotFound("LOAN_NOT_FOUND", $"Loan {loanId} was not found.");

        EnsureOwnership(loan.ReaderId, scopedReaderId);

        var maxRenewals = loan.Membership.MembershipType.MaxRenewals;
        var renewals = await _db.Renewals
            .AsNoTracking()
            .Include(r => r.ProcessedByUser)
            .Where(r => r.LoanId == loanId)
            .OrderBy(r => r.RenewalNumber)
            .ToListAsync(ct);

        return renewals.Select(r => new RenewalHistoryItem
        {
            RenewalId = r.RenewalId,
            LoanId = r.LoanId,
            RenewalNumber = r.RenewalNumber,
            PreviousDueDate = r.PreviousDueDate,
            NewDueDate = r.NewDueDate,
            RenewedAt = r.RenewedAt,
            ProcessedBy = MappingHelpers.ToUserSummary(r.ProcessedByUser),
            RenewalsRemaining = Math.Max(0, maxRenewals - r.RenewalNumber)
        }).ToArray();
    }

    public async Task<PagedResponse<ReturnResponse>> SearchReturnsAsync(PagedRequest request, CancellationToken ct = default)
    {
        var query = BuildReturnQuery();
        var total = await query.LongCountAsync(ct);
        var returns = await query
            .OrderByDescending(r => r.ReturnDate)
            .Skip(request.SkipCount)
            .Take(request.EffectivePageSize)
            .ToListAsync(ct);

        var loanIds = returns.Select(r => r.LoanId).ToList();
        var penaltiesByLoan = await _db.Penalties
            .AsNoTracking()
            .Include(p => p.Reader)
            .Include(p => p.Loan)
                .ThenInclude(l => l.Copy)
                    .ThenInclude(c => c.Book)
                        .ThenInclude(b => b.BookAuthors)
                            .ThenInclude(ba => ba.Author)
            .Include(p => p.WaivedByUser)
            .Where(p => loanIds.Contains(p.LoanId))
            .OrderByDescending(p => p.CalculatedAt)
            .ToListAsync(ct);

        var items = returns.Select(ret =>
        {
            var penalty = penaltiesByLoan.FirstOrDefault(p => p.LoanId == ret.LoanId);
            return MapReturnResponse(ret, penalty, null);
        }).ToArray();

        return MappingHelpers.ToPagedResponse(items, request.EffectivePage, request.EffectivePageSize, total);
    }

    public async Task<ReturnResponse> GetReturnAsync(long returnId, CancellationToken ct = default)
    {
        var ret = await BuildReturnQuery()
            .FirstOrDefaultAsync(r => r.ReturnId == returnId, ct)
            ?? throw ApiException.NotFound("RETURN_NOT_FOUND", $"Return {returnId} was not found.");

        var penalty = await _db.Penalties
            .AsNoTracking()
            .Include(p => p.Reader)
            .Include(p => p.Loan)
                .ThenInclude(l => l.Copy)
                    .ThenInclude(c => c.Book)
                        .ThenInclude(b => b.BookAuthors)
                            .ThenInclude(ba => ba.Author)
            .Include(p => p.WaivedByUser)
            .Where(p => p.LoanId == ret.LoanId)
            .OrderByDescending(p => p.CalculatedAt)
            .FirstOrDefaultAsync(ct);

        return MapReturnResponse(ret, penalty, null);
    }

    public async Task<ReturnResponse> ReturnLoanAsync(
        long? pathLoanId,
        ReturnLoanRequest request,
        long staffUserId,
        CancellationToken ct = default)
    {
        var effectiveLoanId = pathLoanId ?? request.LoanId;
        if (!effectiveLoanId.HasValue && string.IsNullOrWhiteSpace(request.CopyCode))
        {
            throw ApiException.BadRequest("INVALID_RETURN_TARGET", "Either loanId or copyCode must be provided.");
        }

        var condition = request.ResolveCondition();
        var notes = request.ResolveNotes();

        var lockKey = effectiveLoanId.HasValue
            ? $"loan:{effectiveLoanId.Value}"
            : $"copycode:{request.CopyCode!.Trim().ToUpperInvariant()}";

        using var inMemoryLock = _db.Database.IsSqlServer()
            ? null
            : await AcquireInMemoryLocksAsync(ct, lockKey);

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var loanQuery = _db.Loans
            .Include(l => l.Reader)
            .Include(l => l.Copy)
                .ThenInclude(c => c.Book)
                    .ThenInclude(b => b.BookAuthors)
                        .ThenInclude(ba => ba.Author)
            .Include(l => l.Membership)
                .ThenInclude(m => m.MembershipType);

        Loan? loan;
        if (effectiveLoanId.HasValue)
        {
            loan = await loanQuery.FirstOrDefaultAsync(l => l.LoanId == effectiveLoanId.Value, ct);
        }
        else
        {
            loan = await loanQuery.FirstOrDefaultAsync(
                l => l.Copy.CopyCode == request.CopyCode && l.Status == LoanStatus.ACTIVE,
                ct);
        }

        if (loan is null)
        {
            throw ApiException.NotFound("LOAN_NOT_FOUND", "Matching loan was not found.");
        }

        if (loan.Status != LoanStatus.ACTIVE)
        {
            throw ApiException.Conflict("LOAN_ALREADY_CLOSED", $"Loan {loan.LoanId} is already {loan.Status}.");
        }

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var daysOverdue = Math.Max(0, today.DayNumber - loan.DueDate.DayNumber);
        var previousStatus = loan.RenewalCount > 0 ? "RENEWED" : nameof(LoanStatus.ACTIVE);
        var targetLoanStatus = condition == ReturnCondition.LOST
            ? LoanStatus.LOST
            : LoanStatus.RETURNED;

        if (_db.Database.IsSqlServer())
        {
            var affected = await _db.Loans
                .Where(l => l.LoanId == loan.LoanId && l.Status == LoanStatus.ACTIVE)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.Status, targetLoanStatus), ct);

            if (affected != 1)
            {
                throw ApiException.Conflict("LOAN_ALREADY_CLOSED", $"Loan {loan.LoanId} is already closed.");
            }

            loan.Status = targetLoanStatus;
            _db.Entry(loan).Property(l => l.Status).IsModified = false;
        }
        else
        {
            loan.Status = targetLoanStatus;
        }

        var returnRecord = new Return
        {
            LoanId = loan.LoanId,
            ReturnDate = now,
            ConditionOnReturn = condition,
            DaysOverdue = daysOverdue,
            ReceivedBy = staffUserId,
            Notes = notes
        };

        loan.Copy.Status = condition switch
        {
            ReturnCondition.GOOD => CopyStatus.AVAILABLE,
            ReturnCondition.DAMAGED => CopyStatus.DAMAGED,
            ReturnCondition.LOST => CopyStatus.LOST,
            _ => CopyStatus.AVAILABLE
        };
        loan.Copy.UpdatedAt = now;

        _db.Returns.Add(returnRecord);

        if (daysOverdue > 0)
        {
            _db.LoanStatusHistories.Add(new LoanStatusHistory
            {
                LoanId = loan.LoanId,
                FromStatus = previousStatus,
                ToStatus = "OVERDUE",
                ChangedAt = now.AddMilliseconds(-1),
                ChangedBy = staffUserId,
                Note = $"Loan was {daysOverdue} day(s) overdue at return"
            });
        }

        _db.LoanStatusHistories.Add(new LoanStatusHistory
        {
            LoanId = loan.LoanId,
            FromStatus = daysOverdue > 0 ? "OVERDUE" : previousStatus,
            ToStatus = targetLoanStatus.ToString(),
            ChangedAt = now,
            ChangedBy = staffUserId,
            Note = notes ?? $"Returned in {condition} condition"
        });

        Penalty? primaryPenalty = null;
        if (daysOverdue > 0)
        {
            primaryPenalty = await CreateOrUpdateOverduePenaltyAsync(loan, daysOverdue, now, ct);
        }

        if (condition is ReturnCondition.DAMAGED or ReturnCondition.LOST)
        {
            var conditionPenalty = new Penalty
            {
                LoanId = loan.LoanId,
                ReaderId = loan.ReaderId,
                PenaltyType = condition == ReturnCondition.LOST
                    ? PenaltyType.LOST
                    : PenaltyType.DAMAGED,
                Amount = loan.Copy.Price ?? 0m,
                AmountPaid = 0m,
                Status = PenaltyStatus.UNPAID,
                CalculatedAt = now
            };
            _db.Penalties.Add(conditionPenalty);
            primaryPenalty = conditionPenalty;
        }

        TriggeredReservationSummary? triggeredReservation = null;
        if (condition == ReturnCondition.GOOD)
        {
            triggeredReservation = await AssignCopyToNextPendingReservationAsync(loan.Copy, now, ct);
        }

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var staff = await _db.Users.AsNoTracking().FirstAsync(u => u.UserId == staffUserId, ct);
        returnRecord.ReceivedByUser = staff;
        returnRecord.Loan = loan;

        PenaltyResponse? penaltyResponse = null;
        if (primaryPenalty is not null)
        {
            primaryPenalty.Reader = loan.Reader;
            primaryPenalty.Loan = loan;
            penaltyResponse = MappingHelpers.ToPenaltyResponse(primaryPenalty, false);
        }

        return MapReturnResponse(returnRecord, null, triggeredReservation, penaltyResponse);
    }

    public async Task<PagedResponse<ReservationResponse>> SearchReservationsAsync(
        ReservationSearchRequest request,
        long? scopedReaderId,
        CancellationToken ct = default)
    {
        var query = BuildReservationQuery();

        if (scopedReaderId.HasValue)
        {
            query = query.Where(r => r.ReaderId == scopedReaderId.Value);
        }
        else if (request.ReaderId.HasValue)
        {
            query = query.Where(r => r.ReaderId == request.ReaderId.Value);
        }

        if (request.BookId.HasValue)
        {
            query = query.Where(r => r.BookId == request.BookId.Value);
        }

        if (request.Status.HasValue)
        {
            query = query.Where(r => r.Status == request.Status.Value);
        }

        var total = await query.LongCountAsync(ct);
        var reservations = await query
            .OrderByDescending(r => r.ReservedAt)
            .Skip(request.SkipCount)
            .Take(request.EffectivePageSize)
            .ToListAsync(ct);

        var items = await MapReservationsAsync(reservations, ct);
        return MappingHelpers.ToPagedResponse(items, request.EffectivePage, request.EffectivePageSize, total);
    }

    public async Task<ReservationResponse> GetReservationAsync(
        long reservationId,
        long? scopedReaderId,
        CancellationToken ct = default)
    {
        var reservation = await BuildReservationQuery()
            .FirstOrDefaultAsync(r => r.ReservationId == reservationId, ct)
            ?? throw ApiException.NotFound("RESERVATION_NOT_FOUND", $"Reservation {reservationId} was not found.");

        EnsureOwnership(reservation.ReaderId, scopedReaderId);

        var items = await MapReservationsAsync([reservation], ct);
        return items[0];
    }

    public async Task<ReservationResponse> CreateReservationAsync(
        CreateReservationRequest request,
        long? jwtReaderId,
        bool isReaderOnly,
        CancellationToken ct = default)
    {
        long targetReaderId;
        if (isReaderOnly)
        {
            if (!jwtReaderId.HasValue)
            {
                throw ApiException.Forbidden("READER_PROFILE_MISSING", "Authenticated user has no linked reader profile.");
            }
            targetReaderId = jwtReaderId.Value;
        }
        else
        {
            if (!request.ReaderId.HasValue)
            {
                throw ApiException.BadRequest("READER_ID_REQUIRED", "readerId is required for staff reservation requests.");
            }
            targetReaderId = request.ReaderId.Value;
        }

        var reader = await _db.Readers.FirstOrDefaultAsync(r => r.ReaderId == targetReaderId, ct)
            ?? throw ApiException.NotFound("READER_NOT_FOUND", $"Reader {targetReaderId} was not found.");

        if (reader.Status != ReaderStatus.ACTIVE)
        {
            throw ApiException.Conflict("READER_NOT_ACTIVE", $"Reader account is {reader.Status}.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var membership = await _db.Memberships
            .Include(m => m.MembershipType)
            .Where(m => m.ReaderId == targetReaderId && m.Status == MembershipStatus.ACTIVE)
            .OrderByDescending(m => m.EndDate)
            .FirstOrDefaultAsync(ct);

        if (membership is null || membership.EndDate < today || membership.StartDate > today)
        {
            throw ApiException.Conflict("MEMBERSHIP_EXPIRED", "Reader does not have an active membership.");
        }

        var bookExists = await _db.Books.AnyAsync(b => b.BookId == request.BookId, ct);
        if (!bookExists)
        {
            throw ApiException.NotFound("BOOK_NOT_FOUND", $"Book {request.BookId} was not found.");
        }

        var activeReservationsCount = await _db.Reservations
            .CountAsync(
                r => r.ReaderId == targetReaderId &&
                     (r.Status == ReservationStatus.PENDING || r.Status == ReservationStatus.READY),
                ct);

        if (activeReservationsCount >= membership.MembershipType.MaxReservations)
        {
            throw ApiException.Conflict(
                "RESERVATION_LIMIT_EXCEEDED",
                $"Reader has reached the maximum of {membership.MembershipType.MaxReservations} active reservations.");
        }

        var duplicateExists = await _db.Reservations
            .AnyAsync(
                r => r.ReaderId == targetReaderId &&
                     r.BookId == request.BookId &&
                     (r.Status == ReservationStatus.PENDING || r.Status == ReservationStatus.READY),
                ct);

        if (duplicateExists)
        {
            throw ApiException.Conflict("DUPLICATE_RESERVATION", "Reader already has an active reservation for this title.");
        }

        var availableCopyExists = await _db.Copies
            .AnyAsync(c => c.BookId == request.BookId && c.Status == CopyStatus.AVAILABLE, ct);

        if (availableCopyExists)
        {
            throw ApiException.Conflict(
                "COPY_AVAILABLE_NO_RESERVATION",
                "An available copy already exists for this title; please borrow it directly.");
        }

        var maxQueuePosition = await _db.Reservations
            .Where(r => r.BookId == request.BookId && r.Status == ReservationStatus.PENDING && r.QueuePosition != null)
            .MaxAsync(r => (int?)r.QueuePosition, ct) ?? 0;

        var reservation = new Reservation
        {
            ReaderId = targetReaderId,
            BookId = request.BookId,
            ReservedAt = DateTime.UtcNow,
            QueuePosition = maxQueuePosition + 1,
            Status = ReservationStatus.PENDING
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync(ct);

        return await GetReservationAsync(reservation.ReservationId, null, ct);
    }

    public async Task<ReservationResponse> CancelReservationAsync(
        long reservationId,
        CancelReservationRequest? request,
        long? scopedReaderId,
        CancellationToken ct = default)
    {
        var reservation = await _db.Reservations
            .Include(r => r.AssignedCopy)
            .FirstOrDefaultAsync(r => r.ReservationId == reservationId, ct)
            ?? throw ApiException.NotFound("RESERVATION_NOT_FOUND", $"Reservation {reservationId} was not found.");

        EnsureOwnership(reservation.ReaderId, scopedReaderId);

        if (reservation.Status != ReservationStatus.PENDING && reservation.Status != ReservationStatus.READY)
        {
            throw ApiException.Conflict(
                "RESERVATION_CANNOT_BE_CANCELLED",
                $"Reservation in status {reservation.Status} cannot be cancelled.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var wasReady = reservation.Status == ReservationStatus.READY;
        var heldCopy = reservation.AssignedCopy;

        reservation.Status = ReservationStatus.CANCELLED;
        reservation.QueuePosition = null;
        reservation.CancelledReason = request?.Reason?.Trim();
        reservation.AssignedCopyId = null;

        await _db.SaveChangesAsync(ct);

        if (wasReady && heldCopy is not null && heldCopy.Status == CopyStatus.ON_HOLD)
        {
            heldCopy.Status = CopyStatus.AVAILABLE;
            heldCopy.UpdatedAt = DateTime.UtcNow;
            await AssignCopyToNextPendingReservationAsync(heldCopy, DateTime.UtcNow, ct);
        }

        await ReindexPendingQueueAsync(reservation.BookId, ct);
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return await GetReservationAsync(reservation.ReservationId, null, ct);
    }

    public async Task<PagedResponse<PenaltyResponse>> SearchPenaltiesAsync(
        PenaltySearchRequest request,
        long? scopedReaderId,
        CancellationToken ct = default)
    {
        var query = BuildPenaltyQuery(includePayments: false);

        if (scopedReaderId.HasValue)
        {
            query = query.Where(p => p.ReaderId == scopedReaderId.Value);
        }
        else if (request.ReaderId.HasValue)
        {
            query = query.Where(p => p.ReaderId == request.ReaderId.Value);
        }

        if (request.LoanId.HasValue)
        {
            query = query.Where(p => p.LoanId == request.LoanId.Value);
        }

        if (request.Status.HasValue)
        {
            query = query.Where(p => p.Status == request.Status.Value);
        }

        if (request.Type.HasValue)
        {
            query = query.Where(p => p.PenaltyType == request.Type.Value);
        }

        if (request.DateFrom.HasValue)
        {
            var fromDt = request.DateFrom.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(p => p.CalculatedAt >= fromDt);
        }

        if (request.DateTo.HasValue)
        {
            var toDt = request.DateTo.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(p => p.CalculatedAt <= toDt);
        }

        var total = await query.LongCountAsync(ct);
        var penalties = await query
            .OrderByDescending(p => p.CalculatedAt)
            .Skip(request.SkipCount)
            .Take(request.EffectivePageSize)
            .ToListAsync(ct);

        var items = penalties.Select(p => MappingHelpers.ToPenaltyResponse(p, false)).ToArray();
        return MappingHelpers.ToPagedResponse(items, request.EffectivePage, request.EffectivePageSize, total);
    }

    public async Task<PenaltyResponse> GetPenaltyAsync(
        long penaltyId,
        long? scopedReaderId,
        CancellationToken ct = default)
    {
        var penalty = await BuildPenaltyQuery(includePayments: true)
            .FirstOrDefaultAsync(p => p.PenaltyId == penaltyId, ct)
            ?? throw ApiException.NotFound("PENALTY_NOT_FOUND", $"Penalty {penaltyId} was not found.");

        EnsureOwnership(penalty.ReaderId, scopedReaderId);

        return MappingHelpers.ToPenaltyResponse(penalty, true);
    }

    public async Task<CalculatePenaltiesResponse> CalculatePenaltiesAsync(
        CalculatePenaltiesRequest request,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var asOfDate = request.AsOfDate ?? DateOnly.FromDateTime(now);

        var overdueLoans = await _db.Loans
            .Include(l => l.Membership)
                .ThenInclude(m => m.MembershipType)
            .Where(l => l.Status == LoanStatus.ACTIVE && l.DueDate < asOfDate)
            .ToListAsync(ct);

        var loanIds = overdueLoans.Select(l => l.LoanId).ToList();
        var existingOverduePenalties = await _db.Penalties
            .Where(p => loanIds.Contains(p.LoanId) && p.PenaltyType == PenaltyType.OVERDUE)
            .ToDictionaryAsync(p => p.LoanId, ct);

        var created = 0;
        var updated = 0;
        var totalAmount = 0m;

        foreach (var loan in overdueLoans)
        {
            var daysOverdue = asOfDate.DayNumber - loan.DueDate.DayNumber;
            var rate = loan.Membership.MembershipType.FinePerDay;
            var maxFine = loan.Membership.MembershipType.MaxFinePerLoan;

            var amount = Math.Round(daysOverdue * rate, 2);
            if (maxFine.HasValue && amount > maxFine.Value)
            {
                amount = maxFine.Value;
            }

            if (amount <= 0)
            {
                continue;
            }

            if (existingOverduePenalties.TryGetValue(loan.LoanId, out var existing))
            {
                if (existing.Status is PenaltyStatus.PAID or PenaltyStatus.WAIVED)
                {
                    continue;
                }

                existing.DaysOverdue = daysOverdue;
                existing.RateApplied = rate;
                existing.Amount = Math.Max(existing.AmountPaid, amount);
                existing.CalculatedAt = now;
                updated++;
                totalAmount += existing.Amount;
            }
            else
            {
                var penalty = new Penalty
                {
                    LoanId = loan.LoanId,
                    ReaderId = loan.ReaderId,
                    PenaltyType = PenaltyType.OVERDUE,
                    DaysOverdue = daysOverdue,
                    RateApplied = rate,
                    Amount = amount,
                    AmountPaid = 0m,
                    Status = PenaltyStatus.UNPAID,
                    CalculatedAt = now
                };
                _db.Penalties.Add(penalty);
                created++;
                totalAmount += amount;
            }
        }

        await _db.SaveChangesAsync(ct);

        return new CalculatePenaltiesResponse
        {
            Processed = overdueLoans.Count,
            Created = created,
            Updated = updated,
            TotalAmount = totalAmount
        };
    }

    public async Task<PenaltyResponse> WaivePenaltyAsync(
        long penaltyId,
        WaivePenaltyRequest request,
        long staffUserId,
        CancellationToken ct = default)
    {
        using var inMemoryLock = _db.Database.IsSqlServer()
            ? null
            : await AcquireInMemoryLocksAsync(ct, $"penalty:{penaltyId}");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var penalty = await _db.Penalties
            .FirstOrDefaultAsync(p => p.PenaltyId == penaltyId, ct)
            ?? throw ApiException.NotFound("PENALTY_NOT_FOUND", $"Penalty {penaltyId} was not found.");

        if (penalty.Status is PenaltyStatus.PAID or PenaltyStatus.WAIVED)
        {
            throw ApiException.Conflict("PENALTY_ALREADY_SETTLED", $"Penalty {penaltyId} is already {penalty.Status}.");
        }

        var now = DateTime.UtcNow;
        var reason = request.Reason.Trim();

        if (_db.Database.IsSqlServer())
        {
            var affected = await _db.Penalties
                .Where(p => p.PenaltyId == penaltyId && p.Status != PenaltyStatus.PAID && p.Status != PenaltyStatus.WAIVED)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Status, PenaltyStatus.WAIVED)
                    .SetProperty(p => p.WaivedBy, staffUserId)
                    .SetProperty(p => p.WaivedAt, now)
                    .SetProperty(p => p.WaiveReason, reason), ct);

            if (affected != 1)
            {
                throw ApiException.Conflict("PENALTY_ALREADY_SETTLED", $"Penalty {penaltyId} is already settled.");
            }
        }
        else
        {
            penalty.Status = PenaltyStatus.WAIVED;
            penalty.WaivedBy = staffUserId;
            penalty.WaivedAt = now;
            penalty.WaiveReason = reason;
            await _db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);

        return await GetPenaltyAsync(penaltyId, null, ct);
    }

    public async Task<CreatePaymentResponse> CreatePaymentAsync(
        long penaltyId,
        CreatePaymentRequest request,
        long staffUserId,
        CancellationToken ct = default)
    {
        var amount = request.ResolveAmount();
        var paymentMethod = request.ResolvePaymentMethod()
            ?? throw ApiException.BadRequest("INVALID_PAYMENT_METHOD", "A valid payment method is required.");

        using var inMemoryLock = _db.Database.IsSqlServer()
            ? null
            : await AcquireInMemoryLocksAsync(ct, $"penalty:{penaltyId}");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        if (_db.Database.IsSqlServer())
        {
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT penalty_id FROM penalties WITH (UPDLOCK, HOLDLOCK) WHERE penalty_id = {penaltyId}",
                ct);
        }

        var penalty = await _db.Penalties
            .FirstOrDefaultAsync(p => p.PenaltyId == penaltyId, ct)
            ?? throw ApiException.NotFound("PENALTY_NOT_FOUND", $"Penalty {penaltyId} was not found.");

        if (penalty.Status is PenaltyStatus.PAID or PenaltyStatus.WAIVED)
        {
            throw ApiException.Conflict("PENALTY_ALREADY_SETTLED", $"Penalty {penaltyId} is already {penalty.Status}.");
        }

        var outstanding = penalty.Amount - penalty.AmountPaid;
        if (amount > outstanding)
        {
            throw ApiException.BadRequest(
                "PAYMENT_EXCEEDS_BALANCE",
                $"Payment amount ({amount:F2}) exceeds remaining balance ({outstanding:F2}).");
        }

        if (!string.IsNullOrWhiteSpace(request.ReferenceNo))
        {
            var refExists = await _db.Payments.AnyAsync(p => p.ReferenceNo == request.ReferenceNo, ct);
            if (refExists)
            {
                throw ApiException.Conflict("DUPLICATE_REFERENCE_NO", $"Reference number '{request.ReferenceNo}' already exists.");
            }
        }

        var now = DateTime.UtcNow;
        var payment = new Payment
        {
            PenaltyId = penalty.PenaltyId,
            Amount = amount,
            PaymentMethod = paymentMethod,
            PaymentDate = now,
            ReferenceNo = request.ReferenceNo?.Trim(),
            ReceivedBy = staffUserId
        };

        penalty.AmountPaid += amount;
        penalty.Status = penalty.AmountPaid >= penalty.Amount
            ? PenaltyStatus.PAID
            : PenaltyStatus.PARTIALLY_PAID;

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var staff = await _db.Users.AsNoTracking().FirstAsync(u => u.UserId == staffUserId, ct);

        return new CreatePaymentResponse
        {
            PaymentId = payment.PaymentId,
            PenaltyId = payment.PenaltyId,
            Amount = payment.Amount,
            PaymentMethod = payment.PaymentMethod,
            PaymentDate = payment.PaymentDate,
            ReferenceNo = payment.ReferenceNo,
            ReceivedBy = MappingHelpers.ToUserSummary(staff),
            PenaltyStatus = penalty.Status,
            RemainingBalance = Math.Max(0m, penalty.Amount - penalty.AmountPaid)
        };
    }

    public async Task<IReadOnlyList<PaymentResponse>> GetPaymentsByPenaltyAsync(
        long penaltyId,
        long? scopedReaderId,
        CancellationToken ct = default)
    {
        var penalty = await _db.Penalties
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PenaltyId == penaltyId, ct)
            ?? throw ApiException.NotFound("PENALTY_NOT_FOUND", $"Penalty {penaltyId} was not found.");

        EnsureOwnership(penalty.ReaderId, scopedReaderId);

        var payments = await _db.Payments
            .AsNoTracking()
            .Include(p => p.ReceivedByUser)
            .Where(p => p.PenaltyId == penaltyId)
            .OrderBy(p => p.PaymentDate)
            .ToListAsync(ct);

        return payments.Select(MappingHelpers.ToPaymentResponse).ToArray();
    }

    private IQueryable<Loan> BuildLoanQuery() =>
        _db.Loans
            .AsNoTracking()
            .Include(l => l.Reader)
            .Include(l => l.Copy)
                .ThenInclude(c => c.Book)
                    .ThenInclude(b => b.BookAuthors)
                        .ThenInclude(ba => ba.Author)
            .Include(l => l.Membership)
                .ThenInclude(m => m.MembershipType)
            .Include(l => l.IssuedByUser)
            .Include(l => l.Return)
            .Include(l => l.StatusHistory)
                .ThenInclude(h => h.ChangedByUser);

    private IQueryable<Return> BuildReturnQuery() =>
        _db.Returns
            .AsNoTracking()
            .Include(r => r.Loan)
                .ThenInclude(l => l.Copy)
            .Include(r => r.ReceivedByUser);

    private IQueryable<Reservation> BuildReservationQuery() =>
        _db.Reservations
            .AsNoTracking()
            .Include(r => r.Reader)
            .Include(r => r.Book)
                .ThenInclude(b => b.BookAuthors)
                    .ThenInclude(ba => ba.Author)
            .Include(r => r.AssignedCopy);

    private IQueryable<Penalty> BuildPenaltyQuery(bool includePayments)
    {
        IQueryable<Penalty> query = _db.Penalties
            .AsNoTracking()
            .Include(p => p.Reader)
            .Include(p => p.Loan)
                .ThenInclude(l => l.Copy)
                    .ThenInclude(c => c.Book)
                        .ThenInclude(b => b.BookAuthors)
                            .ThenInclude(ba => ba.Author)
            .Include(p => p.WaivedByUser);

        if (includePayments)
        {
            query = query
                .Include(p => p.Payments)
                    .ThenInclude(pm => pm.ReceivedByUser);
        }

        return query;
    }

    private async Task<List<LoanResponse>> MapLoansAsync(List<Loan> loans, DateOnly today, CancellationToken ct)
    {
        var activeBookIds = loans
            .Where(l => l.Status == LoanStatus.ACTIVE)
            .Select(l => l.Copy.BookId)
            .Distinct()
            .ToList();

        var pendingReservations = activeBookIds.Count == 0
            ? new List<(long BookId, long ReaderId)>()
            : (await _db.Reservations
                .AsNoTracking()
                .Where(r => activeBookIds.Contains(r.BookId) && r.Status == ReservationStatus.PENDING)
                .Select(r => new { r.BookId, r.ReaderId })
                .ToListAsync(ct))
                .Select(x => (x.BookId, x.ReaderId))
                .ToList();

        return loans.Select(loan =>
        {
            var (overdue, daysOverdue, accruedPenalty) = MappingHelpers.ComputeLoanOverdueMetrics(loan, today);
            var maxRenewals = loan.Membership.MembershipType.MaxRenewals;

            bool canRenew = false;
            RenewBlockReason? blockReason = null;
            if (loan.Status == LoanStatus.ACTIVE)
            {
                if (overdue)
                {
                    blockReason = RenewBlockReason.OVERDUE;
                }
                else if (loan.RenewalCount >= maxRenewals)
                {
                    blockReason = RenewBlockReason.MAX_RENEWALS_REACHED;
                }
                else if (pendingReservations.Any(pr => pr.BookId == loan.Copy.BookId && pr.ReaderId != loan.ReaderId))
                {
                    blockReason = RenewBlockReason.RESERVED_BY_OTHER;
                }
                else
                {
                    canRenew = true;
                }
            }

            return new LoanResponse
            {
                LoanId = loan.LoanId,
                Reader = MappingHelpers.ToReaderSummary(loan.Reader),
                Copy = MappingHelpers.ToCopySummary(loan.Copy),
                Book = MappingHelpers.ToBookSummary(loan.Copy.Book),
                LoanDate = loan.LoanDate,
                DueDate = loan.DueDate,
                Status = loan.Status,
                RenewalCount = loan.RenewalCount,
                MaxRenewals = maxRenewals,
                Overdue = overdue,
                DaysOverdue = daysOverdue,
                AccruedPenalty = accruedPenalty,
                CanRenew = canRenew,
                RenewBlockReason = blockReason,
                IssuedBy = MappingHelpers.ToUserSummary(loan.IssuedByUser),
                ReturnedAt = loan.Return?.ReturnDate,
                StatusHistory = loan.StatusHistory
                    .OrderBy(h => h.ChangedAt)
                    .ThenBy(h => h.HistoryId)
                    .Select(MapStatusHistoryItem)
                    .ToArray()
            };
        }).ToList();
    }

    private static LoanStatusHistoryItem MapStatusHistoryItem(LoanStatusHistory h) => new()
    {
        HistoryId = h.HistoryId,
        LoanId = h.LoanId,
        FromStatus = h.FromStatus,
        ToStatus = h.ToStatus,
        ChangedAt = h.ChangedAt,
        ChangedByUserId = h.ChangedBy,
        ChangedBy = h.ChangedByUser?.FullName,
        Note = h.Note
    };

    private async Task<List<ReservationResponse>> MapReservationsAsync(List<Reservation> reservations, CancellationToken ct)
    {
        var pendingBookIds = reservations
            .Where(r => r.Status == ReservationStatus.PENDING)
            .Select(r => r.BookId)
            .Distinct()
            .ToList();

        var earliestDueByBook = pendingBookIds.Count == 0
            ? new Dictionary<long, DateOnly>()
            : await _db.Loans
                .AsNoTracking()
                .Where(l => pendingBookIds.Contains(l.Copy.BookId) && l.Status == LoanStatus.ACTIVE)
                .GroupBy(l => l.Copy.BookId)
                .Select(g => new { BookId = g.Key, EarliestDue = g.Min(l => l.DueDate) })
                .ToDictionaryAsync(x => x.BookId, x => x.EarliestDue, ct);

        return reservations.Select(r => new ReservationResponse
        {
            ReservationId = r.ReservationId,
            Reader = MappingHelpers.ToReaderSummary(r.Reader),
            Book = MappingHelpers.ToBookSummary(r.Book),
            ReservedAt = r.ReservedAt,
            QueuePosition = r.QueuePosition,
            Status = r.Status,
            AssignedCopy = r.AssignedCopy is null ? null : MappingHelpers.ToCopySummary(r.AssignedCopy),
            ReadyAt = r.ReadyAt,
            HoldExpiresAt = r.HoldExpiresAt,
            EstimatedAvailableDate = r.Status == ReservationStatus.PENDING && earliestDueByBook.TryGetValue(r.BookId, out var est)
                ? est
                : null,
            CancelledReason = r.CancelledReason
        }).ToList();
    }

    private static ReturnResponse MapReturnResponse(
        Return ret,
        Penalty? loadedPenalty,
        TriggeredReservationSummary? triggeredReservation,
        PenaltyResponse? prebuiltPenaltyResponse = null)
    {
        var durationDays = Math.Max(0, DateOnly.FromDateTime(ret.ReturnDate).DayNumber - DateOnly.FromDateTime(ret.Loan.LoanDate).DayNumber);

        return new ReturnResponse
        {
            ReturnId = ret.ReturnId,
            LoanId = ret.LoanId,
            Copy = MappingHelpers.ToCopySummary(ret.Loan.Copy),
            ReturnDate = ret.ReturnDate,
            ConditionOnReturn = ret.ConditionOnReturn,
            DaysOverdue = ret.DaysOverdue,
            DurationDays = durationDays,
            Penalty = prebuiltPenaltyResponse ?? (loadedPenalty is null ? null : MappingHelpers.ToPenaltyResponse(loadedPenalty, false)),
            ReservationTriggered = triggeredReservation,
            ReceivedBy = MappingHelpers.ToUserSummary(ret.ReceivedByUser),
            Notes = ret.Notes
        };
    }

    private async Task<Penalty> CreateOrUpdateOverduePenaltyAsync(Loan loan, int daysOverdue, DateTime now, CancellationToken ct)
    {
        var rate = loan.Membership.MembershipType.FinePerDay;
        var maxFine = loan.Membership.MembershipType.MaxFinePerLoan;
        var amount = Math.Round(daysOverdue * rate, 2);
        if (maxFine.HasValue && amount > maxFine.Value)
        {
            amount = maxFine.Value;
        }

        var existing = await _db.Penalties
            .FirstOrDefaultAsync(p => p.LoanId == loan.LoanId && p.PenaltyType == PenaltyType.OVERDUE, ct);

        if (existing is not null)
        {
            if (existing.Status is not (PenaltyStatus.PAID or PenaltyStatus.WAIVED))
            {
                existing.DaysOverdue = daysOverdue;
                existing.RateApplied = rate;
                existing.Amount = Math.Max(existing.AmountPaid, amount);
                existing.CalculatedAt = now;
            }
            return existing;
        }

        var penalty = new Penalty
        {
            LoanId = loan.LoanId,
            ReaderId = loan.ReaderId,
            PenaltyType = PenaltyType.OVERDUE,
            DaysOverdue = daysOverdue,
            RateApplied = rate,
            Amount = amount,
            AmountPaid = 0m,
            Status = PenaltyStatus.UNPAID,
            CalculatedAt = now
        };
        _db.Penalties.Add(penalty);
        return penalty;
    }

    private async Task<TriggeredReservationSummary?> AssignCopyToNextPendingReservationAsync(
        Copy copy,
        DateTime now,
        CancellationToken ct)
    {
        var nextReservation = await _db.Reservations
            .Include(r => r.Reader)
            .Where(r => r.BookId == copy.BookId && r.Status == ReservationStatus.PENDING)
            .OrderBy(r => r.ReservedAt)
            .ThenBy(r => r.ReservationId)
            .FirstOrDefaultAsync(ct);

        if (nextReservation is null)
        {
            return null;
        }

        copy.Status = CopyStatus.ON_HOLD;
        copy.UpdatedAt = now;

        nextReservation.Status = ReservationStatus.READY;
        nextReservation.AssignedCopyId = copy.CopyId;
        nextReservation.ReadyAt = now;
        nextReservation.HoldExpiresAt = now.AddDays(HoldExpirationDays);
        nextReservation.QueuePosition = null;

        await _db.SaveChangesAsync(ct);
        await ReindexPendingQueueAsync(copy.BookId, ct);

        return new TriggeredReservationSummary
        {
            ReservationId = nextReservation.ReservationId,
            ReaderName = nextReservation.Reader.FullName,
            HoldExpiresAt = nextReservation.HoldExpiresAt.Value
        };
    }

    private async Task ReindexPendingQueueAsync(long bookId, CancellationToken ct)
    {
        var pending = await _db.Reservations
            .Where(r => r.BookId == bookId && r.Status == ReservationStatus.PENDING)
            .OrderBy(r => r.ReservedAt)
            .ThenBy(r => r.ReservationId)
            .ToListAsync(ct);

        for (var i = 0; i < pending.Count; i++)
        {
            pending[i].QueuePosition = i + 1;
        }
    }

    private async Task<Copy> ResolveCopyAsync(long? copyId, string? copyCode, CancellationToken ct)
    {
        Copy? copy = null;
        if (copyId.HasValue)
        {
            copy = await _db.Copies.AsNoTracking().FirstOrDefaultAsync(c => c.CopyId == copyId.Value, ct);
        }
        else if (!string.IsNullOrWhiteSpace(copyCode))
        {
            var normalized = copyCode.Trim().ToUpperInvariant();
            copy = await _db.Copies.AsNoTracking().FirstOrDefaultAsync(c => c.CopyCode == normalized, ct);
        }

        return copy ?? throw ApiException.NotFound("COPY_NOT_FOUND", "Specified copy was not found.");
    }

    private async Task<Reader> ResolveReaderAsync(long? readerId, string? cardNumber, CancellationToken ct)
    {
        Reader? reader = null;
        if (readerId.HasValue)
        {
            reader = await _db.Readers.FirstOrDefaultAsync(r => r.ReaderId == readerId.Value, ct);
        }
        else if (!string.IsNullOrWhiteSpace(cardNumber))
        {
            reader = await _db.Readers.FirstOrDefaultAsync(r => r.CardNumber == cardNumber.Trim(), ct);
        }

        return reader ?? throw ApiException.NotFound("READER_NOT_FOUND", "Specified reader was not found.");
    }

    private static void EnsureOwnership(long ownerReaderId, long? scopedReaderId)
    {
        if (scopedReaderId.HasValue && ownerReaderId != scopedReaderId.Value)
        {
            throw ApiException.Forbidden("FORBIDDEN", "You can only access your own records.");
        }
    }
}

