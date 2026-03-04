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

namespace FinancialServices.ControllerApi.Tests;

/// <summary>
/// Integration tests for the controller-based API host.
/// </summary>
public sealed class ControllerApiIntegrationTests : IClassFixture<ControllerApiFactory>, IAsyncLifetime
{
    private readonly ControllerApiFactory _factory;
    private readonly HttpClient _client;

    public ControllerApiIntegrationTests(ControllerApiFactory factory)
    {
        _factory = factory;
        // Shared in-memory test server client.
        _client = factory.CreateClient();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
    }

    [Fact]
    public async Task CreateAccount_ReturnsCreated()
    {
        // Act.
        var response = await _client.PostAsJsonAsync("/api/accounts", new CreateAccountRequest
        {
            CustomerName = "Controller Integration",
            AccountNumber = NewAccountNumber("CON"),
            OpeningBalance = 10m
        });

        // Assert.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Withdraw_FailsOnInsufficientBalance()
    {
        var accountNumber = NewAccountNumber("CON");

        // Arrange: create low-balance account first.
        var createResponse = await _client.PostAsJsonAsync("/api/accounts", new CreateAccountRequest
        {
            CustomerName = "Withdraw Test",
            AccountNumber = accountNumber,
            OpeningBalance = 10m
        });

        var created = await createResponse.Content.ReadFromJsonAsync<AccountDto>();

        // Act: attempt over-withdrawal.
        var withdrawResponse = await _client.PostAsJsonAsync($"/api/accounts/{created!.Id}/withdraw", new AdjustBalanceRequest
        {
            Amount = 100m
        });

        // Assert domain rule surfaced as bad request.
        Assert.Equal(HttpStatusCode.BadRequest, withdrawResponse.StatusCode);

        var problem = await withdrawResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Bad request", problem!.Title);
        Assert.Equal("Insufficient funds.", problem.Detail);
    }

    [Fact]
    public async Task Deposit_ReturnsNotFound_WhenAccountMissing()
    {
        var response = await _client.PostAsJsonAsync("/api/accounts/999999/deposit", new AdjustBalanceRequest
        {
            Amount = 10m
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Not found", problem!.Title);
        Assert.Equal("Account not found.", problem.Detail);
    }

    [Fact]
    public async Task CreateAccount_ReturnsConflict_WhenAccountNumberAlreadyExists()
    {
        var accountNumber = NewAccountNumber("CON");

        var first = await _client.PostAsJsonAsync("/api/accounts", new CreateAccountRequest
        {
            CustomerName = "First Controller User",
            AccountNumber = accountNumber,
            OpeningBalance = 10m
        });

        var second = await _client.PostAsJsonAsync("/api/accounts", new CreateAccountRequest
        {
            CustomerName = "Second Controller User",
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
/// Test host configuration for controller API integration tests.
/// </summary>
public sealed class ControllerApiFactory : WebApplicationFactory<Program>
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
