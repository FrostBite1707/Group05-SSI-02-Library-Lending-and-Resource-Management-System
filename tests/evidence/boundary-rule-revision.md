# Boundary Testing & Business Rule Revision Evidence — Group 05 (SSI-02)

- **Owner:** TV4 (QA, AI Docs & Report Lead)
- **Date:** 2026-12-15 (UTC)
- **Branch:** `feat/complete-ssi02`
- **Requirement Reference:** `docs/requirements.md` §7 Deliverable 11 & `plans/TV4-QA-DOCUMENTATION.md` (`TV4-P3-T1`, `TV4-P3-T2`) — *"at least 1 business rule revised after boundary testing"*.

---

## 1. Summary of Boundary Findings & Business Rule Revisions

During systematic boundary testing and FE–BE contract auditing across TV1 Backend and TV3 Frontend, multiple edge-case and concurrency defects were identified, revised in the backend business rules (`src/Backend/LibraryManagement/`), and locked down with automated xUnit tests (`tests/LibraryManagement.Tests/`) and live SQL Server verification.

### Revision 1 (Primary SSI-02 Boundary Rule Revision): Self-Registered Reader Membership Lifecycle
- **Observed Boundary Defect (Before):** `POST /api/auth/register` created a `User` (`READER`) and `Reader` record **without** creating a `Membership`. When a newly registered reader immediately attempted their first borrow or reservation (boundary: `activeMemberships == 0`), `CirculationService` rejected the request with `409 MEMBERSHIP_EXPIRED`.
- **Revised Business Rule (After):** `ReaderService` (`POST /api/auth/register`) now atomically provisions an `ACTIVE` `Standard` `Membership` (1-year validity) in the same database transaction as the `User` and `Reader` records, enabling newly registered readers to borrow and reserve immediately within Standard quota rules.
- **Automated Verification:** `CirculationAndBusinessRulesTests.Register_AutoCreatesActiveStandardMembership_AndReaderCanBorrowImmediately` (`PASS`) + Live API verification (`POST /api/auth/register` -> immediate `POST /api/loans` `201 Created`).

### Revision 2: Concurrency-Safe Borrowing Quota, Copy Lock & Anti-Double-Pay
- **Observed Boundary Defect (Before):** Availability, borrow-quota, and penalty settlement checks performed outside locked transactions allowed race conditions when two concurrent requests targeted the same copy, the last remaining borrow quota slot (`activeLoans == MaxActiveLoans - 1`), or the same unpaid penalty.
- **Revised Business Rule (After):**
  - `CirculationService.CreateLoanAsync`: Moved reader/membership/quota/penalty/copy checks inside a database transaction with SQL Server `WITH (UPDLOCK, HOLDLOCK)` on `readers` and atomic conditional `ExecuteUpdateAsync` on `copies` (`expectedStatus -> ON_LOAN`), plus a per-key `SemaphoreSlim` fallback for the EF InMemory test provider.
  - `CirculationService.ReturnLoanAsync`: Atomic conditional transition `ACTIVE -> RETURNED/LOST` prevents double-return.
  - `CirculationService.CreatePaymentAsync` & `WaivePenaltyAsync`: Transactional row locking (`UPDLOCK, HOLDLOCK`) / atomic conditional updates prevent double-payment and overpayment.
- **Automated & Live Verification:**
  - `RbacBoundaryAndConcurrencyTests.Concurrency_ParallelBorrowSameCopy_OnlyOneSucceeds_AndCopyStatusRemainsConsistent` (`PASS`)
  - `RbacBoundaryAndConcurrencyTests.Concurrency_ParallelBorrowAtRemainingQuotaOne_NeverExceedsMaxActiveLoans` (`PASS`)
  - `RbacBoundaryAndConcurrencyTests.Concurrency_ParallelDoublePaySamePenalty_OnlyOnePaymentSucceeds` (`PASS`)
  - Live SQL Server concurrency test: parallel borrow -> `[201, 409]`, parallel full pay -> `[201, 409]` (`balance = 0`, zero overpayment).

### Revision 3: Multi-Step `LoanStatusHistory` Audit Trail & Overdue Boundary
- **Observed Boundary Defect (Before):** `Loan` lacked a persisted status history table; returning an overdue loan did not record the intermediate `OVERDUE` transition prior to `RETURNED`.
- **Revised Business Rule (After):** Added `LoanStatusHistory` (`loan_status_history` table + EF Core migration `20261215131832_AddLoanStatusHistory`) recording `ACTIVE`, `RENEWED`, `OVERDUE` (when returned past `DueDate`), and `RETURNED`/`LOST`, exposed on `GET /api/loans/{id}` and `GET /api/loans/{id}/history` (with `READER` ownership enforcement). Verified exact due-date boundary (`ReturnDate == DueDate` -> `0` days overdue, `0` penalty) vs `DueDate + 1 day` (`> 0` penalty).
- **Automated Verification:** `CirculationAndBusinessRulesTests.OverdueReturn_CreatesPenaltyAndHistory_ExactDueDateCreatesNoPenalty_PayAndWaiveWork` & `RenewLoan_EnforcesMaxLimit_OverdueBlock_AndReservationBlock_WithStatusHistory` (`PASS`).

### Revision 4: Admin Self-Lockout Guard & Input Boundary Alignment
- **Observed Boundary Defect (Before):** `UsersController` lacked dedicated role/status update endpoints with self-demotion/self-lockout guards; `WaivePenaltyRequest.Reason` minimum length (`5`) diverged from Frontend (`1`), and ISBN-13 rejected hyphenated ISBNs (`978-0132350884`).
- **Revised Business Rule (After):**
  - Added Admin-only `PUT /api/users/{id}/role` and `PUT /api/users/{id}/status`, returning `409 Conflict` on self-demotion or self-deactivation.
  - Aligned `WaivePenaltyRequest.Reason` bounds to `1..255` characters (empty `""` and `256` chars return `400 Bad Request`; `255` chars returns `200 OK`).
  - Enabled hyphen-tolerant ISBN-13 validation + normalization while rejecting short (`"1234"`) and bad-checksum (`"978-0132350889"`) ISBNs with `400 Bad Request`.
  - Standardized 1-based pagination (`page=1`, `0` normalized to `1`, `pageSize=1..100`) and dual `/pay` + `/payments` penalty endpoints across all list/payment APIs.
- **Automated Verification:**
  - `CirculationAndBusinessRulesTests.AdminUserEndpoints_UpdateRoleAndStatus_AndBlockSelfDemotionOrLockout` (`PASS`)
  - `RbacBoundaryAndConcurrencyTests.BoundaryValidation_InvalidIsbnWeakPasswordWaiveReasonAndInvertedReportDatesReturn400` (`PASS`)

---

## 2. Automated Test Coverage Confirmation

All boundary, business-rule, RBAC, concurrency, XML/XSD, and report tests execute cleanly in `mcr.microsoft.com/dotnet/sdk:10.0`:
- **Total:** `45` tests — **Passed:** `45` — **Failed:** `0` — **Skipped:** `0` (Duration: `6.4225 s`).
- Full verbatim log recorded in [`unit-integration-test-results.md`](unit-integration-test-results.md).
