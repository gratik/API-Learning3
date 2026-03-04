namespace FinancialServices.Core.Models;

public enum AccountErrorCode
{
    Unknown = 0,
    Validation = 1,
    NotFound = 2,
    InsufficientFunds = 3,
    Conflict = 4
}

/// <summary>
/// Standard success/failure envelope for account service operations.
/// </summary>
public sealed class AccountOperationResult
{
    // True when the service operation completed successfully.
    public bool Success { get; init; }

    // Error message when Success is false.
    public string? Error { get; init; }

    // Machine-readable error classification for HTTP mapping.
    public AccountErrorCode ErrorCode { get; init; } = AccountErrorCode.Unknown;

    // Returned account payload when Success is true.
    public AccountDto? Account { get; init; }

    // Factory helper for unsuccessful operations.
    public static AccountOperationResult Failed(AccountErrorCode errorCode, string error) => new()
    {
        Success = false,
        ErrorCode = errorCode,
        Error = error
    };

    // Factory helper for successful operations.
    public static AccountOperationResult Succeeded(AccountDto account) => new()
    {
        Success = true,
        Account = account
    };
}
