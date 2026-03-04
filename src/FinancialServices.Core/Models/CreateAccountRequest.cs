namespace FinancialServices.Core.Models;

/// <summary>
/// Input contract used by create-account endpoints.
/// </summary>
public sealed class CreateAccountRequest
{
    // Required customer display name.
    public required string CustomerName { get; init; }

    // Requested account number; the data layer enforces uniqueness.
    public required string AccountNumber { get; init; }

    // Optional starting balance. Must not be negative.
    public decimal OpeningBalance { get; init; }
}
