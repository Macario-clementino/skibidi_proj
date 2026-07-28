# Skibidi Proj — Event-Driven Customer & Inventory Microservices

A small event-driven microservices system built with ASP.NET Core Web API, Entity Framework Core, and RabbitMQ. Two independent services — **EDA_Customer** and **EDA_Inventory** — own their own data and communicate asynchronously through a RabbitMQ topic exchange instead of calling each other directly.

## Overview

| Service | Responsibility | Database |
|---|---|---|
| `EDA_Customer` | Manages customers and customer orders, keeps a local read copy of products | `CustomerDbContext` (SQL Server) |
| `EDA_Inventory` | Owns product data — creation, updates, and stock levels | `ProductDbContext` (SQL Server) |

Each service is a standalone ASP.NET Core Web API with its own database, repositories, DTOs, and AutoMapper profiles — there is no shared database or synchronous service-to-service HTTP calls. Cross-service consistency is handled entirely through RabbitMQ events.

## Architecture

```
┌────────────────────┐        topic.exchange        ┌─────────────────────┐
│                    │   routing key: inventory.*   │                     │
│    EDA_Customer     │ ───────────────────────────▶ │    EDA_Inventory     │
│  (Customers, local  │   "inventory.customer"       │  (Product catalog,  │
│   product cache)    │ ◀─────────────────────────── │   stock levels)     │
│                    │   routing key: "inventory.   │                     │
│                    │        product"              │                     │
└────────┬───────────┘                               └──────────┬──────────┘
         │                                                       │
         ▼                                                       ▼
   CustomerDbContext                                       ProductDbContext
     (SQL Server)                                            (SQL Server)
```

**Event flow:**
- When `EDA_Customer` records a new customer order (`POST /Customer`), it publishes an `inventory.customer` event containing the product ID and quantity purchased, so `EDA_Inventory` can react to demand.
- When `EDA_Inventory` creates or updates a product (`POST` / `PUT /Product`), it publishes an `inventory.product` event. `EDA_Customer` consumes this event and upserts its local product cache, so customer order validation doesn't require a live call to the Inventory service.

Both services connect to the same RabbitMQ broker and exchange (`topic.exchange`), each publishing and listening on the routing keys relevant to it.

## Tech Stack

- **.NET 10 / ASP.NET Core Web API** — both services
- **Entity Framework Core 10 (SQL Server provider)** — persistence
- **RabbitMQ.Client 7.x** — asynchronous messaging between services
- **AutoMapper** — entity ↔ DTO mapping
- **Swashbuckle (Swagger/OpenAPI)** — API documentation, enabled in Development

## Project Structure

Both services follow the same internal layout:

```
EDA_<Service>/
├── Controllers/     # API endpoints
├── Data/            # DbContext
├── Dto/             # Data transfer objects (API contracts)
├── Model/           # EF Core entities
├── Interface/       # Repository & RabbitMQ contracts
├── Repository/      # Data access (Repository pattern)
├── RabbitMq/        # Publisher/consumer + hosted background service
├── Helper/          # AutoMapper profiles and shared helpers
└── Program.cs       # DI setup, middleware pipeline
```

Controllers depend only on repository and messaging interfaces (`ICustomerRepository`, `IProductRepository`, `IRabbitMqUtil`), keeping business logic out of the HTTP layer and behind interfaces for testability.

## API Endpoints

**EDA_Customer**

| Method | Route | Description |
|---|---|---|
| `GET` | `/customers` | List all customers |
| `GET` | `/Customer/{id}` | Get a single customer by ID |
| `GET` | `/products` | List the locally cached products |
| `POST` | `/Customer` | Create a customer order; validates the product exists and publishes an `inventory.customer` event |

**EDA_Inventory**

| Method | Route | Description |
|---|---|---|
| `GET` | `/Product` | List all products |
| `GET` | `/Product/{name}` | Get a single product by name |
| `POST` | `/Product` | Create a new product; publishes an `inventory.product` event |
| `PUT` | `/Product` | Update an existing product; publishes an `inventory.product` event |

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB, Express, or a full instance)
- RabbitMQ running locally (default `localhost`, `guest`/`guest`), e.g. via Docker:
  ```bash
  docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management
  ```

### Configuration

Each service reads its SQL Server connection string from `appsettings.json` / `appsettings.Development.json` under `ConnectionStrings:DefaultConnection`. Update both services' connection strings to point at your SQL Server instance before running.

RabbitMQ connection details are currently hardcoded to `localhost` / `guest` / `guest` in each service's `RabbitMqUtil` — update these if your broker runs elsewhere.

### Running the services

Each service creates its database automatically (`EnsureCreated`) on startup in the Development environment. Run each API from its own project folder:

```bash
# Terminal 1
cd EDA_Customer/EDA_Customer
dotnet run

# Terminal 2
cd EDA_Inventory
dotnet run
```

With RabbitMQ running and both services started, Swagger UI is available for each at `/swagger` in Development, where you can exercise the endpoints directly.

## Notes

- Product creation/updates and customer orders are the two points where cross-service state is synchronized — everything else is served from each service's own database.
- Because messaging is asynchronous, there's a brief propagation delay between an inventory change and its effect being visible in the customer service's product cache (and vice versa).
