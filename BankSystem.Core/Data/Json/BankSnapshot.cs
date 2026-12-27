using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json.Serialization;

namespace BankSystem.Data.Json;

public sealed class BankSnapshot
{
    public List<ClientSnapshot> Clients { get; set; } = [];
    public List<StaffSnapshot> Managers { get; set; } = [];
    public List<StaffSnapshot> Administrators { get; set; } = [];
}

public sealed class ClientSnapshot
{
    public string Id { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string PassportData { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public List<AccountSnapshot> Accounts { get; set; } = [];
}

public sealed class StaffSnapshot
{
    public string Id { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string StaffNumber { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "accountType")]
[JsonDerivedType(typeof(DebitAccountSnapshot), "debit")]
[JsonDerivedType(typeof(DepositAccountSnapshot), "deposit")]
[JsonDerivedType(typeof(CreditAccountSnapshot), "credit")]
public abstract class AccountSnapshot
{
    public string Id { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string Currency { get; set; } = "";
    public float Balance { get; set; }
    public bool IsActive { get; set; }
    public bool IsFrozen { get; set; }
    public string FreezeReason { get; set; } = "";
    public DateTime OpenedDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<TransactionSnapshot> Transactions { get; set; } = [];
}

public sealed class DebitAccountSnapshot : AccountSnapshot;

public sealed class DepositAccountSnapshot : AccountSnapshot
{
    public float Rate { get; set; }
    public DateTime Expiry { get; set; }
}

public sealed class CreditAccountSnapshot : AccountSnapshot
{
    public float CreditLimit { get; set; }
    public float Debt { get; set; }
    public float InterestRate { get; set; }
    public DateTime PaymentDueDate { get; set; }
    public float RequestedAmount { get; set; }
    public bool IsApproved { get; set; }
    public bool IsRejected { get; set; }
    public string? ApprovedById { get; set; }
}

public sealed class TransactionSnapshot
{
    public string Id { get; set; } = "";
    public float Amount { get; set; }
    public string Type { get; set; } = "";
    public string Status { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime Timestamp { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? FromAccountId { get; set; }
    public string? ToAccountId { get; set; }
}
