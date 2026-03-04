using FinancialServices.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinancialServices.Infrastructure.Data;

/// <summary>
/// EF Core DbContext for the financial services domain.
/// </summary>
public sealed class FinancialDbContext(DbContextOptions<FinancialDbContext> options) : DbContext(options)
{
    // Single aggregate root for this learning project.
    public DbSet<Account> Accounts => Set<Account>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Fluent configuration keeps schema constraints explicit and testable.
        var account = modelBuilder.Entity<Account>();
        account.HasKey(x => x.Id);
        account.Property(x => x.CustomerName).HasMaxLength(150).IsRequired();
        account.Property(x => x.AccountNumber).HasMaxLength(30).IsRequired();
        account.HasIndex(x => x.AccountNumber).IsUnique();
        account.Property(x => x.Balance).HasPrecision(18, 2);
    }
}
