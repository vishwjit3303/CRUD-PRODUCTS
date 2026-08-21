# ProductCatalog API

A production-quality RESTful Web API solution in .NET / C# for managing **Products** and their **Items**, built following **Clean Architecture** principles.

---

## 🏗️ Solution Structure

```text
ProductCatalog/
├── src/
│   ├── ProductCatalog.API/              # Controllers, Middleware, Filters, Program.cs, Configuration
│   ├── ProductCatalog.Application/      # DTOs, Interfaces, AutoMapper Profiles, Services, FluentValidation
│   ├── ProductCatalog.Domain/           # Entities (Product, Item, User), Exceptions (NotFound, BadRequest, etc.)
│   └── ProductCatalog.Infrastructure/   # ApplicationDbContext, EF Core Repositories, Unit of Work, TokenService
├── tests/
│   ├── ProductCatalog.API.Tests/        # Integration tests using WebApplicationFactory + SQLite
│   ├── ProductCatalog.Application.Tests/ # Unit tests with xUnit + Moq + FluentAssertions
│   └── ProductCatalog.Infrastructure.Tests/ # Repository tests with SQLite in-memory
├── Dockerfile                           # Multi-stage Docker build for API
├── docker-compose.yml                   # API + SQL Server 2022 container setup
└── README.md                            # Complete setup and usage documentation
```

---

## 🛠️ Prerequisites

- **.NET SDK** (.NET 8 or .NET 10 SDK)
- **Docker Desktop** (optional, for running with containers)
- **SQL Server / LocalDB** (for native execution without Docker)

---

## 🚀 Quick Start & Setup

### Option 1: Running with Docker Compose (Recommended)

1. Clone or navigate to the solution directory:
   ```bash
   cd ProductCatalog
   ```

2. Start the API and SQL Server containers:
   ```bash
   docker compose up --build
   ```

3. Access the application:
   - **Swagger UI**: [http://localhost:5050/swagger](http://localhost:5050/swagger)
   - **API Base URL**: `http://localhost:5050/api/v1`

---

### Option 2: Running Natively

1. Ensure SQL Server is running (or update connection string in `appsettings.Development.json`).

2. Apply EF Core Migrations to initialize database:
   ```bash
   dotnet ef database update --project src/ProductCatalog.Infrastructure/ProductCatalog.Infrastructure.csproj --startup-project src/ProductCatalog.API/ProductCatalog.API.csproj
   ```

3. Run the Web API:
   ```bash
   dotnet run --project src/ProductCatalog.API/ProductCatalog.API.csproj
   ```

4. Open Swagger UI: [https://localhost:7001/swagger](https://localhost:7001/swagger), [http://localhost:5050/swagger](http://localhost:5050/swagger).

---

## 🔐 Authentication Flow

The API uses **JWT Bearer Authentication** with **Refresh Token Rotation**.

### Seeded Test User
The database is pre-seeded with a default test user:
- **Username**: `admin`
- **Password**: `P@ssw0rd123`

### Step-by-Step Auth Workflow:

1. **Obtain Tokens**: Send a POST request to `/api/v1/auth/login`
   ```json
   POST /api/v1/auth/login
   {
     "username": "admin",
     "password": "P@ssw0rd123"
   }
   ```
   **Response (200 OK)**:
   ```json
   {
     "accessToken": "eyJhbGciOiJIUzI1NiIs...",
     "refreshToken": "dGhpcyBpcyBhIHJlZnJlc2g...",
     "expiration": "2026-08-20T16:00:00Z"
   }
   ```

2. **Authenticate Requests**: Include the `accessToken` in the `Authorization` header:
   ```http
   Authorization: Bearer <accessToken>
   ```
   In Swagger UI, click **Authorize** (top right) and type: `<accessToken>`.

3. **Refresh Token Rotation**: When the access token expires, call `/api/v1/auth/refresh`:
   ```json
   POST /api/v1/auth/refresh
   {
     "accessToken": "<expiredAccessToken>",
     "refreshToken": "<refreshToken>"
   }
   ```
   This revokes the old refresh token and returns a new access token + fresh refresh token pair.

---

## 🌐 API Endpoint Reference

All endpoints (except `/api/v1/auth/*`) require a valid JWT `Authorization: Bearer <token>` header.

| HTTP Method | Route | Description | HTTP Success Code |
|---|---|---|---|
| `POST` | `/api/v1/auth/login` | Authenticate user & issue tokens | `200 OK` |
| `POST` | `/api/v1/auth/refresh` | Refresh expired access token | `200 OK` |
| `GET` | `/api/v1/products?page=1&pageSize=10` | Paginated list of products | `200 OK` |
| `GET` | `/api/v1/products/{id}` | Get single product by ID | `200 OK` |
| `POST` | `/api/v1/products` | Create new product | `201 Created` |
| `PUT` | `/api/v1/products/{id}` | Update existing product | `200 OK` |
| `DELETE` | `/api/v1/products/{id}` | Delete product | `204 No Content` |
| `GET` | `/api/v1/products/{id}/items` | List items for a product | `200 OK` |
| `POST` | `/api/v1/products/{id}/items` | Add item to a product | `201 Created` |
| `PUT` | `/api/v1/items/{id}` | Update item quantity | `200 OK` |
| `DELETE` | `/api/v1/items/{id}` | Delete item | `204 No Content` |

---

## 🛢️ Database Migrations

EF Core Code-First migrations manage the schema.

- **Create a new migration**:
  ```bash
  dotnet ef migrations add <MigrationName> --project src/ProductCatalog.Infrastructure/ProductCatalog.Infrastructure.csproj --startup-project src/ProductCatalog.API/ProductCatalog.API.csproj --output-dir Data/Migrations
  ```

- **Apply migrations**:
  ```bash
  dotnet ef database update --project src/ProductCatalog.Infrastructure/ProductCatalog.Infrastructure.csproj --startup-project src/ProductCatalog.API/ProductCatalog.API.csproj
  ```

Note: In Development mode, the application auto-applies EF Core migrations on startup.

---

## 🧪 Running Tests

Execute all 38 unit, repository, and integration tests across the solution:

```bash
dotnet test
```

### Test Breakdown:
- **`ProductCatalog.Application.Tests`**: Unit tests covering `ProductService`, `ItemService`, validation errors, and domain exceptions using xUnit, Moq, and FluentAssertions (18 tests).
- **`ProductCatalog.Infrastructure.Tests`**: Repository layer tests running against SQLite in-memory DB (6 tests).
- **`ProductCatalog.API.Tests`**: Integration tests using `WebApplicationFactory` running against an isolated SQLite in-memory test database (14 tests).

---

## 🛡️ Cross-Cutting Features & Design Patterns

- **Clean Architecture**: Clear separation of concerns (API → Application → Domain ← Infrastructure).
- **Repository Pattern & Unit of Work**: Decouples data access logic, uses `AsNoTracking()` for read queries.
- **FluentValidation**: Automatic request DTO validation via pipeline filters.
- **Consistent Error Envelope**: Standardized `ApiErrorResponse` model with `traceId`, `message`, `statusCode`, and `errors[]`.
- **Serilog**: Structured logging configured for Console + daily rolling File sink (`logs/log-.txt`).
- **API Versioning**: URL-segment versioning (`v1`) via `Asp.Versioning.Mvc`.
- **Swagger / OpenAPI**: Interactive UI with JWT Bearer token support.
- **CORS**: Dev CORS policy enabled for frontend origins.

---

## 💻 Tech Stack Summary

| Technology | Purpose |
| --- | --- |
| **.NET 8 / 10** | Core Web API Framework |
| **Entity Framework Core** | ORM & Database Migration Management |
| **SQL Server 2022** | Relational Database Engine |
| **Docker & Docker Compose** | Multi-container Deployment |
| **JWT Bearer Tokens** | Security & Auth with Refresh Token Rotation |
| **xUnit, Moq, FluentAssertions** | Automated Unit & Integration Test Suites (38 Tests) |
| **Serilog** | Structured Logging |
| **AutoMapper & FluentValidation** | DTO Mapping & Request Validation |

