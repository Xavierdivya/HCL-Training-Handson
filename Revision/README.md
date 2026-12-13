# HCL E-Commerce Revision

A full-stack training e-commerce application with JWT-based roles, a searchable catalogue, customer carts, transactional checkout, simulated payments, order management, inventory audit history, and an Admin dashboard.

## Features

- Customer registration and login with hashed passwords and JWT authentication.
- Customer/Admin authorization boundaries.
- Active product/category catalogue with search, filters, sorting and pagination.
- Customer-specific cart with quantity and stock validation.
- Checkout with server-side prices, stock reservation, transaction handling and simulated payment.
- Customer order history/details/cancellation; Admin order status management.
- Admin product, category and customer management.
- Admin inventory adjustments with audit history and dashboard aggregates.
- Angular standalone UI with Reactive Forms, RxJS streams, route guards, async pipe and Signals.

## Technology stack

- ASP.NET Core Web API targeting .NET 10 and EF Core SQL Server.
- SQL Server database.
- Angular standalone application, Angular Router, Reactive Forms, HttpClient, RxJS and Vitest.
- xUnit, Moq, WebApplicationFactory and EF Core InMemory for backend tests.

## Architecture

The Angular client calls the ASP.NET Core API. The auth interceptor attaches bearer tokens. API controllers enforce role policies and call services/EF Core. EF Core connects to SQL Server. Cart and checkout are Customer workflows; inventory and dashboard are Admin workflows.

Database entities include Users, Customers, Categories, Products, Carts, CartItems, Addresses, Orders, OrderItems, Payments and Inventory. Categories own Products; Customers relate to carts, addresses and orders; carts contain product lines; orders contain product snapshot lines and one payment; Inventory records reference Products. User and Customer rows are associated by normalized email during authentication rather than by a database foreign key. Products.StockQuantity is the canonical stock value.

## API modules

- Authentication: POST /api/auth/register and POST /api/auth/login.
- Catalogue for Customer/Admin: GET /api/catalog/products and GET /api/catalog/categories. Product search query fields are q, categoryId, minPrice, maxPrice, sort, page and pageSize.
- Admin management: /api/products, /api/categories and /api/customers CRUD routes.
- Customer cart: GET /api/cart; POST /api/cart/items; PUT /api/cart/items/{productId}; DELETE /api/cart/items/{productId}.
- Orders: POST /api/orders/checkout; GET /api/orders; GET /api/orders/{id}; POST /api/orders/{id}/cancel; PATCH /api/orders/{id}/status (Admin-only status change).
- Admin inventory: GET /api/inventory; GET /api/inventory/{productId}/history; POST /api/inventory/{productId}/adjustments.
- Admin dashboard: GET /api/dashboard/summary and GET /api/dashboard/sales-by-category.

Swagger UI is enabled in the Development environment at /swagger.

## Prerequisites

- .NET SDK capable of building the net10.0 project.
- SQL Server with the existing application tables/schema expected by this revision.
- Node.js and npm compatible with the Angular project. The package manifest declares npm 11.12.1.
- Git (if cloning or submitting changes).

## Setup and configuration

From the repository revision directory:

    cd D:\HCL\Revision

Configure secrets locally with .NET User Secrets or environment variables. Do not commit credentials or put real secrets in tracked settings files. For User Secrets:

    dotnet user-secrets init --project ECommerceAPI/ECommerceAPI.csproj
    dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<SQL Server connection string>" --project ECommerceAPI/ECommerceAPI.csproj
    dotnet user-secrets set "Jwt:Key" "<base64 key decoding to at least 32 random bytes>" --project ECommerceAPI/ECommerceAPI.csproj
    dotnet user-secrets set "Jwt:Issuer" "<issuer>" --project ECommerceAPI/ECommerceAPI.csproj
    dotnet user-secrets set "Jwt:Audience" "<audience>" --project ECommerceAPI/ECommerceAPI.csproj

Equivalent environment variable names include ConnectionStrings__DefaultConnection, Jwt__Key, Jwt__Issuer and Jwt__Audience. The API requires the JWT settings at startup. AdminSeed:Email, AdminSeed:Password and optionally AdminSeed:Name can be configured to create the initial Admin only when explicitly desired. No demo credentials are included.

### Database safety and migrations

This revision aligns with the existing course database schema; it does not provide a verified clean-database baseline migration. The configured SQL Server currently has these migrations applied:

- 20261212155257_Day4CartSchemaAlignment
- 20261212162046_Day5OrdersSchemaAlignment
- 20261213104726_Day6InventoryAudit

Before applying migrations to another database, inspect its schema and records and confirm compatibility. Do not use an existing business database as a test database. Install the dotnet-ef CLI compatible with EF Core 10.0.15 to inspect or apply migrations. The final verification environment had CLI 10.0.14 and reported that it was older than the EF runtime. To inspect migration status:

    dotnet ef migrations list --project ECommerceAPI/ECommerceAPI.csproj --startup-project ECommerceAPI/ECommerceAPI.csproj

Only after reviewing the target schema and taking the appropriate backup, apply migrations with:

    dotnet ef database update --project ECommerceAPI/ECommerceAPI.csproj --startup-project ECommerceAPI/ECommerceAPI.csproj

The Day6 Inventory migration is additive and guarded. Its Down operation deliberately throws so an EF rollback cannot remove migration history while leaving Inventory audit data. Do not attempt rollback without a separate data-preserving migration plan.

## Run the backend

The verified HTTP launch profile uses port 5259:

    dotnet run --project ECommerceAPI/ECommerceAPI.csproj --launch-profile http

The Angular development client is configured to call http://localhost:5259. Development Swagger UI is available at http://localhost:5259/swagger.

## Run the frontend

In another terminal:

    cd D:\HCL\Revision\ecommerce-ui
    npm ci
    npm start

The development server uses Angular CLI defaults (http://localhost:4200), which is the origin allowed by the API CORS policy.

## Run tests and builds

From D:\HCL\Revision:

    dotnet test ECommerceAPI.Tests/ECommerceAPI.Tests.csproj
    dotnet build ECommerceAPI/ECommerceAPI.csproj --configuration Release

From D:\HCL\Revision\ecommerce-ui:

    npm run test -- --watch=false
    npm run build

Day8 verification: backend 51 passed; frontend 98 passed across 24 files; both builds passed. Angular coverage collection is not configured because a supported Vitest coverage provider is not installed. Backend coverage collected on Day7 was 33.8% lines and 60.5% branches.

## Frontend routes

- /register and /login
- /catalogue and /cart
- /checkout, /order-confirmation/:id
- /orders and /orders/:id
- Admin: /products, /categories, /customers, /inventory and /dashboard

## Manual end-to-end checklist

Run only against an isolated disposable test database and test accounts:

Customer:
1. Register a test Customer and log in.
2. Browse catalogue; search, filter, sort and paginate.
3. Add products, change quantities, and remove cart lines.
4. Complete checkout with test address/payment selection.
5. Confirm payment result, stock update, order details and order history.

Admin:
1. Log in with an explicitly configured test Admin.
2. Create/update categories and products.
3. Adjust stock and verify its audit history.
4. Check dashboard aggregates and that catalogue stock reflects the adjustment.

Verify role denials and that a Customer cannot access another Customer's cart/order or Admin pages. Do not run these workflows against the configured business database.

## Known limitations

- Browser customer/Admin end-to-end, responsive/accessibility manual review and browser console checks were not performed because no isolated safe database/browser environment was available.
- Frontend coverage requires a supported Vitest coverage provider; none was installed for this finalization.
- SQL multi-client stock contention/load behavior was reviewed in code but not stress-tested.
- Day1–2 day-specific status is not verified by the available progress evidence.
- Payment processing is a simulation, not a real payment gateway.
