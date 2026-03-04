using FinancialServices.Core.Interfaces;
using FinancialServices.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace FinancialServices.ControllerApi.Controllers;

/// <summary>
/// Controller-based API for account operations.
/// Demonstrates the classical ASP.NET MVC style.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class AccountsController(IAccountService accountService, ILogger<AccountsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<AccountDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<AccountDto>>> GetAccounts(CancellationToken cancellationToken)
    {
        // Delegate read behavior to the domain service.
        var accounts = await accountService.GetAccountsAsync(cancellationToken);
        return Ok(accounts);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountDto>> GetAccountById(int id, CancellationToken cancellationToken)
    {
        // Return 404 when the resource does not exist.
        var account = await accountService.GetAccountAsync(id, cancellationToken);
        return account is null
            ? Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Not found",
                detail: "Account not found.")
            : Ok(account);
    }

    [HttpPost]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AccountDto>> CreateAccount(CreateAccountRequest request, CancellationToken cancellationToken)
    {
        // Emit structured log with named property for diagnostics.
        logger.LogInformation("Controller API account creation request for {CustomerName}", request.CustomerName);

        var result = await accountService.CreateAccountAsync(request, cancellationToken);
        if (!result.Success)
        {
            return result.ErrorCode switch
            {
                AccountErrorCode.Conflict => Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Conflict",
                    detail: result.Error),
                _ => Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Validation error",
                    detail: result.Error)
            };
        }

        // Return canonical REST-style resource location for the new account.
        return CreatedAtAction(nameof(GetAccountById), new { id = result.Account!.Id }, result.Account);
    }

    [HttpPost("{id:int}/deposit")]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountDto>> Deposit(int id, AdjustBalanceRequest request, CancellationToken cancellationToken)
    {
        // Domain service decides business validity and not-found rules.
        var result = await accountService.DepositAsync(id, request.Amount, cancellationToken);
        if (!result.Success)
        {
            return result.ErrorCode switch
            {
                AccountErrorCode.NotFound => Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Not found",
                    detail: result.Error),
                _ => Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Bad request",
                    detail: result.Error)
            };
        }

        return Ok(result.Account);
    }

    [HttpPost("{id:int}/withdraw")]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountDto>> Withdraw(int id, AdjustBalanceRequest request, CancellationToken cancellationToken)
    {
        // Business failure conditions are mapped to HTTP results.
        var result = await accountService.WithdrawAsync(id, request.Amount, cancellationToken);
        if (!result.Success)
        {
            return result.ErrorCode switch
            {
                AccountErrorCode.NotFound => Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Not found",
                    detail: result.Error),
                _ => Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Bad request",
                    detail: result.Error)
            };
        }

        return Ok(result.Account);
    }
}
