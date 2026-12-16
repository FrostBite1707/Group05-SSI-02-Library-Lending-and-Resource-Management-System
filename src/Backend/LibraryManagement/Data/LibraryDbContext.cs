using LibraryManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Data;

public class LibraryDbContext : DbContext
{
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options)
        : base(options)
    {
    }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Publisher> Publishers => Set<Publisher>();
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookAuthor> BookAuthors => Set<BookAuthor>();
    public DbSet<Copy> Copies => Set<Copy>();
    public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
    public DbSet<Reader> Readers => Set<Reader>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<LoanStatusHistory> LoanStatusHistories => Set<LoanStatusHistory>();
    public DbSet<Return> Returns => Set<Return>();
    public DbSet<Renewal> Renewals => Set<Renewal>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Penalty> Penalties => Set<Penalty>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasIndex(e => e.RoleName).IsUnique();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(e => e.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(e => e.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Publisher>(entity =>
        {
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<Author>(entity =>
        {
            entity.ToTable(t =>
                t.HasCheckConstraint("CK_authors_birth_year", "[birth_year] IS NULL OR ([birth_year] >= 1000 AND [birth_year] <= 2100)"));
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasIndex(e => e.Name).IsUnique();

            entity.HasOne(e => e.ParentCategory)
                .WithMany(c => c.SubCategories)
                .HasForeignKey(e => e.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Book>(entity =>
        {
            entity.HasIndex(e => e.Isbn).IsUnique();
            entity.HasIndex(e => e.CategoryId);
            entity.HasIndex(e => e.PublisherId);

            entity.Property(e => e.Language).HasDefaultValue("en");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_books_isbn", "[isbn] LIKE '[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'");
                t.HasCheckConstraint("CK_books_publication_year", "[publication_year] >= 1000 AND [publication_year] <= 2100");
                t.HasCheckConstraint("CK_books_page_count", "[page_count] IS NULL OR [page_count] > 0");
            });

            entity.HasOne(e => e.Publisher)
                .WithMany(p => p.Books)
                .HasForeignKey(e => e.PublisherId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Category)
                .WithMany(c => c.Books)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.CreatedByUser)
                .WithMany(u => u.CreatedBooks)
                .HasForeignKey(e => e.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BookAuthor>(entity =>
        {
            entity.HasKey(e => new { e.BookId, e.AuthorId });
            entity.Property(e => e.AuthorOrder).HasDefaultValue((short)1);

            entity.HasOne(e => e.Book)
                .WithMany(b => b.BookAuthors)
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Author)
                .WithMany(a => a.BookAuthors)
                .HasForeignKey(e => e.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Copy>(entity =>
        {
            entity.HasIndex(e => e.CopyCode).IsUnique();

            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasDefaultValue(CopyStatus.AVAILABLE);
            entity.Property(e => e.AcquiredDate).HasDefaultValueSql("CAST(GETUTCDATE() AS DATE)");

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_copies_copy_code", "LEN([copy_code]) >= 4 AND LEN([copy_code]) <= 30 AND [copy_code] NOT LIKE '%[^A-Z0-9-]%'");
                t.HasCheckConstraint("CK_copies_status", "[status] IN ('AVAILABLE', 'ON_LOAN', 'ON_HOLD', 'DAMAGED', 'LOST', 'WITHDRAWN')");
                t.HasCheckConstraint("CK_copies_price", "[price] IS NULL OR [price] >= 0");
            });

            entity.HasOne(e => e.Book)
                .WithMany(b => b.Copies)
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MembershipType>(entity =>
        {
            entity.HasIndex(e => e.Name).IsUnique();

            entity.Property(e => e.MaxRenewals).HasDefaultValue((short)2);
            entity.Property(e => e.MaxReservations).HasDefaultValue((short)3);
            entity.Property(e => e.AnnualFee).HasDefaultValue(0m);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_membership_types_max_active_loans", "[max_active_loans] > 0");
                t.HasCheckConstraint("CK_membership_types_loan_days", "[loan_days] > 0");
                t.HasCheckConstraint("CK_membership_types_max_renewals", "[max_renewals] >= 0");
                t.HasCheckConstraint("CK_membership_types_renewal_days", "[renewal_days] > 0");
                t.HasCheckConstraint("CK_membership_types_fine_per_day", "[fine_per_day] >= 0");
            });
        });

        modelBuilder.Entity<Reader>(entity =>
        {
            entity.HasIndex(e => e.UserId)
                .IsUnique()
                .HasFilter("[user_id] IS NOT NULL");
            entity.HasIndex(e => e.CardNumber).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();

            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasDefaultValue(ReaderStatus.ACTIVE);
            entity.Property(e => e.RegisteredAt).HasDefaultValueSql("GETUTCDATE()");

            entity.ToTable(t =>
                t.HasCheckConstraint("CK_readers_status", "[status] IN ('ACTIVE', 'SUSPENDED', 'EXPIRED', 'CLOSED')"));

            entity.HasOne(e => e.User)
                .WithOne(u => u.Reader)
                .HasForeignKey<Reader>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.RegisteredByUser)
                .WithMany(u => u.RegisteredReaders)
                .HasForeignKey(e => e.RegisteredBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Membership>(entity =>
        {
            entity.HasIndex(e => e.ReaderId)
                .IsUnique()
                .HasFilter("[status] = 'ACTIVE'");

            entity.Property(e => e.Status).HasConversion<string>();
            entity.Property(e => e.FeePaid).HasDefaultValue(0m);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_memberships_dates", "[end_date] > [start_date]");
                t.HasCheckConstraint("CK_memberships_status", "[status] IN ('ACTIVE', 'EXPIRED', 'CANCELLED')");
            });

            entity.HasOne(e => e.Reader)
                .WithMany(r => r.Memberships)
                .HasForeignKey(e => e.ReaderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.MembershipType)
                .WithMany(mt => mt.Memberships)
                .HasForeignKey(e => e.MembershipTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Loan>(entity =>
        {
            entity.HasIndex(e => e.CopyId)
                .IsUnique()
                .HasFilter("[status] = 'ACTIVE'");
            entity.HasIndex(e => e.ReservationId)
                .IsUnique()
                .HasFilter("[reservation_id] IS NOT NULL");

            entity.Property(e => e.LoanDate).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.RenewalCount).HasDefaultValue((short)0);
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasDefaultValue(LoanStatus.ACTIVE);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_loans_due_date", "[due_date] >= CAST([loan_date] AS DATE)");
                t.HasCheckConstraint("CK_loans_renewal_count", "[renewal_count] >= 0");
                t.HasCheckConstraint("CK_loans_status", "[status] IN ('ACTIVE', 'RETURNED', 'LOST')");
            });

            entity.HasOne(e => e.Reader)
                .WithMany(r => r.Loans)
                .HasForeignKey(e => e.ReaderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Copy)
                .WithMany(c => c.Loans)
                .HasForeignKey(e => e.CopyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Membership)
                .WithMany(m => m.Loans)
                .HasForeignKey(e => e.MembershipId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Reservation)
                .WithOne(r => r.Loan)
                .HasForeignKey<Loan>(e => e.ReservationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.IssuedByUser)
                .WithMany(u => u.IssuedLoans)
                .HasForeignKey(e => e.IssuedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LoanStatusHistory>(entity =>
        {
            entity.HasIndex(e => new { e.LoanId, e.ChangedAt });

            entity.Property(e => e.ChangedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(e => e.Loan)
                .WithMany(l => l.StatusHistory)
                .HasForeignKey(e => e.LoanId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ChangedByUser)
                .WithMany()
                .HasForeignKey(e => e.ChangedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Return>(entity =>
        {
            entity.HasIndex(e => e.LoanId).IsUnique();

            entity.Property(e => e.ReturnDate).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.ConditionOnReturn).HasConversion<string>();
            entity.Property(e => e.DaysOverdue).HasDefaultValue(0);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_returns_condition", "[condition_on_return] IN ('GOOD', 'DAMAGED', 'LOST')");
                t.HasCheckConstraint("CK_returns_days_overdue", "[days_overdue] >= 0");
            });

            entity.HasOne(e => e.Loan)
                .WithOne(l => l.Return)
                .HasForeignKey<Return>(e => e.LoanId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ReceivedByUser)
                .WithMany(u => u.ReceivedReturns)
                .HasForeignKey(e => e.ReceivedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Renewal>(entity =>
        {
            entity.HasIndex(e => new { e.LoanId, e.RenewalNumber }).IsUnique();

            entity.Property(e => e.RenewedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.ToTable(t =>
                t.HasCheckConstraint("CK_renewals_due_date", "[new_due_date] > [previous_due_date]"));

            entity.HasOne(e => e.Loan)
                .WithMany(l => l.Renewals)
                .HasForeignKey(e => e.LoanId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ProcessedByUser)
                .WithMany(u => u.ProcessedRenewals)
                .HasForeignKey(e => e.ProcessedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Reservation>(entity =>
        {
            entity.HasIndex(e => new { e.ReaderId, e.BookId })
                .IsUnique()
                .HasFilter("[status] IN ('PENDING', 'READY')");

            entity.Property(e => e.ReservedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasDefaultValue(ReservationStatus.PENDING);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_reservations_queue_position", "[queue_position] IS NULL OR [queue_position] > 0");
                t.HasCheckConstraint("CK_reservations_status", "[status] IN ('PENDING', 'READY', 'FULFILLED', 'CANCELLED', 'EXPIRED')");
                t.HasCheckConstraint("CK_reservations_hold_expires", "[hold_expires_at] IS NULL OR [ready_at] IS NULL OR [hold_expires_at] > [ready_at]");
            });

            entity.HasOne(e => e.Reader)
                .WithMany(r => r.Reservations)
                .HasForeignKey(e => e.ReaderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Book)
                .WithMany(b => b.Reservations)
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.AssignedCopy)
                .WithMany(c => c.AssignedReservations)
                .HasForeignKey(e => e.AssignedCopyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Penalty>(entity =>
        {
            entity.Property(e => e.PenaltyType).HasConversion<string>();
            entity.Property(e => e.AmountPaid).HasDefaultValue(0m);
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasDefaultValue(PenaltyStatus.UNPAID);
            entity.Property(e => e.CalculatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_penalties_penalty_type", "[penalty_type] IN ('OVERDUE', 'LOST', 'DAMAGED')");
                t.HasCheckConstraint("CK_penalties_days_overdue", "[days_overdue] IS NULL OR [days_overdue] >= 0");
                t.HasCheckConstraint("CK_penalties_amount", "[amount] >= 0");
                t.HasCheckConstraint("CK_penalties_amount_paid", "[amount_paid] >= 0 AND [amount_paid] <= [amount]");
                t.HasCheckConstraint("CK_penalties_status", "[status] IN ('UNPAID', 'PARTIALLY_PAID', 'PAID', 'WAIVED')");
                t.HasCheckConstraint("CK_penalties_waive_reason", "[status] <> 'WAIVED' OR [waive_reason] IS NOT NULL");
            });

            entity.HasOne(e => e.Loan)
                .WithMany(l => l.Penalties)
                .HasForeignKey(e => e.LoanId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Reader)
                .WithMany(r => r.Penalties)
                .HasForeignKey(e => e.ReaderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.WaivedByUser)
                .WithMany(u => u.WaivedPenalties)
                .HasForeignKey(e => e.WaivedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasIndex(e => e.ReferenceNo)
                .IsUnique()
                .HasFilter("[reference_no] IS NOT NULL");

            entity.Property(e => e.PaymentMethod).HasConversion<string>();
            entity.Property(e => e.PaymentDate).HasDefaultValueSql("GETUTCDATE()");

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_payments_amount", "[amount] > 0");
                t.HasCheckConstraint("CK_payments_method", "[payment_method] IN ('CASH', 'CARD', 'TRANSFER', 'ONLINE')");
            });

            entity.HasOne(e => e.Penalty)
                .WithMany(p => p.Payments)
                .HasForeignKey(e => e.PenaltyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ReceivedByUser)
                .WithMany(u => u.ReceivedPayments)
                .HasForeignKey(e => e.ReceivedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

