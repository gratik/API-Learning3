namespace FinancialServices.Core.Models;

/// <summary>
/// Input contract used by deposit and withdraw endpoints.
/// </summary>
public sealed class AdjustBalanceRequest
{
    // Positive amount required for both deposit and withdrawal operations.
    public decimal Amount { get; init; }
}
