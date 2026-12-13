# Project Architecture

## Technology and application layout

- Backend: ASP.NET Core Web API targeting net10.0, EF Core SQL Server provider, dependency-injected controllers/services, JWT bearer authentication and Swagger.
- Backend tests: xUnit, Moq, WebApplicationFactory and EF Core InMemory for isolated API integration tests.
- Frontend: standalone Angular application, Angular Router, Reactive Forms, HttpClient, RxJS 7 and Vitest.
- Frontend development URL: http://localhost:4200. The current Angular services use API base URL http://localhost:5259.
- Backend launch profile: http, http://localhost:5259. Swagger UI is enabled in Development.

## Architecture overview

The Angular application calls the ASP.NET Core API over HTTP. A functional authentication interceptor attaches the JWT to authorized requests. The API validates JWT signature, issuer, audience and lifetime, then applies endpoint role policies. Controllers delegate business workflows to services and EF Core accesses SQL Server.

### Authentication and authorization

- POST /api/auth/register and POST /api/auth/login are the public registration/login endpoints.
- Passwords are stored as hashes through ASP.NET Core PasswordHasher; raw passwords are not persisted.
- Signed JWTs contain identity, email and role claims. Startup requires issuer, audience and a base64 signing key that decodes to at least 32 bytes.
- Customers and Admins can read active catalogue products/categories. Product, category and customer management routes are Admin-only.
- Cart and checkout require Customer. Customer order reads/cancellation are scoped to the authenticated email/profile; Admin can view orders and update order status.
- Inventory and dashboard endpoints are Admin-only.
- Angular routes include auth/role guards. Invalid sessions return to login; a Customer denied an Admin route returns to the catalogue.

## Database tables and relationships

- Users stores login identity, password hash, active state and role. Customer registration also creates/resolves a Customers profile by normalized email; there is no database FK between Users and Customers.
- Categories has a one-to-many relationship with Products.
- Customers relates to Carts, Addresses and Orders by CustomerId.
- Carts has CartItems; each CartItem references one Product. A unique CartId/ProductId index prevents duplicate cart lines.
- Orders references a Customer and shipping Address. OrderItems references an Order and Product and stores the unit-price snapshot.
- Payments has a unique OrderId relationship to Orders.
- Inventory is append-only stock-adjustment audit history referencing Products. Products.StockQuantity remains the canonical available stock.
- Foreign keys are configured to restrict deletes for transactional/business records.

## API modules

| Module | Routes | Access |
| --- | --- | --- |
| Authentication | POST /api/auth/register, POST /api/auth/login | Public |
| Catalogue | GET /api/catalog/products, GET /api/catalog/categories | Customer or Admin |
| Product management | GET/GET by ID/POST/PUT/DELETE /api/products | Admin |
| Category management | GET/GET by ID/POST/PUT/DELETE /api/categories | Admin |
| Customer management | GET/GET by ID/POST/PUT/DELETE /api/customers | Admin |
| Cart | GET /api/cart; POST /api/cart/items; PUT or DELETE /api/cart/items/{productId} | Customer |
| Orders | POST /api/orders/checkout; GET /api/orders; GET /api/orders/{id}; POST /api/orders/{id}/cancel; PATCH /api/orders/{id}/status | Customer/Admin, with checkout Customer-only and status update Admin-only |
| Inventory | GET /api/inventory; GET /api/inventory/{productId}/history; POST /api/inventory/{productId}/adjustments | Admin |
| Dashboard | GET /api/dashboard/summary; GET /api/dashboard/sales-by-category | Admin |

Catalogue search supports q, categoryId, minPrice, maxPrice, sort, page and pageSize. Page size is capped at 100. Supported sort keys include name/nameasc, namedesc, price/priceasc and pricedesc.

## Frontend routes and workflows

- /register and /login: account registration and login.
- /catalogue: active catalogue, product search, category/price filters, sorting and pagination.
- /cart: customer cart operations.
- /checkout and /order-confirmation/:id: validated checkout and payment result flow.
- /orders and /orders/:id: order history and detail.
- /products, /categories, /customers: Admin management.
- /inventory and /dashboard: Admin stock/audit and aggregate views.
- RxJS streams, Subjects/BehaviorSubjects, operators and async pipe support catalogue/cart flows. Angular Signals, computed state and effects support Admin dashboard/inventory views.

## Cart, checkout, orders and payment

Cart ownership is resolved from the authenticated customer profile. Duplicate product additions update the existing line; stock is checked against the product record. Checkout reads trusted product prices and stock from the database, reserves stock transactionally, creates order/address/items/payment records, then commits after simulated payment succeeds. Failed payment rolls back relational-provider work and leaves the cart available. Payment is simulated; this project does not integrate a payment gateway.

## Inventory and dashboard

Inventory adjustments validate quantities and resulting stock. On relational providers, an atomic conditional update changes Products.StockQuantity in a transaction paired with an Inventory audit row. Dashboard summaries use LINQ/database aggregates and category sales grouping. The multi-client SQL contention path has not been load-tested.

## Migration and configured database status

Applied EF migrations, verified in SQL Server migration history:

- 20261212155257_Day4CartSchemaAlignment
- 20261212162046_Day5OrdersSchemaAlignment
- 20261213104726_Day6InventoryAudit

The existing Cart, CartItem, Order, OrderItem, Payment and Address tables were retained. Read-only catalog checks found the required foreign keys enabled/trusted, expected unique/lookup indexes, and enabled/trusted business checks. Inventory columns, identity/default, Product FK, checks and history index match the EF model and Day6 migration. Aggregate counts were Products 9, Orders 3, OrderItems 4, Payments 3, Addresses 4; Inventory had 0 rows. Counts match the earlier baseline. No business values were selected or changed.

The Day6 migration is guarded against an unexpected pre-existing Inventory table. Its Down migration explicitly throws so a rollback cannot remove the migration-history record while leaving audit data behind. Do not attempt rollback without a separate data-preserving migration plan.

## Quality verification and limits

Day8 final run: 51/51 backend tests passed; 98/98 frontend tests passed; backend build succeeded with zero warnings/errors; Angular production build succeeded. Backend coverage collected on Day7 was 33.8% line and 60.5% branch. Frontend coverage instrumentation is unavailable because no supported Vitest provider is installed. Browser customer/Admin workflows and SQL stock contention tests are NOT VERIFIED because no isolated safe test environment was available.
