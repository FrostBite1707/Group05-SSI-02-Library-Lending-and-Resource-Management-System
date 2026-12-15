using LibraryManagement.DTOs;
using LibraryManagement.Models;

namespace LibraryManagement.Services;

public static class MappingHelpers
{
    public static PagedResponse<T> ToPagedResponse<T>(
        IReadOnlyList<T> items,
        int page,
        int pageSize,
        long totalItems)
    {
        var totalPages = pageSize <= 0 ? 0 : (int)Math.Ceiling(totalItems / (double)pageSize);
        return new PagedResponse<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = totalPages
        };
    }

    public static BookSummary ToBookSummary(Book book) => new()
    {
        BookId = book.BookId,
        Isbn = book.Isbn,
        Title = book.Title,
        Authors = book.BookAuthors
            .OrderBy(ba => ba.AuthorOrder)
            .Select(ba => ba.Author.FullName)
            .ToArray()
    };

    public static CopySummary ToCopySummary(Copy copy) => new()
    {
        CopyId = copy.CopyId,
        BookId = copy.BookId,
        CopyCode = copy.CopyCode,
        Status = copy.Status
    };

    public static ReaderSummary ToReaderSummary(Reader reader) => new()
    {
        ReaderId = reader.ReaderId,
        CardNumber = reader.CardNumber,
        FullName = reader.FullName
    };

    public static UserSummary ToUserSummary(User user) => new()
    {
        UserId = user.UserId,
        FullName = user.FullName
    };

    public static UserResponse ToUserResponse(User user) => ToUserResponseWithReaderId(user, user.Reader?.ReaderId);

    public static UserResponse ToUserResponseWithReaderId(User user, long? readerId) => new()
    {
        UserId = user.UserId,
        Username = user.Username,
        FullName = user.FullName,
        Email = user.Email,
        RoleName = user.Role.RoleName,
        ReaderId = readerId ?? user.Reader?.ReaderId,
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt,
        LastLoginAt = user.LastLoginAt
    };

    public static PaymentResponse ToPaymentResponse(Payment payment) => new()
    {
        PaymentId = payment.PaymentId,
        PenaltyId = payment.PenaltyId,
        Amount = payment.Amount,
        PaymentMethod = payment.PaymentMethod,
        PaymentDate = payment.PaymentDate,
        ReferenceNo = payment.ReferenceNo,
        ReceivedBy = ToUserSummary(payment.ReceivedByUser)
    };

    public static PenaltyResponse ToPenaltyResponse(Penalty penalty, bool includePayments) => new()
    {
        PenaltyId = penalty.PenaltyId,
        LoanId = penalty.LoanId,
        Reader = ToReaderSummary(penalty.Reader),
        Book = ToBookSummary(penalty.Loan.Copy.Book),
        PenaltyType = penalty.PenaltyType,
        DaysOverdue = penalty.DaysOverdue,
        RateApplied = penalty.RateApplied,
        Amount = penalty.Amount,
        AmountPaid = penalty.AmountPaid,
        Balance = Math.Max(0m, penalty.Amount - penalty.AmountPaid),
        Status = penalty.Status,
        CalculatedAt = penalty.CalculatedAt,
        WaivedBy = penalty.WaivedByUser is null ? null : ToUserSummary(penalty.WaivedByUser),
        WaivedAt = penalty.WaivedAt,
        WaiveReason = penalty.WaiveReason,
        Payments = includePayments
            ? penalty.Payments.OrderBy(p => p.PaymentDate).Select(ToPaymentResponse).ToArray()
            : null
    };

    public static (bool Overdue, int DaysOverdue, decimal AccruedPenalty) ComputeLoanOverdueMetrics(
        Loan loan,
        DateOnly today)
    {
        if (loan.Status != LoanStatus.ACTIVE || loan.DueDate >= today)
        {
            return (false, 0, 0m);
        }

        var daysOverdue = today.DayNumber - loan.DueDate.DayNumber;
        var finePerDay = loan.Membership.MembershipType.FinePerDay;
        var maxFine = loan.Membership.MembershipType.MaxFinePerLoan;

        var penalty = daysOverdue * finePerDay;
        if (maxFine.HasValue && penalty > maxFine.Value)
        {
            penalty = maxFine.Value;
        }

        return (true, daysOverdue, Math.Round(penalty, 2));
    }
}

