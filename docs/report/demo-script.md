# Live Demo Script (5–7 Minutes) — Group 05 (SSI-02)

**System:** Library Lending and Resource Management System (SSI-02)  
**Target Duration:** 6 minutes (flexible 5–7 minutes)  
**Environment:** Live Azure Deployment (`https://ssi02-group05.eastasia.cloudapp.azure.com` Frontend MVC `.NET 10` & Backend API `.NET 10` via Caddy HTTPS, `/swagger/index.html`, `/health`) or Local Docker Compose 3-service stack (`http://localhost:3000`, `http://localhost:8080`, `localhost:1433`).  
> **Live Azure URLs (Deployed & Verified):** Frontend `https://ssi02-group05.eastasia.cloudapp.azure.com` | Swagger `https://ssi02-group05.eastasia.cloudapp.azure.com/swagger/index.html` | Health `https://ssi02-group05.eastasia.cloudapp.azure.com/health`. You can demo directly on the live Azure HTTPS URLs or run the local Docker Compose fallback below.

---

## Pre-Demo Setup (Run 2 Minutes Before Presenting)

```bash
# 1. Ensure .env exists (copied from .env.example with valid MSSQL_SA_PASSWORD & JWT_SECRET >= 32 chars)
cp -n .env.example .env

# 2. Start SQL Server 2022, .NET 10 Backend, and .NET 10 Frontend
docker compose up -d --build --wait

# 3. Verify all 3 containers are healthy
docker compose ps
curl -s http://localhost:8080/health
```

### Seeded Demo Accounts (`SEED_DEMO_DATA=true`)

| Role | Username | Email | Primary Demo Focus |
|---|---|---|---|
| **Administrator** | `admin` | `admin@library.local` | User/Role management (`/Users`), self-lockout guard, full Dashboard |
| **Librarian** | `librarian` | `librarian@library.local` | Books/Copies, Loans, Renewals, Returns, Penalties, XML Import/Export |
| **Library Manager** | `manager` | `manager@library.local` | Analytics Dashboard, Drill-down, Export (CSV/JSON/XML), Penalty Waive |
| **Reader** | `reader` | `reader@library.local` | Restricted nav, Catalog search, Own Loans/History/Reservations only |

*(Use the seeded local demo passwords configured in `DbSeeder.cs` for local/demo runs; never reuse demo credentials in production.)*

---

## Step-by-Step Walkthrough (0:00 – 6:30)

### Segment 1 — System Health, Architecture & Admin Role (`0:00 – 1:00`)
1. Show terminal `docker compose ps` confirming `ssi02-sqlserver`, `ssi02-backend`, and `ssi02-frontend` are all `(healthy)`.
2. Briefly open `http://localhost:8080/swagger` to show the 30+ REST endpoints under `/api/*` (Catalogue, Readers, Loans, Reservations, Penalties, XML, Reports).
3. Open `http://localhost:3000` and sign in as **`admin`** (`Administrator`).
4. Navigate to **`/Users`**:
   - Point out all 4 roles (`ADMINISTRATOR`, `LIBRARIAN`, `LIBRARY_MANAGER`, `READER`).
   - Show that self-demotion/self-deactivation is protected in the UI and enforced with `409 Conflict` by `PUT /api/users/{id}/role` and `/status`.
5. Navigate to **`/Books`**:
   - Highlight the **7,312 seeded books** (7,300 cleaned CSV + 12 curated demo books), windowed pagination, search (`q`), category filter, and `Available Only` filter.

### Segment 2 — Circulation Lifecycle & `LoanStatusHistory` (`1:00 – 2:30`)
1. Log out and sign in as **`librarian`** (`Librarian`). Notice `Users` is hidden from navigation (RBAC).
2. Open **`/Loans`** -> click **Create Loan**:
   - Select an active reader (e.g., `Demo Reader`, `LIB-2026-000001`) and an `AVAILABLE` copy code (e.g., from *Clean Code* or *The Pragmatic Programmer*).
   - Submit -> `201 Created`; open the newly created loan's **Details** page (`/Loans/Details/{id}`).
3. **Show `LoanStatusHistory` Timeline**:
   - Point out the initial `-> ACTIVE` transition with UTC timestamp and actor.
4. Click **Renew Loan**:
   - Due date extends by the membership tier's renewal days (`+7` days for Standard).
   - Refresh **Loan Details** -> `LoanStatusHistory` now displays `ACTIVE -> RENEWED`.
5. Click **Return Book**:
   - Choose `ConditionOnReturn = DAMAGED` with a short note -> submit.
   - Show that `LoanStatusHistory` appends `RENEWED -> RETURNED` and an `UNPAID` penalty is automatically created under **`/Penalties`**.
6. Open **`/Penalties`**:
   - Demonstrate a partial or full payment via **Pay** (`POST /api/penalties/{id}/pay`), noting that the **Waive** button is restricted to `LibraryManager` / `Administrator`.

### Segment 3 — Library Manager: Penalty Waive & Analytics Dashboard (`2:30 – 4:00`)
1. Log out and sign in as **`manager`** (`LibraryManager`).
2. Open **`/Penalties`**:
   - Select an `UNPAID` penalty -> click **Waive**, enter a valid reason (`1..255` chars), and confirm -> status transitions atomically to `WAIVED`.
3. Open **`/Dashboard`**:
   - Show the **4 KPI Cards**: `Active Loans`, `Overdue Loans`, `Availability Rate (%)`, and `Average Loan Duration (days)`.
   - Show the **2 Chart.js Charts**: *Monthly Lending Volume* and *Popular Titles (Top 5)*.
   - Show the **Grouped Summary Table** by Category.
   - Apply a **Date Range** + **Category** filter and click **Apply** (mention that inverted dates `fromDate > toDate` return `400 Bad Request`).
   - Click a KPI card (e.g., **Active Loans** or **Overdue Loans**) or a **Category** row to demonstrate **Drill-Down** (`GET /api/reports/drill-down`), confirming the exact row count matches the KPI.
   - Click **Export CSV** (note UTF-8 no-BOM + CWE-1236 formula injection neutralization) and mention JSON/XML export options.

### Segment 4 — XML/XSD Catalog Import, Validation & Rollback (`4:00 – 5:15`)
1. Log out and sign in as **`librarian`** (or **`admin`**) and open **`/XmlCatalog`**.
2. **Export XML**: Click **Export Catalog XML** (`GET /api/xml/catalog/export`) -> open the downloaded file briefly to show `<?xml version="1.0" encoding="utf-8"?>` and `xmlns="urn:ssi02:library-catalog:v1"`.
3. **Invalid Schema Rejection (`400`)**: Upload `samples/xml/catalog-invalid-schema.xml`:
   - Show the structured `camelCase` XSD line/column error diagnostics rendered in the UI.
   - Emphasize: validated by `XmlSchemaSet` (`DtdProcessing.Prohibit`) **before** opening any DB transaction (`0` DB writes).
4. **Business Conflict Rollback (`409`)**: Upload `samples/xml/catalog-invalid-business.xml`:
   - Passes XSD, hits duplicate `Copy/@code` inside `IsolationLevel.Serializable` -> full rollback, `409 Conflict`, **zero partial updates**.
5. **Valid Import (`200`)**: Upload `samples/xml/catalog-valid.xml` (on a fresh DB or with unique copy codes) -> books & copies inserted atomically.

### Segment 5 — Reader Role, 401 Session Handling & Mobile `390x844` (`5:15 – 6:15`)
1. Log out and sign in as **`reader`** (`Reader`).
2. Point out the **role-restricted navbar**: only `Books`, `Loans`, `Reservations`, `Penalties` (no `Dashboard`, `Users`, `Readers`, or `XmlCatalog`).
3. Show **`/Books`** search and **`/Loans`** (only the logged-in reader's own loans; cross-reader ID access returns `403 Forbidden`).
4. Open Browser DevTools -> toggle **Device Toolbar (`390 x 844` iPhone 12/14 viewport)**:
   - Navigate across `/Books` and `/Loans` (and `/Dashboard` when signed in as staff).
   - Confirm **zero horizontal overflow** (`document.documentElement.scrollWidth === 390`).
5. Mention **`401` Resilience**: If a user's JWT expires or an admin deactivates their account (`OnTokenValidated`), `UnauthorizedExceptionFilter` clears session and redirects cleanly to `/Account/Login?returnUrl=...`.

---

## Backup Defence Talking Points (5 Mandatory Q&A Checks)
1. **ERD Relationship:** Explain any FK across the 18 tables (e.g., `loans` -> `loan_status_history` with `DeleteBehavior.Restrict` and composite index `(LoanId, ChangedAt)`).
2. **Request Trace:** Browser -> MVC `LoansController` -> `ApiClient` (`AuthHeaderHandler` adds Bearer JWT) -> Backend `LoansController` -> `CirculationService` (`UPDLOCK, HOLDLOCK` / `ExecuteUpdateAsync`) -> SQL Server 2022.
3. **XSD Validation:** Show `schemas/library-catalog.xsd` (`CopyCodeType` `[A-Za-z0-9\-]{4,30}`, no `^`/`$` in W3C XSD 1.0, `DtdProcessing.Prohibit`).
4. **Manual KPI Calculation:** Walk through `AvailabilityRatePercent = ROUND(100.0 * AvailableCopies / ActiveInventoryCopies, 2)` (excluding `LOST`/`WITHDRAWN`, keeping `DAMAGED`).
5. **AI Decision Justification:** Cite any of the 9 documented `Modified`/`Rejected` AI cases in `AI-Usage/07-reflection.md` (e.g., rejecting UTF-16 `StringWriter` for XML Export or removing `^`/`$` from XSD 1.0 patterns).
