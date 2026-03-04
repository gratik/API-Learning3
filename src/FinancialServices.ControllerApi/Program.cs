using FinancialServices.Core.Interfaces;
using FinancialServices.Core.Models;
using FinancialServices.Core.Services;
using FinancialServices.Infrastructure.Data;
using FinancialServices.Infrastructure.Extensions;
using FinancialServices.Infrastructure.Repositories;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Console;

var builder = WebApplication.CreateBuilder(args);

// Configure structured JSON logs with trace correlation fields.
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

// Resolve DB connection string with a safe fallback.
var connectionString = builder.Configuration.GetConnectionString("FinancialDb")
    ?? "Data Source=financial-services-controller.db";

// Testing environment uses in-memory DB to avoid file I/O side effects.
if (builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<FinancialDbContext>(options =>
        options.UseInMemoryDatabase("financial-services-controller-tests"));
    builder.Services.AddScoped<IAccountRepository, AccountRepository>();
}
else
{
    builder.Services.AddInfrastructure(connectionString);
}

// Register domain service abstraction.
builder.Services.AddScoped<IAccountService, AccountService>();

// Register MVC, OpenAPI, health checks, and HTTP request logging.
builder.Services.AddControllers();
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

// Ensure local DB schema exists on startup for dev convenience.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<FinancialDbContext>();
    dbContext.Database.EnsureCreated();
}

// Enable middleware pipeline features used by this host.
app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpLogging();

app.UseAuthorization();

app.MapHealthChecks("/healthz");
app.MapControllers();

app.Run();

// Exposed for WebApplicationFactory integration tests.
public partial class Program;
