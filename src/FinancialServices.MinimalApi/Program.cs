using FinancialServices.Core.Interfaces;
using FinancialServices.Core.Models;
using FinancialServices.Core.Services;
using FinancialServices.Infrastructure.Data;
using FinancialServices.Infrastructure.Extensions;
using FinancialServices.Infrastructure.Repositories;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Console;

var builder = WebApplication.CreateBuilder(args);

// Configure structured logging output for observability.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
    options.UseUtcTimestamp = true;
});
builder.Logging.Configure(options =>
{
    options.ActivityTrackingOptions = ActivityTrackingOptions.TraceId | ActivityTrackingOptions.SpanId | ActivityTrackingOptions.ParentId;
});

// Pull runtime connection string from appsettings with a fallback.
var connectionString = builder.Configuration.GetConnectionString("FinancialDb")
    ?? "Data Source=financial-services-minimal.db";

// Use in-memory provider for deterministic test host execution.
if (builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<FinancialDbContext>(options =>
        options.UseInMemoryDatabase("financial-services-minimal-tests"));
    builder.Services.AddScoped<IAccountRepository, AccountRepository>();
}
else
{
    // Use real SQLite storage in normal runtime.
    builder.Services.AddInfrastructure(connectionString);
}

// Register business service abstraction.
builder.Services.AddScoped<IAccountService, AccountService>();

// Register API docs, health checks, and request logging middleware services.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks().AddDbContextCheck<FinancialDbContext>(name: "database");
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestMethod
        | HttpLoggingFields.RequestPath
        | HttpLoggingFields.ResponseStatusCode
        | HttpLoggingFields.Duration;
});

var app = builder.Build();

// Ensure database schema exists when application starts.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<FinancialDbContext>();
    dbContext.Database.EnsureCreated();
}

// Enable generated OpenAPI and HTTP request logging middleware.
app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpLogging();

// Infrastructure readiness endpoint.
app.MapHealthChecks("/healthz");

// Group all account endpoints under one route prefix.
var accounts = app.MapGroup("/api/accounts").WithTags("Accounts");

// Read endpoint: return all accounts.
accounts.MapGet("/", async ([FromServices] IAccountService accountService, CancellationToken cancellationToken) =>
{
    var allAccounts = await accountService.GetAccountsAsync(cancellationToken);
    return Results.Ok(allAccounts);
})
.WithName("GetAccounts")
.WithSummary("Returns all accounts.")
.WithDescription("Gets all financial service accounts ordered by ID.");

// Read endpoint: return one account by ID.
accounts.MapGet("/{id:int}", async (int id, [FromServices] IAccountService accountService, CancellationToken cancellationToken) =>
{
    var account = await accountService.GetAccountAsync(id, cancellationToken);
    return account is null
        ? Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Not found",
            detail: "Account not found.")
        : Results.Ok(account);
})
.WithName("GetAccountById")
.WithSummary("Returns one account.")
.WithDescription("Gets a single account by numeric ID.");

// Create endpoint: validate and persist a new account.
accounts.MapPost("/", async (
    [FromBody] CreateAccountRequest request,
    [FromServices] IAccountService accountService,
    [FromServices] ILoggerFactory loggerFactory,
    CancellationToken cancellationToken) =>
{
    var logger = loggerFactory.CreateLogger("AccountsEndpoint");
    logger.LogInformation("Creating account for customer {CustomerName} with account number {AccountNumber}", request.CustomerName, request.AccountNumber);

    var result = await accountService.CreateAccountAsync(request, cancellationToken);
    if (!result.Success)
    {
        logger.LogWarning("Failed to create account for customer {CustomerName}: {Error}", request.CustomerName, result.Error);
        return result.ErrorCode switch
        {
            AccountErrorCode.Conflict => Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Conflict",
                detail: result.Error),
            _ => Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation error",
                detail: result.Error)
        };
    }

    return Results.Created($"/api/accounts/{result.Account!.Id}", result.Account);
})
.WithName("CreateAccount")
.WithSummary("Creates a new account.")
.WithDescription("Creates an account with opening balance validation.");

// Money movement endpoint: deposit funds.
accounts.MapPost("/{id:int}/deposit", async (
    int id,
    [FromBody] AdjustBalanceRequest request,
    [FromServices] IAccountService accountService,
    CancellationToken cancellationToken) =>
{
    var result = await accountService.DepositAsync(id, request.Amount, cancellationToken);
    if (!result.Success)
    {
        return result.ErrorCode switch
        {
            AccountErrorCode.NotFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Not found",
                detail: result.Error),
            _ => Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Bad request",
                detail: result.Error)
        };
    }

    return Results.Ok(result.Account);
})
.WithName("DepositToAccount")
.WithSummary("Deposits funds.")
.WithDescription("Deposits a positive amount into the target account.");

// Money movement endpoint: withdraw funds.
accounts.MapPost("/{id:int}/withdraw", async (
    int id,
    [FromBody] AdjustBalanceRequest request,
    [FromServices] IAccountService accountService,
    CancellationToken cancellationToken) =>
{
    var result = await accountService.WithdrawAsync(id, request.Amount, cancellationToken);
    if (!result.Success)
    {
        return result.ErrorCode switch
        {
            AccountErrorCode.NotFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Not found",
                detail: result.Error),
            _ => Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Bad request",
                detail: result.Error)
        };
    }

    return Results.Ok(result.Account);
})
.WithName("WithdrawFromAccount")
.WithSummary("Withdraws funds.")
.WithDescription("Withdraws a positive amount when sufficient balance exists.");

app.Run();

// Exposed for WebApplicationFactory integration tests.
public partial class Program;
