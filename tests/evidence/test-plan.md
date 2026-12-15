# QA Test Plan — Group 05 (SSI-02: Library Lending and Resource Management System)

- **Owner:** TV4 (QA, AI Docs & Report Lead)
- **System Under Test:** ASP.NET Core 10 Web API (`src/Backend/LibraryManagement`), SQL Server (EF Core), ASP.NET Core MVC Web Frontend (`src/Frontend/LibraryManagement.Web`)
- **Reference Specs:**
  - `docs/requirements.md`
  - `docs/api-contract.md`
  - `docs/integration.md`
  - `plans/TV4-QA-DOCUMENTATION.md`

---

## 1. Test Scope & Objectives

### 1.1. In Scope
1. **Authentication, JWT Security & RBAC/Ownership:** Login, self-registration (with auto-created Standard Membership), `/api/auth/me`, token revocation on deactivation/role change, 4 roles (`ADMINISTRATOR`, `LIBRARIAN`, `LIBRARY_MANAGER`, `READER`), strict resource ownership for `READER`, Admin user role/status management (including self-demotion/self-lockout protection).
2. **Catalogue & Inventory Management:** CRUD for `Book`, `Author`, `Publisher`, `Category`, `Copy`; search/filter/sort/pagination; ISBN & FK validation; copy status transition guards.
3. **Readers & Memberships:** CRUD for `Reader`, issuing/renewing `Membership`, blocking delete when active loans or unpaid penalties exist.
4. **Circulation Workflow & Business Rules:**
   - Loan creation (borrowing limit quota, active/unexpired membership, overdue block, unpaid penalty block, FIFO reservation hold enforcement).
   - Multi-step `LoanStatusHistory` audit trail (`ACTIVE` / `RENEWED` / `OVERDUE` / `RETURNED` / `LOST`).
   - Renewal (max renewal limit, block when overdue, block when another reader has an active reservation).
   - Return processing (condition handling `GOOD`/`DAMAGED`/`LOST`, overdue penalty auto-calculation, FIFO reservation promotion to `READY` / `ON_HOLD` copy).
   - Reservation lifecycle (FIFO queue creation, hold assignment on return, cancel promoting next pending or freeing copy to `AVAILABLE`, lazy hold expiration).
   - Penalties & Payments (calculation, full/valid payment, atomic anti-double-pay, `Waive` restricted to `ADMINISTRATOR`/`LIBRARY_MANAGER` with reason validation).
5. **Boundary Value Analysis (BVA):** Exact quota limits, exact due-date/overdue boundaries, max renewal limits, DTO `maxLength + 1`, invalid ISBN formats, waive reason length bounds, invalid report date ranges (`fromDate > toDate`).
6. **Concurrency & State Invariants:** Parallel borrow of the same copy, parallel borrow at remaining quota = 1, parallel payment of the same unpaid penalty, copy status mutation guard during active loan/hold, reservation cancel copy-release invariant.
7. **XML/XSD Import & Export:** Valid import (`catalog-valid.xml`), XSD schema violation (`catalog-invalid-schema.xml` with `camelCase` line/column errors and 0 DB writes), business conflict rollback (`catalog-invalid-business.xml` -> `409 Conflict`, 0 partial updates), XXE/DTD rejection, and UTF-8 (no BOM) export round-trip validation against `schemas/library-catalog.xsd`.
8. **Data Aggregation, Reports & SQL Reconciliation:** All 7 SSI-02 KPIs/metrics (`Active loans`, `Overdue loans`, `Availability`, `Monthly lending volume`, `Popular titles`, `Inactive items`, `Average loan duration`), all 6 drill-down dimensions (`active`, `overdue`, `returned`, `category`, `month`, `book`), and CSV/JSON/XML export (including CSV formula injection neutralization).
9. **Frontend UI Resilience, Responsive & End-to-End (E2E):** Desktop & mobile (`390x844`) layout, `401` session cleanup & redirect to `/Account/Login`, role-based menu visibility, and full E2E flow against live Docker/deployed stack.

### 1.2. Out of Scope
- Load/stress testing beyond targeted concurrency barrier tests.
- Third-party OAuth/SSO providers (system uses local JWT Bearer authentication).

---

## 2. Roles & Access Control Matrix

| Role (Backend DB) | Role (Frontend Display) | Permitted Capabilities | Explicitly Forbidden (`403`) |
|---|---|---|---|
| `ADMINISTRATOR` | `Administrator` | Full system access: Users/Roles/Status, Catalog, Readers, Circulation, Penalties (Pay & Waive), XML Import/Export, Reports/Export | Self-demotion / self-deactivation (`400`/`409`) |
| `LIBRARIAN` | `Librarian` | Catalog & Copies CRUD, Readers & Memberships CRUD, Loans/Returns/Renewals/Reservations, Pay Penalties, XML Import/Export, Reports/Export | Users management (`/api/users`), Waive Penalty (`/api/penalties/{id}/waive`) |
| `LIBRARY_MANAGER` | `LibraryManager` | Read Catalog/Readers/Loans/Penalties, Waive Penalties, XML Export, Reports & Drill-Down & Export | Catalog/Reader mutations, Create Loan/Return/Renew, Create Reservation, XML Import, Users management |
| `READER` | `Reader` | Browse/Search Catalog, View own Reader profile, View/Renew own Loans, Create/View/Cancel own Reservations, View own Penalties | Access/mutate other readers' records, Create/Return Loans, Catalog/Reader/User mutations, Pay/Waive Penalties, XML Import/Export, Reports |

---

## 3. Test Environments & Execution Commands

1. **Automated Unit & Integration Tests (xUnit + `WebApplicationFactory<Program>`):**
   ```bash
   docker run --rm -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 \
     dotnet test tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj -c Release
   ```
2. **Manual / Collection API Testing:**
   - VS Code REST Client / JetBrains HTTP Client: `tests/api-collection/ssi02-library.http`
   - Postman / Newman (v2.1): `tests/api-collection/ssi02-library.postman_collection.json`
3. **Live Stack / E2E Testing:**
   - Docker Compose (`http://localhost:8080/api` Backend + SQL Server + `http://localhost:5001` or deployed URL Frontend).

---

## 4. Master Test Matrix (9 Standard Fields)

> **Legend:** `Actual Result`, `Pass/Fail`, and `Evidence` are updated only from real observed test executions (see `tests/evidence/unit-integration-test-results.md` for automated xUnit results).

### 4.1. Authentication, Security, RBAC & Ownership

| Test ID | Req / Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-SEC-01 | TV4-P2-T1 | API running | `GET /api/loans`, `/api/reports/dashboard`, `/api/xml/catalog/export` without `Authorization` header | Send unauthenticated requests | `401 Unauthorized` on all protected endpoints | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-SEC-02 | TV4-P2-T1 | API running | `Authorization: Bearer <forged-token-wrong-key>` | Call `GET /api/auth/me` with invalid/forged JWT | `401 Unauthorized` | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-SEC-03 | TV4-P2-T1 | Active `LIBRARIAN` user logged in | Admin deactivates user or changes role in DB; user calls `GET /api/auth/me` with old token | 1. Login & verify `200` on `/api/auth/me`<br>2. Set `IsActive=false` or change `RoleId`<br>3. Retry `/api/auth/me` | `401 Unauthorized` via `OnTokenValidated` | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-SEC-04 | TV4-P2-T1 | Public registration enabled | `POST /api/auth/register` with valid reader payload (including attempted extra role field if any) | Submit registration and inspect returned user & DB | `201 Created`, role forced to `READER`, `Reader` profile created, active `Standard` `Membership` auto-created | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-SEC-05 | TV4-P2-T1 | Two readers `R1` and `R2` with loans/reservations/penalties | `R1` token requesting `GET /api/readers/{R2}`, `GET /api/loans/{R2_loan}`, `POST /api/loans/{R2_loan}/renew`, `DELETE /api/reservations/{R2_res}`, `GET /api/penalties/{R2_pen}` | Send requests as `R1` targeting `R2` resources | `403 Forbidden` (or filtered out on list endpoints so `R1` never sees `R2` data) | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-SEC-06 | TV4-P2-T1 | `LIBRARY_MANAGER` logged in | Call `POST /api/loans/{id}/renew`, `POST /api/reservations`, `POST /api/xml/catalog/import`, `POST /api/books` | Send requests with `LIBRARY_MANAGER` JWT | `403 Forbidden` on all 4 endpoints; `200 OK` on `/api/reports/dashboard` and `/api/penalties/{id}/waive` | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-SEC-07 | TV4-P2-T1 | `ADMINISTRATOR` logged in | `PUT /api/users/{otherId}/role`, `PUT /api/users/{otherId}/status`, and self-demotion/self-lockout on `{adminId}` | 1. Update another user's role & active status<br>2. Attempt to demote or deactivate own admin account | Other user updates succeed (`200 OK`); self-demotion & self-deactivation rejected (`400`/`409`) | Pending execution | Pending | `unit-integration-test-results.md` |

### 4.2. Circulation & Business Rules

| Test ID | Req / Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-CIR-01 | TV4-P2-T2 | Reader with `Standard` membership (`MaxBorrowLimit = N`), `0` active loans, `Available` copy | `POST /api/loans` with valid reader & copy | Create loan | `201 Created` + `Location`, copy status becomes `ON_LOAN`, `LoanStatusHistory` records initial `ACTIVE` entry | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-CIR-02 | TV4-P2-T2 | Reader already has `MaxBorrowLimit` open loans | `POST /api/loans` for one more available copy | Attempt to borrow exceeding quota | `409 Conflict` (or business rule error), no new loan created, copy remains `AVAILABLE` | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-CIR-03 | TV4-P2-T2 | Reader has an overdue active loan (`DueDate < todayUtc`) | `POST /api/loans` for another available copy | Attempt to borrow while overdue | Rejected (`409 Conflict`), no new loan created | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-CIR-04 | TV4-P2-T2 | Reader has an `UNPAID` penalty exceeding threshold (`> 0`) | `POST /api/loans` for an available copy | Attempt to borrow with unpaid penalty | Rejected (`409 Conflict`), no new loan created | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-CIR-05 | TV4-P2-T3 | Active loan not overdue, `RenewalCount < maxRenewals`, no other reader's reservation | `POST /api/loans/{id}/renew` | Renew loan (as `READER` owner or `LIBRARIAN`) | `200 OK`, `DueDate` extended, `RenewalCount` incremented, `Renewal` row created with `NewDueDate == Loan.DueDate`, `LoanStatusHistory` updated | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-CIR-06 | TV4-P2-T3 | Active loan is overdue (`DueDate < now`) | `POST /api/loans/{id}/renew` | Attempt to renew overdue loan | Rejected (`409 Conflict`), `DueDate` unchanged | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-CIR-07 | TV4-P2-T3 | Active loan on Book `B`, another reader has `PENDING` or `READY` reservation on Book `B` | `POST /api/loans/{id}/renew` | Attempt to renew reserved book | Rejected (`409 Conflict`), `DueDate` unchanged | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-CIR-08 | TV4-P2-T2 | Book `B` has 0 available copies; Reader `R2` and `R3` place reservations in order | 1. `POST /api/reservations` by `R2`, then `R3`<br>2. `R1` returns copy of Book `B` | Check queue positions and return handling | `R2` promoted to `READY` with `ReservedCopyId` & `HoldExpiresAt`, copy status `ON_HOLD`; `R3` stays `PENDING`; `R3` cannot borrow held copy (`409`); `R2` can borrow it (`201`) and reservation becomes `FULFILLED` | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-CIR-09 | TV4-P2-T4 | Active loan returned late (`ReturnDate > DueDate`) | `POST /api/loans/{id}/return` with `GOOD` condition | Return overdue loan | `200 OK`, `Return` record created, `Penalty` created with `Amount = daysLate * dailyFineRate` (`UNPAID`), `LoanStatusHistory` records transition to `RETURNED` (and `OVERDUE` if applicable) | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-CIR-10 | TV4-P2-T4 | `UNPAID` penalty exists | `POST /api/penalties/{id}/payments` (or `/pay`) as `LIBRARIAN`; and `POST /api/penalties/{id}/waive` as `LIBRARY_MANAGER` | Pay one penalty; waive another penalty with valid reason | Paid penalty transitions `UNPAID -> PAID` with `Payment` record; waived penalty transitions `UNPAID -> WAIVED` with `WaiveReason`; `LIBRARIAN` calling waive gets `403` | Pending execution | Pending | `unit-integration-test-results.md` |

### 4.3. Boundary Value Analysis (BVA)

| Test ID | Req / Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-BVA-01 | TV4-P3-T1 | Reader with `MaxBorrowLimit = 5` has `4` open loans | Borrow 5th copy (exact limit), then attempt 6th copy (`limit + 1`) | Call `POST /api/loans` twice | 5th loan -> `201 Created`; 6th loan -> `409 Conflict` | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-BVA-02 | TV4-P3-T1 | Active loan with `MaxRenewals` limit | Renew up to `MaxRenewals`, then attempt `MaxRenewals + 1` | Call `POST /api/loans/{id}/renew` repeatedly | Renewals up to `MaxRenewals` succeed; next renewal rejected (`409 Conflict`) | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-BVA-03 | TV4-P3-T1 | Loan returned on exact `DueDate` vs `DueDate + 1 day` | Return loan at `DueDate` (`0` days late) vs `DueDate + 1 day` | Compare penalty creation | `0` days late -> no overdue penalty (`0 VND`); `1` day late -> `1 * DailyFineRate` penalty created | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-BVA-04 | TV4-P3-T1 | Authenticated `LIBRARIAN` | `POST /api/books` with invalid/short ISBN (`"1234"`) or non-existent `authorIds`/`categoryId`; `POST /api/readers` with `FullName` length `> maxLength` | Send boundary-invalid DTOs | `400 Bad Request` (never `500`), no DB row created | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-BVA-05 | TV4-P3-T1 | `UNPAID` penalty exists; `LIBRARY_MANAGER` logged in | `POST /api/penalties/{id}/waive` with empty reason, reason length `< minLength`, and reason length `> maxLength` | Submit boundary waive reasons | `400 Bad Request` for empty/too-short/too-long reasons; `200 OK` at valid boundary | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-BVA-06 | TV4-P4-T2 | `LIBRARY_MANAGER` logged in | `GET /api/reports/dashboard?fromDate=2026-12-31&toDate=2026-01-01` | Send inverted date range | `400 Bad Request` across all `/api/reports/*` endpoints | Pending execution | Pending | `unit-integration-test-results.md` |

### 4.4. Concurrency & State Invariants

| Test ID | Req / Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-CON-01 | TV4-P2-T5(a) | 1 `AVAILABLE` copy; 2 eligible readers `R1`, `R2` | 2 concurrent `POST /api/loans` targeting the same `copy` | Fire both requests simultaneously via `Task.WhenAll` | Exactly 1 succeeds (`201`), 1 fails (`409`); DB has exactly 1 active `Loan` for that copy and copy status is `ON_LOAN` | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-CON-02 | TV4-P2-T5(b) | Reader has `MaxBorrowLimit - 1` active loans (1 slot left); 2 `AVAILABLE` copies | 2 concurrent `POST /api/loans` for the same reader on 2 different copies | Fire both requests simultaneously | Exactly 1 succeeds (`201`), 1 fails (`409`); reader never exceeds `MaxBorrowLimit` | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-CON-03 | TV4-P2-T5(c) | 1 `UNPAID` penalty | 2 concurrent payment requests for full penalty amount | Fire both payment requests simultaneously | Exactly 1 succeeds (`200`/`201`), 1 fails (`409`); DB has exactly 1 `Payment` and penalty status is `PAID` | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-INV-01 | TV4-P2-T5(d) | Copy is `ON_LOAN` or `ON_HOLD` (ready reservation) | `PATCH/PUT /api/copies/{id}/status` to `AVAILABLE` or `DAMAGED` | Attempt manual status override | `409 Conflict`; copy status remains consistent with active loan/hold | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-INV-02 | TV4-P2-T5(e) | Reservation `Res1` is `READY` holding `Copy1`; Case A: `Res2` is `PENDING`; Case B: no other `PENDING` | Cancel `Res1` (`DELETE /api/reservations/{Res1}` or `/cancel`) | Cancel ready reservation in both cases | Case A: `Res2` becomes `READY` with `Copy1`, `Copy1` stays `ON_HOLD`. Case B: `Copy1` returns to `AVAILABLE` (never stuck `ON_HOLD`) | Pending execution | Pending | `unit-integration-test-results.md` |

### 4.5. XML / XSD Validation & Round-Trip

| Test ID | Req / Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-XML-01 | TV4-P3-T3 | `LIBRARIAN` logged in | `samples/xml/catalog-valid.xml` via `POST /api/xml/catalog/import` | Upload valid XML | `200 OK`, DB increases by exact expected books & copies | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-XML-02 | TV4-P3-T3 | `LIBRARIAN` logged in | `samples/xml/catalog-invalid-schema.xml` | Upload schema-invalid XML | `400 Bad Request`, `code == "XML_VALIDATION_FAILED"`, `errors[]` has `camelCase` `line`/`column`/`severity`/`message`, 0 DB changes | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-XML-03 | TV4-P3-T3 | `LIBRARIAN` logged in | `samples/xml/catalog-invalid-business.xml` (duplicate `CopyCode`) | Upload business-invalid XML | `409 Conflict`, `code == "DUPLICATE_COPY_CODE"`, full transaction rollback (0 partial updates in DB) | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-XML-04 | TV4-P3-T3 | `LIBRARIAN` logged in | XML with `<!DOCTYPE ... <!ENTITY xxe SYSTEM ...>>` | Post XXE payload | `400 Bad Request`, DTD prohibited, no file disclosure | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-XML-05 | TV4-P3-T3 | Books with copies exist | `GET /api/xml/catalog/export` | Download raw bytes, verify no UTF-8 BOM, validate against `schemas/library-catalog.xsd` | `200 OK`, `application/xml; charset=utf-8`, no UTF-8 BOM, 0 XSD validation errors | Pending execution | Pending | `unit-integration-test-results.md` |

### 4.6. Data Aggregation, Reports & SQL Reconciliation

| Test ID | Req / Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-RPT-01 | TV4-P4-T1/T2 | Seeded DB with known loans/returns/copies | `GET /api/reports/dashboard`, `/popular-titles`, `/inactive-items` | Compare API outputs against direct SQL / LINQ formulas from `docs/integration.md` | 100% match across all 7 metrics (`ActiveLoans`, `OverdueLoans`, `Availability`, `MonthlyLendingVolume`, `PopularTitles`, `InactiveItems`, `AverageLoanDurationDays`) | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-RPT-02 | TV4-P4-T2 | Seeded DB | `GET /api/reports/drill-down?dimension=active|overdue|returned|category|month|book` | Verify row count & membership for each dimension including `month` intersected with `[fromDate, toDate]` and `categoryId` | Every drill-down count matches source KPI/table/chart 100% | Pending execution | Pending | `unit-integration-test-results.md` |
| TC-RPT-03 | TV4-P4-T3 | Seeded DB including title starting with `=SUM(A1)` | `GET /api/reports/export?format=csv|json|xml` | Download all 3 formats | Valid UTF-8 (no BOM), matches dashboard values, CSV formula cells neutralized with leading `'` | Pending execution | Pending | `unit-integration-test-results.md` |

### 4.7. UI Resilience, Responsive & End-to-End (E2E)

| Test ID | Req / Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-E2E-01 | TV4-P5-T1 | Live Docker/Deployed FE + BE + SQL Server | Login as `Librarian` -> Create Loan -> Return Loan -> Check Dashboard -> Import XML | Execute full browser workflow | DB updated, Dashboard KPIs reflect changes immediately, XML import & validation errors display cleanly | Pending live run | Pending | Live E2E verification |
| TC-E2E-02 | TV4-P5-T2 | Live FE at `390x844` mobile viewport | Navigate across Catalog, Loans, Readers, Dashboard, XML screens | Inspect layout & console | No horizontal overflow, collapsible navbar works, tables scroll cleanly, 0 console `unhandledrejection` errors | Pending live run | Pending | Live E2E verification |
| TC-E2E-03 | TV4-P5-T2 | Logged-in session with expired/invalidated JWT | Trigger any authenticated page action when BE returns `401` | Observe FE handling | Session/cookie cleared automatically and browser redirected to `/Account/Login` | Pending live run | Pending | Live E2E verification |

---

## 5. Boundary Testing Rule Revision Tracking (SSI-02 Deliverable)

Per `docs/requirements.md` and `plans/TV4-QA-DOCUMENTATION.md`, boundary testing explicitly probes edge cases (e.g., self-registered reader attempting to borrow without a membership, overdue exact-day vs timestamp boundary, waive reason minimum length, concurrent borrow/pay race conditions). Any rule adjustment discovered and fixed during boundary testing is documented with before/after evidence in `tests/evidence/unit-integration-test-results.md` and coordinated for `AI-Usage/05-human-verification.md`.
