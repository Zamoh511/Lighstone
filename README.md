# Orders & Inventory Service (ASP.NET Core 8 + SQL Server)

This branch contains a production-minded implementation for the take-home assignment.

Quick start (local):
- Requirements: .NET 8 SDK, Docker (for SQL Server)
- Start SQL Server:
  docker compose up -d
- Configure connection string if needed in src/OrdersInventory.Api/appsettings.json (DefaultConnection)
- Run the API:
  cd src/OrdersInventory.Api
  dotnet run

The API will apply EF Core migrations on startup (Database.Migrate) and seed two products.

Endpoints:
- POST /api/products
  Body: { "sku":"SKU-001", "name":"Wireless Mouse", "price":24.99, "initialStock":50 }
- PATCH /api/products/{sku}/stock
  Body: { "delta": -1 }
- POST /api/orders
  Body: { "externalOrderId":"ext-10001", "placedAt":"2025-05-15T12:34:56Z", "items": [{ "sku":"SKU-001", "qty":2, "unitPrice":24.99 }] }
- GET /api/sales?start=2025-05-01&end=2025-05-07
- GET /health or /health/readiness

Notes:
- Idempotency handled by unique constraint on Orders.ExternalOrderId. Duplicate submissions are detected and returned as duplicate.
- Oversell prevention: conditional SQL UPDATE decrements stock only when available >= qty. The whole order is processed in a single DB transaction.
- Logging: Serilog configured to log to console. Logs contain order submission attempts and outcomes.
