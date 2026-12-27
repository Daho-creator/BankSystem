using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace BankSystem.Models;

using System;
public sealed class CreditApplicationInfo
{
    public string AccountId { get; init; } = "";
    public string ClientId { get; init; } = "";
    public string ClientName { get; init; } = "";
    public string ClientPhone { get; init; } = "";
    public float RequestedAmount { get; init; }
    public string Currency { get; init; } = "";
    public float InterestRatePercent { get; init; }
    public DateTime CreatedAt { get; init; }
}
