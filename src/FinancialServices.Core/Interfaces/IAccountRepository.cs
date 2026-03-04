using FinancialServices.Core.Entities;

namespace FinancialServices.Core.Interfaces;

/// <summary>
/// Repository abstraction for account persistence.
/// </summary>
public interface IAccountRepository
{
    // Fetch one account by numeric ID.
    Task<Account?> GetByIdAsync(int accountId, CancellationToken cancellationToken = default);

    // Fetch one account by account number.
    Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken cancellationToken = default);

    // Fetch all accounts.
    Task<IReadOnlyCollection<Account>> GetAllAsync(CancellationToken cancellationToken = default);

    // Stage a new account for insertion.
    Task<Account> AddAsync(Account account, CancellationToken cancellationToken = default);

    // Commit pending changes.
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
