# Live Azure Deployment & Playwright E2E Verification Report — Group 05 (SSI-02)

- **Target Environment:** Azure (`https://ssi02-group05.eastasia.cloudapp.azure.com`)
- **Reverse Proxy / TLS:** Caddy (`Let's Encrypt` cert `CN=ssi02-group05.eastasia.cloudapp.azure.com`, valid `2026-12-15` to `2027-03-15`) -> Kestrel (`.NET 10`)
- **Swagger UI:** `https://ssi02-group05.eastasia.cloudapp.azure.com/swagger/index.html`
- **Health Endpoint:** `https://ssi02-group05.eastasia.cloudapp.azure.com/health`
- **Verification Date:** `2026-12-15` (UTC `14:56`–`15:01`)
- **Overall Result:** **ALL PASS — 37/37 Live API & TLS Checks + 29/29 Playwright Real-Browser Checks**

---

## 1. Live Azure HTTPS, Health & Swagger Verification

| Check | Endpoint | HTTP Status | Observed Latency | Observed Result |
|---|---|---:|---:|---|
| TLS / Cert Validation | `ssi02-group05.eastasia.cloudapp.azure.com:443` | — | — | `TLS=0` (trusted Let's Encrypt `YE1`, HTTP/2 via Caddy) |
| Frontend Root | `GET /` | `200 OK` | `464.5 ms` | ASP.NET Core MVC HTML (`<!DOCTYPE html>`) |
| Root Health Check | `GET /health` | `200 OK` | `264.7 ms` | `{"status":"Healthy","database":"Connected"}` |
| API Health Check | `GET /api/health` | `200 OK` | `349.3 ms` | `{"status":"Healthy","database":"Connected"}` |
| Swagger UI | `GET /swagger/index.html` | `200 OK` | `304.4 ms` | Swagger static bundle served cleanly |

---

## 2. Live Azure API, RBAC, Data & XML Verification (`37/37 PASS`, Non-Destructive)

### 2.1 Authentication & 4-Role RBAC
| Check | HTTP Status | Latency | Observed Result |
|---|---:|---:|---|
| `POST /api/auth/login` (`admin`) + `GET /api/auth/me` | `200` / `200` | `412.1 ms` / `307.4 ms` | `id=1`, `role=ADMINISTRATOR`, JWT issued |
| `POST /api/auth/login` (`librarian`) + `GET /api/auth/me` | `200` / `200` | `409.4 ms` / `306.7 ms` | `id=2`, `role=LIBRARIAN`, JWT issued |
| `POST /api/auth/login` (`manager`) + `GET /api/auth/me` | `200` / `200` | `409.6 ms` / `307.2 ms` | `id=3`, `role=LIBRARY_MANAGER`, JWT issued |
| `POST /api/auth/login` (`reader`) + `GET /api/auth/me` | `200` / `200` | `409.6 ms` / `307.3 ms` | `id=4`, `role=READER`, JWT issued |
| `GET /api/users?page=1&pageSize=10` (`admin` / `manager`) | `200` / `200` | `307.1 ms` / `307.2 ms` | Allowed (`Administrator`, `LibraryManager`) |
| `GET /api/users?page=1&pageSize=10` (`librarian` / `reader`) | `403` / `403` | `307.1 ms` / `306.7 ms` | Forbidden as required |
| `GET /api/reports/dashboard` (`admin` / `manager` / `librarian`) | `200` / `200` / `200` | `510.1` / `518.8` / `507.0 ms` | Allowed for staff roles |
| `GET /api/reports/dashboard` (`reader`) | `403` | `307.5 ms` | Forbidden for `Reader` |

### 2.2 Catalog, Circulation, Ownership Isolation, Reports & XML Rollback
| Check | HTTP Status | Latency | Observed Result |
|---|---:|---:|---|
| `GET /api/books?page=1&pageSize=10` | `200` | `302.3 ms` | `totalCount=7312`, `pageItems=10` |
| `GET /api/books/1614` & `/api/books/1614/copies` | `200` / `200` | `209.2 ms` / `307.6 ms` | Book detail & copies returned (`len=0` for CSV book #1614) |
| `GET /api/loans?page=1&pageSize=20` | `200` | `408.8 ms` | `totalItems=11`, `items=11` |
| `GET /api/loans/7/history` | `200` | `307.1 ms` | `historyEntries=1` (`LoanStatusHistory` returned) |
| `GET /api/readers/me` (`reader`) | `200` | `307.7 ms` | `readerId=1`, `card=LIB-2026-000001` |
| Cross-reader `GET /api/loans/11` & `/history` (`reader` vs `readerId=3`) | `403` / `403` | `306.2 ms` / `307.2 ms` | Cross-reader loan & history blocked |
| `GET /api/penalties?page=1&pageSize=20` | `200` | `307.1 ms` | `totalItems=5`, `items=5` |
| Cross-reader `GET /api/penalties/5` (`reader`) | `403` | `307.3 ms` | Cross-reader penalty access blocked |
| `GET /api/reservations?page=1&pageSize=20` | `200` | `307.0 ms` | `totalItems=7`, `items=7` |
| `GET /api/reports/dashboard` | `200` | `409.0 ms` | `activeLoans=5`, `overdueLoans=2`, `availableCopies=12`, `activeInventoryCopies=21`, `availabilityRatePercent=57.14`, `averageLoanDurationDays=17` |
| `GET /api/reports/popular-titles?top=5` | `200` | `424.6 ms` | `count=5` |
| `GET /api/reports/inactive-items` | `200` | `1725.9 ms` | `count=5000` (capped at `MaxReportRows=5000`) |
| `GET /api/reports/drill-down?dimension=active` | `200` | `298.6 ms` | `rows=5` |
| `GET /api/xml/catalog/export` | `200` | `307.1 ms` | `5062` bytes valid XML (`urn:ssi02:library-catalog:v1`) |
| `POST /api/xml/catalog/import` (`samples/xml/catalog-invalid-schema.xml`) | `400` | `307.4 ms` | `code=XML_VALIDATION_FAILED`, `errors=2`, `booksBefore=7312`, `booksAfter=7312` (`0` rows inserted) |

---

## 3. Real-Browser Playwright E2E Verification (`29/29 PASS`)

Executed via headless Chromium (`1440x900` desktop & `390x844` mobile) against `https://ssi02-group05.eastasia.cloudapp.azure.com`:

- **Auth Guard:** Unauthenticated `GET /Loans` redirected cleanly (`302` -> `200`) to `/Account/Login?returnUrl=%2FLoans`.
- **Role-Based Navigation Verified:**
  - `Administrator`: `['Home', 'Books', 'Readers', 'Loans', 'Reservations', 'Penalties', 'XML Catalog', 'Dashboard', 'Users']`
  - `Librarian`: `['Home', 'Books', 'Readers', 'Loans', 'Reservations', 'Penalties', 'XML Catalog', 'Dashboard']` (no `Users`)
  - `Reader`: `['Home', 'Books', 'Loans', 'Reservations', 'Penalties']` (scoped)
- **Desktop (`1440x900`) Screens Verified (`200 OK`):**
  - `/Dashboard` (`2` Chart.js `<canvas>` charts + KPI cards + category/inactive tables)
  - `/Books` (list `7,312` books, search `?q=Harry`, pagination `?page=2`, and `/Books/Details/2400`)
  - `/CatalogMeta`, `/Readers`, `/Loans`, `/Loans/Details/7` (displaying `Status History (1)`), `/Reservations`, `/Penalties`, `/Users` (Admin), `/XmlCatalog`
- **Mobile (`390x844`) Responsive Overflow Check (`scrollWidth <= innerWidth`):**
  - `/Dashboard`: `scrollWidth=390`, `innerWidth=390` (`0px` overflow)
  - `/Books`: `scrollWidth=390`, `innerWidth=390` (`0px` overflow)
  - `/Loans`: `scrollWidth=390`, `innerWidth=390` (`0px` overflow)
  - `/Penalties`: `scrollWidth=390`, `innerWidth=390` (`0px` overflow)
  - `/XmlCatalog`: `scrollWidth=390`, `innerWidth=390` (`0px` overflow)
- **Runtime Health:** `0` browser console errors, `0` uncaught page errors, `0` HTTP `5xx` responses across all tested pages.
- **Note / Observation:** `/Dashboard` renders all `5,000` inactive items rows into the DOM (`1725.9 ms` API response), which loads cleanly without errors, though client-side or server-side pagination on the Inactive Items table could improve DOM size in a future iteration.

---

## 4. Captured Deployed Azure Screenshots

| Screenshot | Viewport / Role | Description |
|---|---|---|
| [`01-azure-admin-dashboard-desktop.png`](screenshots/deployed/01-azure-admin-dashboard-desktop.png) | Desktop (`1440x1100`) — Admin | Live Azure Admin Dashboard KPIs, Chart.js graphs, and summary tables |
| [`02-azure-books-list-desktop.png`](screenshots/deployed/02-azure-books-list-desktop.png) | Desktop (`1440x900`) — Admin | Live Azure Books Catalogue (`7,312` books, `Page 1 of 732`) |
| [`03-azure-loan-detail-history-desktop.png`](screenshots/deployed/03-azure-loan-detail-history-desktop.png) | Desktop (`1440x900`) — Admin | Live Azure Loan `#7` detail view showing `LoanStatusHistory` |
| [`04-azure-users-admin-desktop.png`](screenshots/deployed/04-azure-users-admin-desktop.png) | Desktop (`1440x900`) — Admin | Live Azure Admin User Management screen |
| [`05-azure-reader-books-desktop.png`](screenshots/deployed/05-azure-reader-books-desktop.png) | Desktop (`1440x900`) — Reader | Live Azure Reader scoped navigation menu and Books catalog |
| [`06-azure-mobile-books-390x844.png`](screenshots/deployed/06-azure-mobile-books-390x844.png) | Mobile (`390x844`) — Librarian | Live Azure Mobile Books page verified with `scrollWidth == 390` |
