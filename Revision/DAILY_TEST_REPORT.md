# Daily Test Report

## Day 3 verification and Day 4 implementation — 12 December 2026

| Check | Result | Details |
| --- | --- | --- |
| Backend tests | Passed | 35 passed, 0 failed, including auth, role, email/profile boundary, catalogue, cart stock, duplicate add, cart isolation and CRUD authorization integration cases. |
| Frontend tests | Passed | 85 passed across 19 test files, including auth, route/navigation, catalogue/cart component and HTTP service cases. |
| Backend build | Passed | `dotnet build ECommerceAPI/ECommerceAPI.csproj --no-restore`; 0 warnings, 0 errors. |
| Frontend build | Passed | `npm run build`; production bundle generated. |
| Migration generation | Passed | EF model snapshot generated against the verified existing cart schema. EF tooling 10.0.14 noted that runtime is 10.0.15. |
| Migration SQL review | Passed | Reviewed SQL creates no replacement cart tables and does not update/drop existing business rows. |
| Database migration | Passed | Applied `20261212155257_Day4CartSchemaAlignment`; only two lookup indexes and an EF history record were added. |
| Git whitespace check | Passed | `git diff --check` reported no whitespace errors before documentation updates. |

## Test history during implementation

- Initial catalogue search integration test exposed a case-sensitive in-memory search discrepancy; search was made case-insensitive and the final backend suite passed.
- Frontend checks caught stale login/navigation expectations, a reactive-form type error, and missing router test providers. These were corrected; the final frontend suite passed.
- No failures remain in the final test/build results.
- Registration email validation is capped at the existing 100-character Customer schema limit, preventing accounts that cannot resolve to a cart profile.

## Day 5 checkout and order management - 12 December 2026

| Check | Result | Details |
| --- | --- | --- |
| Backend tests | Passed | 41 passed, 0 failed, 0 skipped. Covers checkout, trusted price calculation, stock validation, payment success/failure, rollback behavior in the test provider, cancellation/refund/restock, order ownership and role authorization. |
| Frontend tests | Passed | 90 passed across 21 test files, including checkout validation/component behavior and order service HTTP handling. |
| Backend build | Passed | `dotnet build ECommerceAPI/ECommerceAPI.csproj --no-restore`; 0 warnings, 0 errors. |
| Frontend production build | Passed | `npm run build`; production bundle generated. |
| Database migration | Applied | `20261212162046_Day5OrdersSchemaAlignment` validated existing order schema and added four lookup indexes plus migration history. Existing business rows were preserved. |
| API integration | Passed | Checkout and order API cases exercised using WebApplicationFactory and EF Core InMemory. |
| Browser end-to-end | Not run | No supported browser automation session was available. The test workflow avoided submitting a live checkout against the configured database. |
| Final SQL metadata query | Not verified | A reconnect attempt after migration timed out; migration application itself reported success. No business values were selected. |

## Scope and limits

- API behavior was exercised through WebApplicationFactory with an in-memory database. The SQL Server migration command reported success. A follow-up metadata query could not reconnect, and the browser was not run against the live API as a manual end-to-end session.
- Day 6 implementation and code verification are complete; applying its migration and confirming the existing Inventory schema remain pending SQL Server access. Day 7 and later days remain pending.

## Day 6 inventory and Admin dashboard - 13 December 2026

| Check | Result | Details |
| --- | --- | --- |
| Backend tests | Passed | 49 passed, 0 failed, 0 skipped. Includes stock adjustment boundaries and audit consistency, Admin authorization, dashboard aggregates, payment revenue and catalogue stock reflection. |
| Frontend tests | Passed | 98 passed across 24 test files, including Signals/effect state, dashboard display, inventory validation and HTTP error handling. |
| Backend build | Passed | `dotnet build ECommerceAPI/ECommerceAPI.csproj --no-restore`; 0 warnings, 0 errors. |
| Frontend production build | Passed | `npm run build`; production bundle generated. |
| API integration | Passed | Admin/customer inventory and dashboard access plus stock reflection verified with WebApplicationFactory and EF Core InMemory. |
| Migration generation and SQL review | Passed | `20261213104726_Day6InventoryAudit` is additive and guarded: it aborts if `dbo.Inventory` already exists; reviewed SQL contains no UPDATE, DELETE or DROP statements. |
| Configured database schema/application | Blocked | Schema-only connection failed because the SQL Server instance could not be located. Existing Inventory columns/relationships are unverified and the migration was not applied. No configured database rows were modified. |
| Browser verification | Not run | No safe browser/API test database or supported browser automation session was available. |

## Follow-up verification

- Day 5 browser checkout and final SQL metadata checks remain pending; the Day 5 migration command reported success, but the post-migration metadata reconnect timed out.
- Day 6 migration application and database schema verification require SQL Server access. Do not start Day 7 until the user approves it.
