# Project Walkthrough

This walkthrough explains each project, why specific design choices were made, and how the layers work together.

## 1) `FinancialServices.Core`

Purpose:
- Contains domain models, interfaces, and business logic.
- Has no ASP.NET or EF Core dependencies in business service interfaces.

Key files:
- `Entities/Account.cs`
  - Persistence/domain entity for an account.
- `Models/*.cs`
  - API-facing contracts (`CreateAccountRequest`, `AdjustBalanceRequest`, `AccountDto`) and operation result wrapper (`AccountOperationResult`).
- `Interfaces/IAccountRepository.cs`
  - Abstraction for data persistence (DIP from SOLID).
- `Interfaces/IAccountService.cs`
  - Use-case level contract consumed by both API styles.
- `Services/AccountService.cs`
  - Business rules:
    - Validate customer name and account number.
    - Prevent negative opening balance.
    - Prevent non-positive balance adjustments.
    - Prevent overdraft withdrawals.

Why these choices:
- Keeps business rules in one place so Minimal API and Controller API stay consistent.
- Makes service unit-testable without requiring EF Core or a database.

## 2) `FinancialServices.Infrastructure`

Purpose:
- Concrete persistence implementation using Entity Framework Core.

Key files:
- `Data/FinancialDbContext.cs`
  - EF model and schema constraints.
  - Enforces account number uniqueness and column precision.
- `Repositories/AccountRepository.cs`
  - Implements `IAccountRepository` with EF queries.
- `Extensions/ServiceCollectionExtensions.cs`
  - Centralized DI wiring for runtime persistence setup.

Why these choices:
- Infrastructure details are isolated from business logic.
- DbContext configuration is explicit and readable.
- Repository boundary supports test doubles in unit tests.

## 3) `FinancialServices.MinimalApi`

Purpose:
- Demonstrates Minimal API style endpoints for the same domain.

Key behavior in `Program.cs`:
- Configures structured JSON logging with trace/span IDs.
- Uses SQLite in normal runtime and InMemory provider for `Testing` environment.
- Registers service layer and health checks.
- Exposes `/healthz` and OpenAPI via Swagger.
- Defines grouped endpoints under `/api/accounts`:
  - GET all
  - GET by id
  - POST create
  - POST deposit
  - POST withdraw

Why these choices:
- Minimal API gives a concise endpoint style for simple HTTP workflows.
- Grouping endpoints by route keeps discoverability high.
- Shared `IAccountService` keeps behavior identical to controller API.

## 4) `FinancialServices.ControllerApi`

Purpose:
- Demonstrates classical controller-based API style for the same domain.

Key behavior:
- `Program.cs` mirrors infrastructure and logging setup from Minimal API.
- `Controllers/AccountsController.cs` handles endpoint routing and HTTP response mapping.
- Uses attributes (`[HttpGet]`, `[ProducesResponseType]`) for explicit contracts.

Why these choices:
- Controller style is useful when teams prefer attribute routing and richer MVC conventions.
- Shows parity with minimal style while preserving one business service implementation.

## 5) Test Projects

### `FinancialServices.MinimalApi.Tests`
- `AccountServiceTests.cs`
  - Unit tests for business rules using an in-memory fake repository.
- `MinimalApiIntegrationTests.cs`
  - Integration tests through `WebApplicationFactory` and real HTTP calls.

### `FinancialServices.ControllerApi.Tests`
- `AccountServiceControllerTests.cs`
  - Unit tests reusing same business service rules.
- `ControllerApiIntegrationTests.cs`
  - Integration tests for controller routing + behavior.

Why this test split:
- Unit tests validate business rules quickly and deterministically.
- Integration tests validate middleware, routing, serialization, and status codes.

## 6) Structured Logging

Both API hosts include:
- JSON console logs.
- UTC timestamps.
- Scope and activity correlation fields (`TraceId`, `SpanId`, `ParentId`).
- HTTP logging middleware for request method/path/status/duration.

Why this matters:
- Enables easier troubleshooting and machine parsing in log aggregators.
- Makes correlation across requests possible during diagnostics.

## 7) How Requests Flow End-to-End

1. API endpoint/controller receives HTTP request.
2. Endpoint calls `IAccountService`.
3. Service validates business rules.
4. Service calls `IAccountRepository`.
5. Repository uses EF Core `FinancialDbContext`.
6. Response maps to DTO/result and is returned as HTTP response.

This structure is intentionally the same for both API styles so transport differences do not alter domain behavior.
