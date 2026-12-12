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
  API[ASP.NET Core API]
  EF[EF Core DbContext]
  SQL[(SQL Server)]
  Browser --> Auth
  Browser --> Catalog
  Browser --> CartState
  Auth --> API
  Catalog --> API
  CartState --> API
  API --> EF --> SQL
```

## Roles and routes

- Customer and Admin can read active catalogue products and categories through `GET /api/catalog/products` and `GET /api/catalog/categories`.
- Product/category management endpoints remain Admin-only.
- Customer listing and CRUD endpoints are Admin-only.
- Cart endpoints require the Customer role and resolve the matching `Customers` profile using the email claim in the validated JWT. A caller cannot provide another customer's ID.
- Angular customer routes include `/catalogue` and `/cart`. Admin management routes include `/products`, `/categories` and `/customers`.

## Day 4 API behavior

- Catalogue search accepts `q`, `categoryId`, `minPrice`, `maxPrice`, `sort`, `page` and `pageSize`. It returns page metadata and active products only.
- Cart endpoints are `GET /api/cart`, `POST /api/cart/items`, `PUT /api/cart/items/{productId}` and `DELETE /api/cart/items/{productId}`.
- Adding an existing product increments its line quantity. Adds and updates that exceed current stock return `409 Conflict`.
- Cart responses calculate totals from the current product price. Checkout and price snapshots are Day 5 work.
- Angular catalogue query streams use `debounceTime`, `combineLatest`, `switchMap`, `shareReplay` and the `async` pipe. `CartService` publishes cart changes through a `BehaviorSubject`.

## Existing database and migration strategy

The repository had no EF migration history or model snapshot. Inspection of the configured SQL Server showed that `Carts` and `CartItems` already existed and that carts belong to `Customers` through `CustomerId`. Existing item rows have a unique `(CartId, ProductId)` index. The implementation preserves this schema and maps EF entities to it; it does not replace the tables or alter their rows.

New auth registrations create a matching Customer profile when one does not already exist, allowing the current email claim to resolve to the existing cart ownership key. Existing Customer rows are left intact. Migration `20261212155257_Day4CartSchemaAlignment` checks the existing columns, adds a customer lookup index and a product lookup index, and records the migration. It was applied successfully to the configured SQL Server.

## Configuration

The API reads its SQL Server and JWT settings from configuration. Values were not copied into this document. The Angular API URL remains configured in the existing service pattern at `http://localhost:5259`.
