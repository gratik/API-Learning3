using FinancialServices.Core.Entities;
using FinancialServices.Core.Interfaces;
using FinancialServices.Core.Models;
using FinancialServices.Core.Services;

namespace FinancialServices.MinimalApi.Tests;

/// <summary>
/// Unit tests for AccountService behavior using an in-memory fake repository.
/// </summary>
public sealed class AccountServiceTests
{
    [Fact]
    public async Task Withdraw_ShouldFail_WhenFundsAreInsufficient()
    {
        // Arrange: account has less money than requested withdrawal.
        var repository = new InMemoryAccountRepository();
        var account = await repository.AddAsync(new Account
        {
            CustomerName = "Alice Jones",
            AccountNumber = "A-100",
            Balance = 50m
        });

        var service = new AccountService(repository);

        // Act.
        var result = await service.WithdrawAsync(account.Id, 75m);

        // Assert: service enforces insufficient-funds rule.
        Assert.False(result.Success);
        Assert.Equal("Insufficient funds.", result.Error);
    }

    [Fact]
    public async Task CreateAccount_ShouldSucceed_WithValidRequest()
    {
        // Arrange.
        var repository = new InMemoryAccountRepository();
        var service = new AccountService(repository);

        // Act.
        var result = await service.CreateAccountAsync(new CreateAccountRequest
        {
            CustomerName = "Bob Smith",
            AccountNumber = "A-200",
            OpeningBalance = 250m
        });

        // Assert.
        Assert.True(result.Success);
        Assert.NotNull(result.Account);
        Assert.Equal(250m, result.Account!.Balance);
    }

    /// <summary>
    /// Lightweight in-memory fake implementing IAccountRepository for unit tests.
    /// </summary>
    private sealed class InMemoryAccountRepository : IAccountRepository
    {
        private readonly List<Account> _accounts = [];
        private int _nextId = 1;

        public Task<Account?> GetByIdAsync(int accountId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_accounts.FirstOrDefault(x => x.Id == accountId));
        }

        public Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_accounts.FirstOrDefault(x => x.AccountNumber == accountNumber));
        }

        public Task<IReadOnlyCollection<Account>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyCollection<Account>>(_accounts.ToArray());
        }

        public Task<Account> AddAsync(Account account, CancellationToken cancellationToken = default)
        {
            account.Id = _nextId++;
            _accounts.Add(account);
            return Task.FromResult(account);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
