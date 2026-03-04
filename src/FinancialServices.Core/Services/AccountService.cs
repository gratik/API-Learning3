using FinancialServices.Core.Entities;
using FinancialServices.Core.Exceptions;
using FinancialServices.Core.Interfaces;
using FinancialServices.Core.Models;

namespace FinancialServices.Core.Services;

/// <summary>
/// Applies account business rules and coordinates repository operations.
/// </summary>
public sealed class AccountService(IAccountRepository accountRepository) : IAccountService
{
    public async Task<IReadOnlyCollection<AccountDto>> GetAccountsAsync(CancellationToken cancellationToken = default)
    {
        // Load all entities, then map to DTOs for the API layer.
        var accounts = await accountRepository.GetAllAsync(cancellationToken);
        return accounts.Select(ToDto).ToArray();
    }

    public async Task<AccountDto?> GetAccountAsync(int accountId, CancellationToken cancellationToken = default)
    {
        // Return null when the account does not exist.
        var account = await accountRepository.GetByIdAsync(accountId, cancellationToken);
        return account is null ? null : ToDto(account);
    }

    public async Task<AccountOperationResult> CreateAccountAsync(CreateAccountRequest request, CancellationToken cancellationToken = default)
    {
        // Validate user input before touching persistence.
        if (string.IsNullOrWhiteSpace(request.CustomerName))
        {
            return AccountOperationResult.Failed(AccountErrorCode.Validation, "Customer name is required.");
        }

        if (string.IsNullOrWhiteSpace(request.AccountNumber))
        {
            return AccountOperationResult.Failed(AccountErrorCode.Validation, "Account number is required.");
        }

        if (request.OpeningBalance < 0)
        {
            return AccountOperationResult.Failed(AccountErrorCode.Validation, "Opening balance cannot be negative.");
        }

        var normalizedAccountNumber = request.AccountNumber.Trim();
        var existing = await accountRepository.GetByAccountNumberAsync(normalizedAccountNumber, cancellationToken);
        if (existing is not null)
        {
            return AccountOperationResult.Failed(AccountErrorCode.Conflict, "Account number already exists.");
        }

        // Create entity from validated request.
        var account = new Account
        {
            CustomerName = request.CustomerName.Trim(),
            AccountNumber = normalizedAccountNumber,
            Balance = request.OpeningBalance
        };

        // Persist and return the created record.
        var created = await accountRepository.AddAsync(account, cancellationToken);

        try
        {
            await accountRepository.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateAccountNumberException)
        {
            return AccountOperationResult.Failed(AccountErrorCode.Conflict, "Account number already exists.");
        }

        return AccountOperationResult.Succeeded(ToDto(created));
    }

    public Task<AccountOperationResult> DepositAsync(int accountId, decimal amount, CancellationToken cancellationToken = default)
    {
        // Shared update path with deposit semantics.
        return UpdateBalanceAsync(accountId, amount, isDeposit: true, cancellationToken);
    }

    public Task<AccountOperationResult> WithdrawAsync(int accountId, decimal amount, CancellationToken cancellationToken = default)
    {
        // Shared update path with withdrawal semantics.
        return UpdateBalanceAsync(accountId, amount, isDeposit: false, cancellationToken);
    }

    private async Task<AccountOperationResult> UpdateBalanceAsync(int accountId, decimal amount, bool isDeposit, CancellationToken cancellationToken)
    {
        // Reject non-positive amounts for safety and consistency.
        if (amount <= 0)
        {
            return AccountOperationResult.Failed(AccountErrorCode.Validation, "Amount must be greater than zero.");
        }

        // Ensure account exists before applying money movement.
        var account = await accountRepository.GetByIdAsync(accountId, cancellationToken);
        if (account is null)
        {
            return AccountOperationResult.Failed(AccountErrorCode.NotFound, "Account not found.");
        }

        // Guard against negative balances on withdrawal.
        if (!isDeposit && account.Balance < amount)
        {
            return AccountOperationResult.Failed(AccountErrorCode.InsufficientFunds, "Insufficient funds.");
        }

        // Apply change and persist.
        account.Balance = isDeposit ? account.Balance + amount : account.Balance - amount;
        await accountRepository.SaveChangesAsync(cancellationToken);

        return AccountOperationResult.Succeeded(ToDto(account));
    }

    private static AccountDto ToDto(Account account) => new()
    {
        Id = account.Id,
        CustomerName = account.CustomerName,
        AccountNumber = account.AccountNumber,
        Balance = account.Balance,
        CreatedUtc = account.CreatedUtc
    };
}
