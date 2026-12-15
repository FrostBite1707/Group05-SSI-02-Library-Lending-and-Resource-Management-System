# Report Aggregation & SQL-vs-API Reconciliation Evidence — Group 05 (SSI-02)

- **Owner:** TV4 (QA, AI Docs & Report Lead)
- **Date:** 2026-12-15 (UTC)
- **Branch:** `feat/complete-ssi02`
- **Verification Environment:** Live Docker Compose stack (`ssi02-verify` — SQL Server 2022 + ASP.NET Core 10 Web API on `http://localhost:8082`)
- **Reporting Period Verified:** `2026-01-01` to `2026-12-31`

---

## 1. Database Schema & Seed State Verified via `sqlcmd`

- **EF Core Migrations Applied (`__EFMigrationsHistory`):**
  1. `20261205015752_FirstMigration`
  2. `20261215131832_AddLoanStatusHistory`
- **Observed Seeded Baseline Row Counts (before live API mutation checks):**
  - `books = 7312`
  - `copies = 24`
  - `users = 7`
  - `readers = 5`
  - `memberships = 5`
  - `loans = 11`
  - `loan_status_history = 20`
  - `returns = 6`
  - `penalties = 5`
  - `reservations = 7`

---

## 2. Live SQL-vs-API Report Reconciliation (`2026-01-01`..`2026-12-31`) — 11/11 MATCH

Every metric returned by `/api/reports/dashboard`, `/api/reports/popular-titles`, and `/api/reports/drill-down` was reconciled directly against live SQL Server queries (`sqlcmd`) on the same database state after the live API verification sequence:

| # | Metric | SQL Query Summary | SQL Value | API Value | Match |
|---:|---|---|---:|---:|---|
| 1 | **Active Loans** | `COUNT(*)` `loans` where `status='ACTIVE'` & no `returns` | `5` | `5` | **MATCH** |
| 2 | **Overdue Loans** | Active loans with `due_date < CAST(GETUTCDATE() AS DATE)` | `2` | `2` | **MATCH** |
| 3 | **Available Copies** | `COUNT(*)` `copies` where `status='AVAILABLE'` | `7` | `7` | **MATCH** |
| 4 | **Active Inventory Copies** | `COUNT(*)` `copies` where `status NOT IN ('LOST','WITHDRAWN')` | `22` | `22` | **MATCH** |
| 5 | **Availability Rate (%)** | `ROUND(100.0 * available / active_inventory, 2)` | `31.82` | `31.82` | **MATCH** |
| 6 | **Average Loan Duration (days)** | `ROUND(AVG(DATEDIFF(MINUTE, loan_date, return_date)/1440.0), 2)` | `6.38` | `6.38` | **MATCH** |
| 7 | **Period Lending Volume** | `COUNT(*)` `loans` in `2026-01-01..2026-12-31` | `21` | `21` | **MATCH** |
| 8 | **Popular Titles (Top 1 BorrowCount)** | `TOP 1 COUNT(*)` grouped by `book_id` | `5` | `5` | **MATCH** |
| 9 | **Drill-down: Active** | Active loans count vs `/api/reports/drill-down?dimension=active` | `5` | `5` | **MATCH** |
| 10 | **Drill-down: Overdue** | Overdue loans count vs `/api/reports/drill-down?dimension=overdue` | `2` | `2` | **MATCH** |
| 11 | **Drill-down: Returned** | Period returns count vs `/api/reports/drill-down?dimension=returned` | `16` | `16` | **MATCH** |

---

## 3. Additional Automated Report & Export Checks

In addition to the 11/11 live SQL Server reconciliation above, automated xUnit tests in `tests/LibraryManagement.Tests/ReportServiceTests.cs` (7/7 passed; see `tests/evidence/unit-integration-test-results.md`) verified:
- Inverted date filter `fromDate > toDate` returns `400 Bad Request` across all `/api/reports/*` endpoints.
- All 6 drill-down dimensions (`active`, `overdue`, `returned`, `category`, `month` intersected with `[fromDate, toDate]`, and `book`) match the Dashboard KPIs/charts and `LoanDto` shape.
- CSV export neutralizes all spreadsheet formula injection triggers (`=`, `+`, `-`, `@`, `\t`, `\r`) and omits UTF-8 BOM.
- JSON and XML exports produce valid UTF-8 payloads without BOM.
