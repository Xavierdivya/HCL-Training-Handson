# Daily Test Report

## Verification status

- Day 1–2: NOT VERIFIED from available day-specific progress evidence.
- Days 3–8: completion and checks are recorded below. Day8 values are the final verification run on 13 December 2026.

## Day 3 verification and Day 4 implementation

| Check | Result | Details |
| --- | --- | --- |
| Backend tests | Passed | 35 passed, 0 failed. |
| Frontend tests | Passed | 85 passed across 19 test files. |
| Backend build | Passed | 0 warnings and 0 errors. |
| Frontend production build | Passed | Production bundle generated. |
| Day4 migration | Applied | Existing cart tables retained; lookup indexes and migration-history record added. |

## Day 5 checkout and order management

| Check | Result | Details |
| --- | --- | --- |
| Backend tests | Passed | 41 passed, 0 failed, 0 skipped. |
| Frontend tests | Passed | 90 passed across 21 test files. |
| Builds | Passed | Backend 0 warnings/errors; frontend production build generated. |
| Day5 migration | Applied | Existing order schema aligned; four lookup indexes and history record added. |
| WebApplicationFactory API tests | Passed | Checkout/order cases used EF Core InMemory. |
| Browser E2E at Day5 | NOT VERIFIED | No safe browser/database workflow was used. |

## Day 6 inventory and Admin dashboard

| Check | Result | Details |
| --- | --- | --- |
| Backend tests | Passed | 49 passed, 0 failed, 0 skipped. |
| Frontend tests | Passed | 98 passed across 24 test files. |
| Builds | Passed | Backend 0 warnings/errors; frontend production build generated. |
| Day6 migration at Day6 close | Pending | It was applied in the Day7 follow-up after SQL Server became reachable. See final database verification below. |
| API integration | Passed | Inventory/dashboard API and role cases exercised using WebApplicationFactory/InMemory. |
| Browser E2E | NOT VERIFIED | No isolated safe database/browser environment. |

## Day 7 integration and quality assurance

| Check | Result | Details |
| --- | --- | --- |
| Backend tests | Passed | 51 passed, 0 failed, 0 skipped. |
| Backend coverage | Collected | 1,129/3,340 lines (33.8%); 230/380 branches (60.5%). |
| Frontend tests | Passed | 98 passed across 24 test files. |
| Frontend coverage | NOT VERIFIED | Angular coverage command requires @vitest/coverage-v8 or @vitest/coverage-istanbul; neither is installed. Tests pass without coverage. |
| CORS and exception handling | Passed | Configured origin accepted; untrusted origin denied; safe ProblemDetails response and trace ID tested. |
| Guard behavior | Passed | Invalid session redirects to login; denied Customer access routes to catalogue. |
| Builds | Passed | Backend 0 warnings/errors; Angular production build generated. |

## Day 8 final project verification - 13 December 2026

| Check | Result | Details |
| --- | --- | --- |
| Backend tests | VERIFIED | 51 passed, 0 failed, 0 skipped. Includes WebApplicationFactory integration/security regression coverage. |
| Frontend tests | VERIFIED | 98 passed across 24 files. |
| Backend production build | VERIFIED | dotnet build ECommerceAPI/ECommerceAPI.csproj --configuration Release; 0 warnings and 0 errors. |
| Angular production build | VERIFIED | npm run build; bundle generated successfully. |
| SQL Server connectivity | VERIFIED | Read-only SQL catalog and migration-history queries succeeded. |
| Day4–Day6 migration history | VERIFIED | All three migration IDs are applied; ProductVersion recorded as 10.0.15. |
| Actual Inventory schema | VERIFIED | InventoryId int identity; ProductId int; QuantityChange int; QuantityAfter int; Reason nvarchar(250); AdjustedBy nvarchar(100); AdjustedAt datetime2 with getutcdate() default. FK_Inventory_Products is enabled/trusted. Quantity checks are enabled/trusted. PK and ProductId/AdjustedAt index exist. This matches EF mapping and Day6 migration. |
| Existing relationships/indexes/checks | VERIFIED | Cart, order, address, payment, product and Inventory FKs were enabled/trusted; expected cart/order unique and lookup indexes and checks were present/enabled/trusted. |
| Aggregate row counts | VERIFIED | Products 9, Orders 3, OrderItems 4, Payments 3, Addresses 4, Inventory 0. Business-table counts match the earlier pre-Day6 baseline. No business values were selected or changed. |
| Migration rollback protection | VERIFIED | Day6 Down throws to prevent history/data divergence and preserve audit records. |
| Browser customer/Admin workflows | NOT VERIFIED | No isolated safe browser/API database was available. No checkout or inventory mutation was sent to the configured database. |
| Frontend coverage | NOT VERIFIED | Coverage provider is absent; not installed per scope. |
| SQL concurrency/load test | NOT VERIFIED | Stock update path reviewed; no multi-client SQL load test. |
| Browser console/responsive/accessibility manual QA | NOT VERIFIED | No live browser session was used; component/unit tests and production build passed. |

## Final limitations

- Day1–2 day-specific completion evidence was not available in the supplied progress record; those days are not claimed as verified.
- Live browser end-to-end testing must be performed against an isolated test database with disposable Customer/Admin accounts and products.
- Frontend coverage requires adding a compatible Vitest coverage provider in a separately approved dependency change.
- The SQL Server migration listing emitted an EF tooling/runtime version note in the earlier check (tools 10.0.14 versus runtime/database product version 10.0.15); migrations are applied and catalog verification succeeded.
