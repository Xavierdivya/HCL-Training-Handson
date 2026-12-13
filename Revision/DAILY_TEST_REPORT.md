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

## Day 7 full integration and quality assurance - 13 December 2026

| Check | Result | Details |
| --- | --- | --- |
| Backend tests | Passed | 51 passed, 0 failed, 0 skipped. Includes existing auth, catalogue/cart, checkout/orders, inventory/dashboard integration coverage plus CORS and safe global exception response cases. |
| Backend coverage | Collected | Cobertura: 1,129/3,340 lines (33.8%) and 230/380 branches (60.5%). |
| Frontend tests | Passed | 98 passed across 24 test files, including auth and role guard redirect behavior. |
| Frontend coverage | Not collected | `ng test --coverage` stopped because neither `@vitest/coverage-v8` nor `@vitest/coverage-istanbul` is installed. The frontend tests themselves pass without coverage. |
| Backend build | Passed | `dotnet build ECommerceAPI/ECommerceAPI.csproj --no-restore`; 0 warnings and 0 errors. |
| Frontend production build | Passed | `npm run build`; production bundle generated successfully. |
| SQL Server connectivity | Passed | Read-only `dotnet ef migrations list` reached SQL Server and queried migration history. EF tools 10.0.14 emitted a version warning against runtime 10.0.15. |
| Migration history | Passed | Day 4 `20261212155257_Day4CartSchemaAlignment`, Day 5 `20261212162046_Day5OrdersSchemaAlignment`, and Day 6 `20261213104726_Day6InventoryAudit` are recorded as applied. |
| Inventory migration | Applied | Guarded additive Day 6 migration ran successfully. Its `Down` path explicitly throws to block rollback and keep audit data aligned with migration history. Independent post-migration schema/row-count catalog comparison was not completed. |
| CORS and exception behavior | Passed | Tests validate configured Angular origin, untrusted origin rejection, generic 500 ProblemDetails, trace ID, and absence of exception internals in the response. |
| Frontend guard security | Passed | Invalid sessions return to login; Customer role denial returns to catalogue rather than Admin-only customer management. |
| Browser end-to-end | Not run | No isolated safe SQL test database was available. No persistent checkout/order or inventory business data was created/changed for testing. |
| Stock concurrency | Code reviewed | Atomic conditional SQL update and transaction/audit pairing reviewed; multi-client SQL contention test not run. |
| Git whitespace review | Passed | `git diff --check` reported no whitespace errors. |

### Day 5 and Day 6 follow-up status

- Day 5 migration application is confirmed by live migration history. Browser checkout and independent post-migration row-count comparison remain unverified.
- Day 6 migration application is confirmed by live migration history. The migration was reviewed as additive and applied after the earlier schema inspection found no Inventory table. A separate post-apply schema catalog and record-count comparison remains unverified.

### Remaining quality limits

- Frontend coverage needs a supported Vitest coverage provider.
- Browser customer/admin end-to-end flows were not exercised against a safe isolated test database.
- API behavior is verified by WebApplicationFactory tests; SQL Server connectivity/history was verified read-only, but no live business workflow was run.
