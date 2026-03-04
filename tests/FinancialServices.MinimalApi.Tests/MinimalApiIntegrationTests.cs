using System.Net;
using System.Net.Http.Json;
using FinancialServices.Core.Models;
using FinancialServices.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace FinancialServices.MinimalApi.Tests;

/// <summary>
/// Integration tests for the minimal API host over real HTTP endpoints.
/// </summary>
public sealed class MinimalApiIntegrationTests : IClassFixture<MinimalApiFactory>, IAsyncLifetime
{
    private readonly MinimalApiFactory _factory;
    private readonly HttpClient _client;

    public MinimalApiIntegrationTests(MinimalApiFactory factory)
    {
        _factory = factory;
        // Shared test client from WebApplicationFactory.
        _client = factory.CreateClient();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
    }

    [Fact]
    public async Task CreateAccount_ReturnsCreatedAndPayload()
    {
        // Arrange + Act.
        var response = await _client.PostAsJsonAsync("/api/accounts", new CreateAccountRequest
        {
            CustomerName = "Integration User",
            AccountNumber = NewAccountNumber("MIN"),
            OpeningBalance = 100m
        });

        // Assert protocol-level status and payload-level values.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<AccountDto>();
        Assert.NotNull(created);
        Assert.Equal("Integration User", created!.CustomerName);
    }

    [Fact]
    public async Task Deposit_UpdatesBalance()
    {
        var accountNumber = NewAccountNumber("MIN");

        // Arrange: create account first.
        var createResponse = await _client.PostAsJsonAsync("/api/accounts", new CreateAccountRequest
        {
            CustomerName = "Deposit User",
            AccountNumber = accountNumber,
            OpeningBalance = 20m
        });
        var created = await createResponse.Content.ReadFromJsonAsync<AccountDto>();

        // Act: deposit funds.
        var depositResponse = await _client.PostAsJsonAsync($"/api/accounts/{created!.Id}/deposit", new AdjustBalanceRequest
        {
            Amount = 30m
        });

        // Assert: response shows updated balance.
        Assert.Equal(HttpStatusCode.OK, depositResponse.StatusCode);

        var updated = await depositResponse.Content.ReadFromJsonAsync<AccountDto>();
        Assert.NotNull(updated);
        Assert.Equal(50m, updated!.Balance);
    }

    [Fact]
    public async Task GetAccountById_ReturnsNotFound_WhenMissing()
    {
        var response = await _client.GetAsync("/api/accounts/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not found", problem!.Title);
    }

    [Fact]
    public async Task Withdraw_ReturnsBadRequest_WithProblemDetails_WhenAmountInvalid()
    {
        var createResponse = await _client.PostAsJsonAsync("/api/accounts", new CreateAccountRequest
        {
            CustomerName = "Invalid Withdraw User",
            AccountNumber = NewAccountNumber("MIN"),
            OpeningBalance = 20m
        });
        var created = await createResponse.Content.ReadFromJsonAsync<AccountDto>();

        var withdrawResponse = await _client.PostAsJsonAsync($"/api/accounts/{created!.Id}/withdraw", new AdjustBalanceRequest
        {
            Amount = 0m
        });

        Assert.Equal(HttpStatusCode.BadRequest, withdrawResponse.StatusCode);
        var problem = await withdrawResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Bad request", problem!.Title);
        Assert.Equal("Amount must be greater than zero.", problem.Detail);
    }

    [Fact]
    public async Task CreateAccount_ReturnsConflict_WhenAccountNumberAlreadyExists()
    {
        var accountNumber = NewAccountNumber("MIN");

        var first = await _client.PostAsJsonAsync("/api/accounts", new CreateAccountRequest
        {
            CustomerName = "First User",
            AccountNumber = accountNumber,
            OpeningBalance = 10m
        });

        var second = await _client.PostAsJsonAsync("/api/accounts", new CreateAccountRequest
        {
            CustomerName = "Second User",
            AccountNumber = accountNumber,
            OpeningBalance = 20m
        });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        var problem = await second.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Conflict", problem!.Title);
        Assert.Equal("Account number already exists.", problem.Detail);
    }

    private static string NewAccountNumber(string prefix) =>
        $"{prefix}-{Guid.NewGuid():N}"[..12];
}

/// <summary>
/// Test host configuration for minimal API integration tests.
/// </summary>
public sealed class MinimalApiFactory : WebApplicationFactory<Program>
{
    private SqliteConnection? _connection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<FinancialDbContext>>();
            services.RemoveAll<FinancialDbContext>();

            _connection = new SqliteConnection("Data Source=:memory:");
            _connection.Open();

            services.AddSingleton(_connection);
            services.AddDbContext<FinancialDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FinancialDbContext>();
        dbContext.Database.EnsureCreated();

        return host;
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FinancialDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.EnsureCreatedAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection?.Dispose();
        }
    }
}
