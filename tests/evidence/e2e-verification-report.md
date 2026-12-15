# Live Docker Compose & Playwright E2E Verification Report — Group 05 (SSI-02)

- **Owner:** TV4 (QA, AI Docs & Report Lead)
- **Date:** 2026-12-15 (UTC)
- **Branch:** `feat/complete-ssi02`
- **Overall Result:** **ALL PASS (100% Green)**

---

## 1. Live Docker Compose Stack Verification (`ssi02-verify`)

- Built and started all 3 tiers cleanly using an isolated verification project (`ssi02-verify`):
  - **SQL Server 2022** (port `1435`) — `(healthy)`
  - **ASP.NET Core 10 Web API Backend** (`http://localhost:8082`) — `(healthy)`
  - **ASP.NET Core MVC `.NET 10` Web Frontend** (`http://localhost:3002`, `net10.0`, `Microsoft.AspNetCore.App 10.0.16`, non-root `uid=1654(app)`) — `(healthy)`
- **EF Core Migrations Applied Automatically:**
  - `20261205015752_FirstMigration`
  - `20261215131832_AddLoanStatusHistory`
- **Seeded Database Counts (`sqlcmd`):** `books=7312`, `copies=24`, `users=7`, `readers=5`, `memberships=5`, `loans=11`, `loan_status_history=20`, `returns=6`, `penalties=5`, `reservations=7`.
- **Teardown:** Verification stack torn down cleanly (`docker compose -p ssi02-verify down -v`) after evidence collection.

---

## 2. Live API, RBAC, Concurrency & XML Verification (`http://localhost:8082`) — 27/27 PASS

| Verification Area | Observed Live Result | Status |
|---|---|---|
| **Auth & Register Auto-Membership** | `POST /api/auth/register` (`201 Created`) auto-created `ACTIVE` `Standard` membership -> immediate borrow (`201`) and return (`200`) succeeded | PASS |
| **4-Role RBAC & Ownership** | `GET /api/users` (`ADMINISTRATOR`/`LIBRARY_MANAGER` `200`, `LIBRARIAN`/`READER` `403`); `PUT /api/users/{id}/role` (`ADMINISTRATOR`-only, others `403`); `/api/reports/dashboard` (Staff `200`, `READER` `403`); Reader1 blocked (`403`) from Reader2's loan, loan history, renew, penalty GET & pay; `LIBRARIAN` blocked (`403`) from waiving penalty | PASS |
| **Circulation + `LoanStatusHistory` + Penalties** | Create (`201`) -> Renew (`200`) -> Return `GOOD` (`200`) recorded `ACTIVE -> RENEWED -> RETURNED` in `GET /api/loans/{id}/history`. Return `DAMAGED` created `UNPAID` penalty -> partial `/pay` (`201`) + remaining `/payments` (`201`) -> `PAID` (`amountPaid=65.0`). `LIBRARY_MANAGER` waive (`200`) -> `WAIVED` | PASS |
| **Real SQL Server Concurrency** | 2 concurrent `POST /api/loans` on same copy -> `[201, 409]`. 2 concurrent full `POST /api/penalties/{id}/pay` -> `[201, 409]`, `status=PAID`, `amountPaid=95.0`, `balance=0` (zero overpayment) | PASS |
| **Admin User Management** | Self-demotion & self-deactivation blocked (`409 Conflict`); `PUT /api/users/{id}/role` & `PUT /api/users/{id}/status` succeeded (`200 OK`) for another user | PASS |
| **XML Catalog Import/Export** | `GET /api/xml/catalog/export` (`200 OK`, valid `urn:ssi02:library-catalog:v1`); valid import (`200 OK`, 1 book + 1 copy created); invalid XSD import (`400 Bad Request`, `XML_VALIDATION_FAILED`) rolled back cleanly (`0` books inserted) | PASS |
| **SQL-vs-API Report Reconciliation** | **11/11 MATCH** across KPIs, period volume, popular titles, and drill-down endpoints (see [`report-reconciliation.md`](report-reconciliation.md)) | PASS |

---

## 3. Real-Browser Playwright E2E Verification (`http://localhost:3002`, `.NET 10`) — ALL PASS (`50/50`)

- **Roles & Navigation Verified:** `Administrator`, `Librarian`, and `Reader` logins confirmed with role-appropriate navigation menus and route guards.
- **Screens Verified:** Dashboard KPIs & charts, Books list/search/pagination/detail, CatalogMeta, Readers, Loans list/detail + `LoanStatusHistory` timeline, Reservations, Penalties, Admin Users role/status management, and XML Catalog import/export.
- **401 Session Expiry Handling:** Verified that an invalidated/expired session clears cookies/session and redirects cleanly to `/Account/Login?returnUrl=%2FLoans`.
- **Console & Network Health:** `0` browser console errors, `0` uncaught page errors, `0` HTTP `5xx` responses.
- **Mobile Responsive (`390x844`) Regression Caught & Fixed:**
  - *Initial Finding:* Playwright DOM check caught horizontal overflow on `390x844` (`document.documentElement.scrollWidth = 455 > innerWidth = 390`) caused by `white-space: nowrap` on `.footer` in `_Layout.cshtml.css`.
  - *Fix & Re-verification:* Frontend updated `.footer` to `white-space: normal; line-height: 1.5; padding: 0.75rem 0;`, rebuilt the `frontend` container, and re-verified `scrollWidth == 390 == innerWidth` across `/Dashboard`, `/Books`, `/Loans`, `/Penalties`, and `/Users`.

---

## 4. Captured E2E Screenshot Evidence

| Screenshot | Viewport / Role | Description |
|---|---|---|
| [`01-admin-dashboard-desktop.png`](screenshots/01-admin-dashboard-desktop.png) | Desktop (`1440x900`) — Admin | Admin Dashboard KPIs, monthly lending chart, and category summary |
| [`02-books-list-desktop.png`](screenshots/02-books-list-desktop.png) | Desktop (`1440x900`) — Admin | Books catalog listing with search, filter, and pagination |
| [`07-loan-detail-history-desktop.png`](screenshots/07-loan-detail-history-desktop.png) | Desktop (`1440x900`) — Staff | Loan detail view displaying `LoanStatusHistory` transitions |
| [`10-users-admin-desktop.png`](screenshots/10-users-admin-desktop.png) | Desktop (`1440x900`) — Admin | Admin Users management with role & active status controls |
| [`13-mobile-books-390x844.png`](screenshots/13-mobile-books-390x844.png) | Mobile (`390x844`) — Staff | Mobile Books view verified with `0px` horizontal overflow |
| [`14-reader-books-desktop.png`](screenshots/14-reader-books-desktop.png) | Desktop (`1440x900`) — Reader | Reader role-scoped navigation menu and Books catalog view |
