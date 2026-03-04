using FinancialServices.Core.Interfaces;
using FinancialServices.Infrastructure.Data;
using FinancialServices.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialServices.Infrastructure.Extensions;

/// <summary>
/// Composition helper that wires persistence dependencies.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        // Register SQLite-backed EF Core context for runtime environment.
        services.AddDbContext<FinancialDbContext>(options => options.UseSqlite(connectionString));

        // Register repository abstraction used by application services.
        services.AddScoped<IAccountRepository, AccountRepository>();

        return services;
    }
}
