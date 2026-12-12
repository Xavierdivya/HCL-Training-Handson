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

## Scope and limits

- API behavior was exercised through WebApplicationFactory with an in-memory database. The configured SQL Server migration was separately applied and verified; the browser was not run against the live API as a manual end-to-end session.
- Day 5 checkout/order workflows and later days remain pending.
