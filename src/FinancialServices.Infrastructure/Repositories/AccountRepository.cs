using FinancialServices.Core.Entities;
using FinancialServices.Core.Exceptions;
using FinancialServices.Core.Interfaces;
using FinancialServices.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FinancialServices.Infrastructure.Repositories;

/// <summary>
/// Repository implementation backed by EF Core.
/// </summary>
public sealed class AccountRepository(FinancialDbContext dbContext) : IAccountRepository
{
    public async Task<Account?> GetByIdAsync(int accountId, CancellationToken cancellationToken = default)
    {
        // Single-record query by primary key.
        return await dbContext.Accounts.FirstOrDefaultAsync(x => x.Id == accountId, cancellationToken);
    }

    public async Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken cancellationToken = default)
    {
        // Account number lookup used for conflict checks.
        return await dbContext.Accounts.FirstOrDefaultAsync(x => x.AccountNumber == accountNumber, cancellationToken);
    }

    public async Task<IReadOnlyCollection<Account>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        // Stable ordering keeps responses and tests deterministic.
        return await dbContext.Accounts
            .OrderBy(x => x.Id)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Account> AddAsync(Account account, CancellationToken cancellationToken = default)
    {
        // Adds entity to the change tracker. Caller decides when to commit.
        var entry = await dbContext.Accounts.AddAsync(account, cancellationToken);
        return entry.Entity;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Commit all pending tracked changes.
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException sqliteEx
                                           && sqliteEx.SqliteErrorCode == 19)
        {
            var accountNumber = dbContext.ChangeTracker.Entries<Account>()
                .Where(x => x.State == EntityState.Added)
                .Select(x => x.Entity.AccountNumber)
                .FirstOrDefault() ?? "unknown";

            throw new DuplicateAccountNumberException(accountNumber);
        }
    }
}
