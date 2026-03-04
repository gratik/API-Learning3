namespace FinancialServices.Core.Exceptions;

/// <summary>
/// Raised when an account number already exists and violates uniqueness.
/// </summary>
public sealed class DuplicateAccountNumberException(string accountNumber)
    : Exception($"Account number '{accountNumber}' already exists.")
{
    public string AccountNumber { get; } = accountNumber;
}
