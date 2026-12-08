using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LibraryManagement.Migrations
{
    /// <inheritdoc />
    public partial class FirstMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "authors",
                columns: table => new
                {
                    author_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    full_name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    biography = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    birth_year = table.Column<short>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_authors", x => x.author_id);
                    table.CheckConstraint("CK_authors_birth_year", "[birth_year] IS NULL OR ([birth_year] >= 1000 AND [birth_year] <= 2100)");
                });

            migrationBuilder.CreateTable(
                name: "categories",
                columns: table => new
                {
                    category_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    parent_category_id = table.Column<long>(type: "bigint", nullable: true),
                    description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_categories", x => x.category_id);
                    table.ForeignKey(
                        name: "FK_categories_categories_parent_category_id",
                        column: x => x.parent_category_id,
                        principalTable: "categories",
                        principalColumn: "category_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "membership_types",
                columns: table => new
                {
                    membership_type_id = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    max_active_loans = table.Column<short>(type: "smallint", nullable: false),
                    loan_days = table.Column<short>(type: "smallint", nullable: false),
                    max_renewals = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)2),
                    renewal_days = table.Column<short>(type: "smallint", nullable: false),
                    max_reservations = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)3),
                    fine_per_day = table.Column<decimal>(type: "decimal(8,2)", nullable: false),
                    max_fine_per_loan = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    annual_fee = table.Column<decimal>(type: "decimal(10,2)", nullable: false, defaultValue: 0m),
                    block_threshold = table.Column<decimal>(type: "decimal(10,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_types", x => x.membership_type_id);
                    table.CheckConstraint("CK_membership_types_fine_per_day", "[fine_per_day] >= 0");
                    table.CheckConstraint("CK_membership_types_loan_days", "[loan_days] > 0");
                    table.CheckConstraint("CK_membership_types_max_active_loans", "[max_active_loans] > 0");
                    table.CheckConstraint("CK_membership_types_max_renewals", "[max_renewals] >= 0");
                    table.CheckConstraint("CK_membership_types_renewal_days", "[renewal_days] > 0");
                });

            migrationBuilder.CreateTable(
                name: "publishers",
                columns: table => new
                {
                    publisher_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    country = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    website = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_publishers", x => x.publisher_id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    role_id = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    role_name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.role_id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    role_id = table.Column<short>(type: "smallint", nullable: false),
                    username = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    password_hash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    full_name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    last_login_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.user_id);
                    table.ForeignKey(
                        name: "FK_users_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "role_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "books",
                columns: table => new
                {
                    book_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    isbn = table.Column<string>(type: "char(13)", maxLength: 13, nullable: false),
                    title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    subtitle = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    publisher_id = table.Column<long>(type: "bigint", nullable: false),
                    category_id = table.Column<long>(type: "bigint", nullable: false),
                    publication_year = table.Column<short>(type: "smallint", nullable: false),
                    edition = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    language = table.Column<string>(type: "char(2)", maxLength: 2, nullable: false, defaultValue: "en"),
                    page_count = table.Column<int>(type: "int", nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    created_by = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_books", x => x.book_id);
                    table.CheckConstraint("CK_books_isbn", "[isbn] LIKE '[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'");
                    table.CheckConstraint("CK_books_page_count", "[page_count] IS NULL OR [page_count] > 0");
                    table.CheckConstraint("CK_books_publication_year", "[publication_year] >= 1000 AND [publication_year] <= 2100");
                    table.ForeignKey(
                        name: "FK_books_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "category_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_books_publishers_publisher_id",
                        column: x => x.publisher_id,
                        principalTable: "publishers",
                        principalColumn: "publisher_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_books_users_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "readers",
                columns: table => new
                {
                    reader_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<long>(type: "bigint", nullable: true),
                    card_number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    full_name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    address = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    date_of_birth = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "varchar(10)", nullable: false, defaultValue: "ACTIVE"),
                    registered_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    registered_by = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_readers", x => x.reader_id);
                    table.CheckConstraint("CK_readers_status", "[status] IN ('ACTIVE', 'SUSPENDED', 'EXPIRED', 'CLOSED')");
                    table.ForeignKey(
                        name: "FK_readers_users_registered_by",
                        column: x => x.registered_by,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_readers_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "book_authors",
                columns: table => new
                {
                    book_id = table.Column<long>(type: "bigint", nullable: false),
                    author_id = table.Column<long>(type: "bigint", nullable: false),
                    author_order = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_book_authors", x => new { x.book_id, x.author_id });
                    table.ForeignKey(
                        name: "FK_book_authors_authors_author_id",
                        column: x => x.author_id,
                        principalTable: "authors",
                        principalColumn: "author_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_book_authors_books_book_id",
                        column: x => x.book_id,
                        principalTable: "books",
                        principalColumn: "book_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "copies",
                columns: table => new
                {
                    copy_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    book_id = table.Column<long>(type: "bigint", nullable: false),
                    copy_code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "varchar(15)", nullable: false, defaultValue: "AVAILABLE"),
                    condition_note = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    shelf_location = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    acquired_date = table.Column<DateOnly>(type: "date", nullable: false, defaultValueSql: "CAST(GETUTCDATE() AS DATE)"),
                    price = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_copies", x => x.copy_id);
                    table.CheckConstraint("CK_copies_copy_code", "LEN([copy_code]) >= 4 AND LEN([copy_code]) <= 30 AND [copy_code] NOT LIKE '%[^A-Z0-9-]%'");
                    table.CheckConstraint("CK_copies_price", "[price] IS NULL OR [price] >= 0");
                    table.CheckConstraint("CK_copies_status", "[status] IN ('AVAILABLE', 'ON_LOAN', 'ON_HOLD', 'DAMAGED', 'LOST', 'WITHDRAWN')");
                    table.ForeignKey(
                        name: "FK_copies_books_book_id",
                        column: x => x.book_id,
                        principalTable: "books",
                        principalColumn: "book_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "memberships",
                columns: table => new
                {
                    membership_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    reader_id = table.Column<long>(type: "bigint", nullable: false),
                    membership_type_id = table.Column<short>(type: "smallint", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "varchar(10)", nullable: false),
                    fee_paid = table.Column<decimal>(type: "decimal(10,2)", nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_memberships", x => x.membership_id);
                    table.CheckConstraint("CK_memberships_dates", "[end_date] > [start_date]");
                    table.CheckConstraint("CK_memberships_status", "[status] IN ('ACTIVE', 'EXPIRED', 'CANCELLED')");
                    table.ForeignKey(
                        name: "FK_memberships_membership_types_membership_type_id",
                        column: x => x.membership_type_id,
                        principalTable: "membership_types",
                        principalColumn: "membership_type_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_memberships_readers_reader_id",
                        column: x => x.reader_id,
                        principalTable: "readers",
                        principalColumn: "reader_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reservations",
                columns: table => new
                {
                    reservation_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    reader_id = table.Column<long>(type: "bigint", nullable: false),
                    book_id = table.Column<long>(type: "bigint", nullable: false),
                    reserved_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    queue_position = table.Column<int>(type: "int", nullable: true),
                    status = table.Column<string>(type: "varchar(10)", nullable: false, defaultValue: "PENDING"),
                    assigned_copy_id = table.Column<long>(type: "bigint", nullable: true),
                    ready_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    hold_expires_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    cancelled_reason = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reservations", x => x.reservation_id);
                    table.CheckConstraint("CK_reservations_hold_expires", "[hold_expires_at] IS NULL OR [ready_at] IS NULL OR [hold_expires_at] > [ready_at]");
                    table.CheckConstraint("CK_reservations_queue_position", "[queue_position] IS NULL OR [queue_position] > 0");
                    table.CheckConstraint("CK_reservations_status", "[status] IN ('PENDING', 'READY', 'FULFILLED', 'CANCELLED', 'EXPIRED')");
                    table.ForeignKey(
                        name: "FK_reservations_books_book_id",
                        column: x => x.book_id,
                        principalTable: "books",
                        principalColumn: "book_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reservations_copies_assigned_copy_id",
                        column: x => x.assigned_copy_id,
                        principalTable: "copies",
                        principalColumn: "copy_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reservations_readers_reader_id",
                        column: x => x.reader_id,
                        principalTable: "readers",
                        principalColumn: "reader_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loans",
                columns: table => new
                {
                    loan_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    reader_id = table.Column<long>(type: "bigint", nullable: false),
                    copy_id = table.Column<long>(type: "bigint", nullable: false),
                    membership_id = table.Column<long>(type: "bigint", nullable: false),
                    reservation_id = table.Column<long>(type: "bigint", nullable: true),
                    loan_date = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    renewal_count = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    status = table.Column<string>(type: "varchar(10)", nullable: false, defaultValue: "ACTIVE"),
                    issued_by = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loans", x => x.loan_id);
                    table.CheckConstraint("CK_loans_due_date", "[due_date] >= CAST([loan_date] AS DATE)");
                    table.CheckConstraint("CK_loans_renewal_count", "[renewal_count] >= 0");
                    table.CheckConstraint("CK_loans_status", "[status] IN ('ACTIVE', 'RETURNED', 'LOST')");
                    table.ForeignKey(
                        name: "FK_loans_copies_copy_id",
                        column: x => x.copy_id,
                        principalTable: "copies",
                        principalColumn: "copy_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loans_memberships_membership_id",
                        column: x => x.membership_id,
                        principalTable: "memberships",
                        principalColumn: "membership_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loans_readers_reader_id",
                        column: x => x.reader_id,
                        principalTable: "readers",
                        principalColumn: "reader_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loans_reservations_reservation_id",
                        column: x => x.reservation_id,
                        principalTable: "reservations",
                        principalColumn: "reservation_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loans_users_issued_by",
                        column: x => x.issued_by,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "penalties",
                columns: table => new
                {
                    penalty_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    loan_id = table.Column<long>(type: "bigint", nullable: false),
                    reader_id = table.Column<long>(type: "bigint", nullable: false),
                    penalty_type = table.Column<string>(type: "varchar(10)", nullable: false),
                    days_overdue = table.Column<int>(type: "int", nullable: true),
                    rate_applied = table.Column<decimal>(type: "decimal(8,2)", nullable: true),
                    amount = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    amount_paid = table.Column<decimal>(type: "decimal(10,2)", nullable: false, defaultValue: 0m),
                    status = table.Column<string>(type: "varchar(15)", nullable: false, defaultValue: "UNPAID"),
                    calculated_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    waived_by = table.Column<long>(type: "bigint", nullable: true),
                    waived_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    waive_reason = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_penalties", x => x.penalty_id);
                    table.CheckConstraint("CK_penalties_amount", "[amount] >= 0");
                    table.CheckConstraint("CK_penalties_amount_paid", "[amount_paid] >= 0 AND [amount_paid] <= [amount]");
                    table.CheckConstraint("CK_penalties_days_overdue", "[days_overdue] IS NULL OR [days_overdue] >= 0");
                    table.CheckConstraint("CK_penalties_penalty_type", "[penalty_type] IN ('OVERDUE', 'LOST', 'DAMAGED')");
                    table.CheckConstraint("CK_penalties_status", "[status] IN ('UNPAID', 'PARTIALLY_PAID', 'PAID', 'WAIVED')");
                    table.CheckConstraint("CK_penalties_waive_reason", "[status] <> 'WAIVED' OR [waive_reason] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_penalties_loans_loan_id",
                        column: x => x.loan_id,
                        principalTable: "loans",
                        principalColumn: "loan_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_penalties_readers_reader_id",
                        column: x => x.reader_id,
                        principalTable: "readers",
                        principalColumn: "reader_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_penalties_users_waived_by",
                        column: x => x.waived_by,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "renewals",
                columns: table => new
                {
                    renewal_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    loan_id = table.Column<long>(type: "bigint", nullable: false),
                    renewed_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    previous_due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    new_due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    renewal_number = table.Column<short>(type: "smallint", nullable: false),
                    processed_by = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_renewals", x => x.renewal_id);
                    table.CheckConstraint("CK_renewals_due_date", "[new_due_date] > [previous_due_date]");
                    table.ForeignKey(
                        name: "FK_renewals_loans_loan_id",
                        column: x => x.loan_id,
                        principalTable: "loans",
                        principalColumn: "loan_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_renewals_users_processed_by",
                        column: x => x.processed_by,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "returns",
                columns: table => new
                {
                    return_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    loan_id = table.Column<long>(type: "bigint", nullable: false),
                    return_date = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    condition_on_return = table.Column<string>(type: "varchar(10)", nullable: false),
                    days_overdue = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    received_by = table.Column<long>(type: "bigint", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_returns", x => x.return_id);
                    table.CheckConstraint("CK_returns_condition", "[condition_on_return] IN ('GOOD', 'DAMAGED', 'LOST')");
                    table.CheckConstraint("CK_returns_days_overdue", "[days_overdue] >= 0");
                    table.ForeignKey(
                        name: "FK_returns_loans_loan_id",
                        column: x => x.loan_id,
                        principalTable: "loans",
                        principalColumn: "loan_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_returns_users_received_by",
                        column: x => x.received_by,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    payment_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    penalty_id = table.Column<long>(type: "bigint", nullable: false),
                    amount = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    payment_method = table.Column<string>(type: "varchar(10)", nullable: false),
                    payment_date = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    reference_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    received_by = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payments", x => x.payment_id);
                    table.CheckConstraint("CK_payments_amount", "[amount] > 0");
                    table.CheckConstraint("CK_payments_method", "[payment_method] IN ('CASH', 'CARD', 'TRANSFER', 'ONLINE')");
                    table.ForeignKey(
                        name: "FK_payments_penalties_penalty_id",
                        column: x => x.penalty_id,
                        principalTable: "penalties",
                        principalColumn: "penalty_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payments_users_received_by",
                        column: x => x.received_by,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_book_authors_author_id",
                table: "book_authors",
                column: "author_id");

            migrationBuilder.CreateIndex(
                name: "IX_books_category_id",
                table: "books",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "IX_books_created_by",
                table: "books",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_books_isbn",
                table: "books",
                column: "isbn",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_books_publisher_id",
                table: "books",
                column: "publisher_id");

            migrationBuilder.CreateIndex(
                name: "IX_categories_name",
                table: "categories",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_categories_parent_category_id",
                table: "categories",
                column: "parent_category_id");

            migrationBuilder.CreateIndex(
                name: "IX_copies_book_id",
                table: "copies",
                column: "book_id");

            migrationBuilder.CreateIndex(
                name: "IX_copies_copy_code",
                table: "copies",
                column: "copy_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loans_copy_id",
                table: "loans",
                column: "copy_id",
                unique: true,
                filter: "[status] = 'ACTIVE'");

            migrationBuilder.CreateIndex(
                name: "IX_loans_issued_by",
                table: "loans",
                column: "issued_by");

            migrationBuilder.CreateIndex(
                name: "IX_loans_membership_id",
                table: "loans",
                column: "membership_id");

            migrationBuilder.CreateIndex(
                name: "IX_loans_reader_id",
                table: "loans",
                column: "reader_id");

            migrationBuilder.CreateIndex(
                name: "IX_loans_reservation_id",
                table: "loans",
                column: "reservation_id",
                unique: true,
                filter: "[reservation_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_membership_types_name",
                table: "membership_types",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_memberships_membership_type_id",
                table: "memberships",
                column: "membership_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_memberships_reader_id",
                table: "memberships",
                column: "reader_id",
                unique: true,
                filter: "[status] = 'ACTIVE'");

            migrationBuilder.CreateIndex(
                name: "IX_payments_penalty_id",
                table: "payments",
                column: "penalty_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_received_by",
                table: "payments",
                column: "received_by");

            migrationBuilder.CreateIndex(
                name: "IX_payments_reference_no",
                table: "payments",
                column: "reference_no",
                unique: true,
                filter: "[reference_no] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_penalties_loan_id",
                table: "penalties",
                column: "loan_id");

            migrationBuilder.CreateIndex(
                name: "IX_penalties_reader_id",
                table: "penalties",
                column: "reader_id");

            migrationBuilder.CreateIndex(
                name: "IX_penalties_waived_by",
                table: "penalties",
                column: "waived_by");

            migrationBuilder.CreateIndex(
                name: "IX_publishers_name",
                table: "publishers",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_readers_card_number",
                table: "readers",
                column: "card_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_readers_email",
                table: "readers",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_readers_registered_by",
                table: "readers",
                column: "registered_by");

            migrationBuilder.CreateIndex(
                name: "IX_readers_user_id",
                table: "readers",
                column: "user_id",
                unique: true,
                filter: "[user_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_renewals_loan_id_renewal_number",
                table: "renewals",
                columns: new[] { "loan_id", "renewal_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_renewals_processed_by",
                table: "renewals",
                column: "processed_by");

            migrationBuilder.CreateIndex(
                name: "IX_reservations_assigned_copy_id",
                table: "reservations",
                column: "assigned_copy_id");

            migrationBuilder.CreateIndex(
                name: "IX_reservations_book_id",
                table: "reservations",
                column: "book_id");

            migrationBuilder.CreateIndex(
                name: "IX_reservations_reader_id_book_id",
                table: "reservations",
                columns: new[] { "reader_id", "book_id" },
                unique: true,
                filter: "[status] IN ('PENDING', 'READY')");

            migrationBuilder.CreateIndex(
                name: "IX_returns_loan_id",
                table: "returns",
                column: "loan_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_returns_received_by",
                table: "returns",
                column: "received_by");

            migrationBuilder.CreateIndex(
                name: "IX_roles_role_name",
                table: "roles",
                column: "role_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_role_id",
                table: "users",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_users_username",
                table: "users",
                column: "username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "book_authors");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropTable(
                name: "renewals");

            migrationBuilder.DropTable(
                name: "returns");

            migrationBuilder.DropTable(
                name: "authors");

            migrationBuilder.DropTable(
                name: "penalties");

            migrationBuilder.DropTable(
                name: "loans");

            migrationBuilder.DropTable(
                name: "memberships");

            migrationBuilder.DropTable(
                name: "reservations");

            migrationBuilder.DropTable(
                name: "membership_types");

            migrationBuilder.DropTable(
                name: "copies");

            migrationBuilder.DropTable(
                name: "readers");

            migrationBuilder.DropTable(
                name: "books");

            migrationBuilder.DropTable(
                name: "categories");

            migrationBuilder.DropTable(
                name: "publishers");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "roles");
        }
    }
}
