using FinancialServices.Core.Entities;
using FinancialServices.Core.Interfaces;
using FinancialServices.Core.Services;

namespace FinancialServices.ControllerApi.Tests;

/// <summary>
/// Unit tests for account business rules used by controller API.
/// </summary>
public sealed class AccountServiceControllerTests
{
    [Fact]
    public async Task Deposit_ShouldIncreaseBalance()
    {
        // Arrange.
        var repository = new InMemoryAccountRepository();
        var account = await repository.AddAsync(new Account
        {
            CustomerName = "Charlie",
            AccountNumber = "C-100",
            Balance = 10m
        });

        var service = new AccountService(repository);

        // Act.
        var result = await service.DepositAsync(account.Id, 15m);

        // Assert.
        Assert.True(result.Success);
        Assert.Equal(25m, result.Account!.Balance);
    }

    [Fact]
    public async Task CreateAccount_ShouldFail_WhenNameMissing()
    {
        // Arrange.
        var repository = new InMemoryAccountRepository();
        var service = new AccountService(repository);

        // Act.
        var result = await service.CreateAccountAsync(new()
        {
            CustomerName = " ",
            AccountNumber = "C-200",
            OpeningBalance = 0m
        });

        // Assert validation rule.
        Assert.False(result.Success);
        Assert.Equal("Customer name is required.", result.Error);
    }

    /// <summary>
    /// In-memory fake repository used to isolate service logic from EF Core.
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
