using FinancialServices.Core.Models;

namespace FinancialServices.Core.Interfaces;

/// <summary>
/// Business-level operations available for account management.
/// </summary>
public interface IAccountService
{
    // Return all accounts as DTOs.
    Task<IReadOnlyCollection<AccountDto>> GetAccountsAsync(CancellationToken cancellationToken = default);

    // Return one account or null if it does not exist.
    Task<AccountDto?> GetAccountAsync(int accountId, CancellationToken cancellationToken = default);

    // Create account with domain validation.
    Task<AccountOperationResult> CreateAccountAsync(CreateAccountRequest request, CancellationToken cancellationToken = default);

    // Add funds to an existing account.
    Task<AccountOperationResult> DepositAsync(int accountId, decimal amount, CancellationToken cancellationToken = default);

    // Remove funds from an existing account.
    Task<AccountOperationResult> WithdrawAsync(int accountId, decimal amount, CancellationToken cancellationToken = default);
}
