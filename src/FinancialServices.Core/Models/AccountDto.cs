namespace FinancialServices.Core.Models;

/// <summary>
/// Read model returned to API clients.
/// Keeps external responses decoupled from EF entities.
/// </summary>
public sealed class AccountDto
{
    // Persistent identifier.
    public int Id { get; init; }

    // Customer-facing account owner name.
    public required string CustomerName { get; init; }

    // Unique account number.
    public required string AccountNumber { get; init; }

    // Current account balance.
    public decimal Balance { get; init; }

    // UTC creation timestamp.
    public DateTime CreatedUtc { get; init; }
}
