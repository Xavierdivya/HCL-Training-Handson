# Project Architecture

## Application layout

- `ECommerceAPI`: ASP.NET Core Web API, EF Core SQL Server context, controllers, services, repositories, DTOs and migrations.
- `ECommerceAPI.Tests`: xUnit, Moq and WebApplicationFactory tests. API integration tests use EF Core InMemory so they do not write application rows to the configured database.
- `ecommerce-ui`: standalone Angular application using Router, Reactive Forms, HttpClient, RxJS and Vitest.

```mermaid
flowchart LR
  Browser[Angular standalone UI]
  Auth[JWT auth service]
  Catalog[Catalogue service]
  CartState[Cart service / BehaviorSubject]
  Orders[Order service]
  AdminState[Admin dashboard / inventory signals]
  API[ASP.NET Core API]
  EF[EF Core DbContext]
  SQL[(SQL Server)]
  Browser --> Auth
  Browser --> Catalog
  Browser --> CartState
  Auth --> API
  Catalog --> API
  CartState --> API
  Orders --> API
  AdminState --> API
  API --> EF --> SQL
```

## Roles and routes

- Customer and Admin can read active catalogue products and categories through `GET /api/catalog/products` and `GET /api/catalog/categories`.
- Product/category management endpoints remain Admin-only.
- Customer listing and CRUD endpoints are Admin-only.
- Cart endpoints require the Customer role and resolve the matching `Customers` profile using the email claim in the validated JWT. A caller cannot provide another customer's ID.
- Angular customer routes include `/catalogue` and `/cart`. Admin management routes include `/products`, `/categories` and `/customers`.
- Checkout, order history, order detail and confirmation routes are customer-protected. Order APIs scope customer reads and cancellation to the authenticated profile; Admin can review all orders and manage statuses.

## Day 4 API behavior

- Catalogue search accepts `q`, `categoryId`, `minPrice`, `maxPrice`, `sort`, `page` and `pageSize`. It returns page metadata and active products only.
- Cart endpoints are `GET /api/cart`, `POST /api/cart/items`, `PUT /api/cart/items/{productId}` and `DELETE /api/cart/items/{productId}`.
- Adding an existing product increments its line quantity. Adds and updates that exceed current stock return `409 Conflict`.
- Cart responses calculate totals from the current product price. Checkout and price snapshots are Day 5 work.
- Angular catalogue query streams use `debounceTime`, `combineLatest`, `switchMap`, `shareReplay` and the `async` pipe. `CartService` publishes cart changes through a `BehaviorSubject`.

## Day 5 checkout and order behavior

- `POST /api/orders/checkout` accepts a shipping address and payment method. Product IDs, quantities, prices and totals are resolved or calculated by the server from the authenticated customer's cart and active product records.
- Checkout creates an Address, Order, OrderItems and Payment record. For relational providers it reserves stock with a conditional database update inside a transaction, simulates payment, clears the cart only after payment success, and commits. A failed simulated payment rolls back the transaction and preserves the cart. The InMemory test provider uses compensating cleanup because it does not support relational transactions.
- Customers can list and view only their own orders; an attempt to read another customer's order returns Not Found. Customers can cancel eligible pending orders, restoring stock and recording a refund status. Admins can manage permitted order status transitions.
- Angular uses reactive form groups and controls, a dynamic address-line `FormArray`, built-in and custom validation, RxJS HTTP observables, and async-pipe rendering for cart/order data.

## Day 6 inventory and dashboard behavior

- `Products.StockQuantity` remains the canonical available stock used by catalogue, cart and checkout. `Inventory` is an append-only adjustment history table with product FK, signed quantity change, resulting quantity, reason, Admin identity and UTC timestamp; it does not duplicate current stock or backfill existing product records.
- Admin-only endpoints are `GET /api/inventory`, `GET /api/inventory/{productId}/history`, `POST /api/inventory/{productId}/adjustments`, `GET /api/dashboard/summary` and `GET /api/dashboard/sales-by-category`.
- Adjustments reject zero, excessive, negative-result and integer-overflow changes. Relational providers use a conditional atomic stock update and transactionally insert the matching audit record. Product edits cannot bypass the adjustment endpoint, and repository updates save only tracked changed properties so stale product forms do not overwrite concurrent stock updates.
- Dashboard summary uses database aggregates for products, stock, customers, orders and successful payments. Sales are grouped by category using order-item price snapshots and successful payments. Catalogue reads naturally return updated stock from the canonical Products row.
- The Angular Admin routes use a shared Signals store, `computed` low-stock/chart state, an `effect` that persists the threshold in browser session storage, and OnPush change detection.

## Existing database and migration strategy

The repository initially had no EF migration history or model snapshot. Inspection of the configured SQL Server showed that `Carts` and `CartItems` already existed and that carts belong to `Customers` through `CustomerId`. Existing item rows have a unique `(CartId, ProductId)` index. Orders, OrderItems, Payments and Addresses also existed with their primary foreign keys, check constraints and unique indexes. The implementation preserves these tables and maps EF entities to them; it does not recreate them or alter their business rows.

New auth registrations create a matching Customer profile when one does not already exist, allowing the current email claim to resolve to the existing cart ownership key. Existing Customer rows are left intact. Migration `20261212155257_Day4CartSchemaAlignment` checks the existing columns, adds a customer lookup index and a product lookup index, and records the migration. It was applied successfully to the configured SQL Server.

Migration `20261212162046_Day5OrdersSchemaAlignment` validates the existing order tables, relationships, constraints and indexes, adds lookup indexes for address/customer/order-item product relationships, and records the migration. It was applied successfully. Existing records were preserved. The configured SQL Server could not be reconnected to for a final metadata/count query after migration; the EF migration command itself reported success.

Migration `20261213104726_Day6InventoryAudit` adds the adjustment history table and its product FK, checks and history index. Its SQL first aborts if `dbo.Inventory` already exists, so an unknown existing table is never replaced. The SQL Server host could not be located from this environment, so the current Inventory schema was not confirmed and this migration was not applied. It must be inspected before applying; the migration does not update, delete or drop existing business rows.

## Configuration

The API reads its SQL Server and JWT settings from configuration. Values were not copied into this document. The Angular API URL remains configured in the existing service pattern at `http://localhost:5259`.

## Day 7 quality and security behavior

- `ApiExceptionHandler` catches unhandled API exceptions, logs method/path/trace ID with the exception, and returns generic RFC-style ProblemDetails with a trace ID. Internal exception details are not returned to callers.
- CORS permits the configured Angular development origin (`http://localhost:4200`) with API headers and methods. Regression integration tests verify that configured origins receive CORS headers and an untrusted origin does not.
- JWT validation requires issuer, audience, signing key and expiration; the decoded signing key must be at least 256 bits. Authentication middleware precedes authorization middleware, and API role attributes enforce customer/admin boundaries.
- Angular authentication/role guards return UrlTrees for redirects. Customer users denied Admin routes return to `/catalogue`; invalid or unknown-role sessions return to `/login`.
- Inventory changes use a conditional atomic update to `Products.StockQuantity` within a transaction and append the corresponding `Inventory` audit row. This preserves stock consistency under concurrent adjustments; a live SQL contention/load test was not run.
- The Day 6 migration rollback is explicitly blocked to retain the Inventory audit table, rows, and matching migration-history record. Migration application is additive and does not recreate existing business tables.

## Day 7 verification limits

The configured database migration history was queried read-only and reports the Day 4, Day 5 and Day 6 migration IDs. Browser end-to-end checkout/admin workflows were not run because the configured database is not an isolated test database. Frontend coverage instrumentation is not configured: install a supported Vitest coverage provider before collecting Angular coverage. Backend coverage from the Day 7 test run is 33.8% lines and 60.5% branches.
