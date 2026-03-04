# Financial Services API Learning Solution

This solution demonstrates two API styles for the same fictional financial services domain:

- `src/FinancialServices.MinimalApi`: Minimal API endpoints
- `src/FinancialServices.ControllerApi`: Controller-based API endpoints

Both projects use:

- SOLID-friendly layering (`Core` + `Infrastructure` + API host)
- Entity Framework Core (SQLite in app runtime)
- Structured logging (`AddJsonConsole`)
- Swagger/OpenAPI (`Swashbuckle`)
- Health checks (`/healthz`)
- Unit and integration tests

## Projects

- `src/FinancialServices.Core`
  - Domain entities, request/response models, interfaces, business service.
- `src/FinancialServices.Infrastructure`
  - EF Core `DbContext`, repository, dependency registration.
- `src/FinancialServices.MinimalApi`
  - Endpoints under `/api/accounts`.
- `src/FinancialServices.ControllerApi`
  - Controller endpoints under `/api/accounts`.
- `tests/FinancialServices.MinimalApi.Tests`
  - Unit + integration tests for minimal API.
- `tests/FinancialServices.ControllerApi.Tests`
  - Unit + integration tests for controller API.

## Setup Instructions

1. Restore dependencies:

```bash
dotnet restore
```

2. Build solution:

```bash
dotnet build FinancialServicesLearning.slnx
```

3. Run Minimal API:

```bash
dotnet run --project src/FinancialServices.MinimalApi
```

4. Run Controller API:

```bash
dotnet run --project src/FinancialServices.ControllerApi
```

5. Run tests:

```bash
dotnet test FinancialServicesLearning.slnx
```

## Swagger/OpenAPI

After starting either API, open:

- `http://localhost:<port>/swagger`

## Health Checks

- `GET /healthz`

## Example Endpoints

- `GET /api/accounts`
- `GET /api/accounts/{id}`
- `POST /api/accounts`
- `POST /api/accounts/{id}/deposit`
- `POST /api/accounts/{id}/withdraw`

## Common Errors and Fixes

1. `SQLITE_CONSTRAINT: UNIQUE constraint failed`
- Cause: Duplicate `AccountNumber`.
- Fix: Use a unique account number for each account.

2. `Amount must be greater than zero.`
- Cause: Deposit/withdraw request used `0` or negative value.
- Fix: Send positive amounts only.

3. `Insufficient funds.`
- Cause: Withdraw amount is larger than balance.
- Fix: Deposit first or reduce withdrawal amount.

4. `Account not found.`
- Cause: Account ID does not exist.
- Fix: Use a valid ID returned by `POST /api/accounts`.

5. Swagger page not loading
- Cause: API not running or wrong port.
- Fix: Confirm `dotnet run` is active and use the shown launch URL.

## Testing Scope

Each API test project includes:

- Service-level business rule tests (unit tests)
- End-to-end HTTP tests via `WebApplicationFactory` (integration tests)

## Project Walkthrough

For a detailed explanation of architecture and implementation choices per project, see:

- `WALKTHROUGH.md`
