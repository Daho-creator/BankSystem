using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System;
namespace BankSystem.Services;

public sealed class BankRateInfo
{
    public decimal KeyRatePercent { get; init; }
    public float CreditAnnualRate { get; init; }
    public float DepositAnnualRate { get; init; }
    public string Currency { get; init; } = "";
}

public interface IBankRateService
{
    Task<float> GetCreditAnnualRateAsync(string currency, CancellationToken cancellationToken = default);
    Task<float> GetDepositAnnualRateAsync(string currency, CancellationToken cancellationToken = default);
    Task<BankRateInfo> GetRateInfoAsync(string currency, CancellationToken cancellationToken = default);
}