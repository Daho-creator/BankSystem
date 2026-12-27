namespace BankSystem.ViewModels;

public sealed class ClientRow
{
    public string Id { get; init; } = "";
    public string FullName { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Email { get; init; } = "";
    public string PassportData { get; init; } = "";
    public DateTime CreatedAt { get; init; }
}

public sealed class StaffRow
{
    public string Id { get; init; } = "";
    public string Role { get; init; } = "";
    public string FullName { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Email { get; init; } = "";
    public string StaffNumber { get; init; } = "";
    public DateTime CreatedAt { get; init; }
}

public sealed class AccountRow
{
    public string Id { get; init; } = "";
    public string AccountType { get; init; } = "";
    public string Currency { get; init; } = "";
    public float Balance { get; init; }
    public bool IsActive { get; init; }
    public bool IsFrozen { get; init; }
    public string FreezeReason { get; init; } = "";
    public string OwnerId { get; init; } = "";
    public string InterestRateDisplay { get; init; } = "—";
    public string RateInfo { get; init; } = "";

    public string DisplayLine
    {
        get
        {
            var status = IsFrozen ? " · заморожен" : IsActive ? "" : " · неактивен";
            var rate = InterestRateDisplay == "—" ? "" : $" · {InterestRateDisplay}";
            return $"{AccountType} · {Currency} · {Balance:N2}{rate} · {Id}{status}";
        }
    }
}

public sealed class CreditApplicationRow
{
    public string AccountId { get; init; } = "";
    public string ClientId { get; init; } = "";
    public string ClientName { get; init; } = "";
    public string ClientPhone { get; init; } = "";
    public float RequestedAmount { get; init; }
    public string Currency { get; init; } = "";
    public float InterestRatePercent { get; init; }
    public DateTime CreatedAt { get; init; }

    public string DisplayLine =>
        $"{ClientName} · {RequestedAmount:N0} {Currency} · {InterestRatePercent:F1}% · {CreatedAt:g}";
}

public sealed class TransactionRow
{
    public string Id { get; init; } = "";
    public string Type { get; init; } = "";
    public float Amount { get; init; }
    public string Status { get; init; } = "";
    public DateTime Timestamp { get; init; }
    public string? FromAccountId { get; init; }
    public string? ToAccountId { get; init; }
    public string Description { get; init; } = "";

    public string DisplayLine =>
        $"{Timestamp:g} · {Type} · {Amount:N2} · {Status}";
}

public sealed class StaffNumberRow
{
    public string Number { get; init; } = "";
    public string Role { get; init; } = "";
    public string Status { get; init; } = "";
    public DateTime IssuedAt { get; init; }

    public string DisplayLine =>
        $"{Number} · {Role} · {Status} · {IssuedAt:g}";
}
