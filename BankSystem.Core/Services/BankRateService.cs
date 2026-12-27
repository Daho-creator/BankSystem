using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BankSystem.Configuration;
using System;
namespace BankSystem.Services;

public sealed class BankRateService : IBankRateService
{
    private readonly ICbrKeyRateProvider _cbrKeyRateProvider;

    public BankRateService(ICbrKeyRateProvider cbrKeyRateProvider)
    {
        _cbrKeyRateProvider = cbrKeyRateProvider;
    }

    public async Task<float> GetCreditAnnualRateAsync(string currency, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeCurrency(currency);
        if (normalized == "RUB")
        {
            var keyRate = await _cbrKeyRateProvider.GetCurrentKeyRatePercentAsync(cancellationToken);
            return (float)(keyRate / 100m + (decimal)BankRates.RubCreditSpread);
        }

        return BankRates.GetFixedCreditAnnualRate(normalized);
    }

    public async Task<float> GetDepositAnnualRateAsync(string currency, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeCurrency(currency);
        if (normalized == "RUB")
        {
            var keyRate = await _cbrKeyRateProvider.GetCurrentKeyRatePercentAsync(cancellationToken);
            var depositPercent = Math.Max(0m, keyRate - BankRates.RubDepositSpreadPercent);
            return (float)(depositPercent / 100m);
        }

        return BankRates.GetFixedDepositAnnualRate(normalized);
    }

    public async Task<BankRateInfo> GetRateInfoAsync(string currency, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeCurrency(currency);
        var keyRate = normalized == "RUB"
            ? await _cbrKeyRateProvider.GetCurrentKeyRatePercentAsync(cancellationToken)
            : 0m;

        return new BankRateInfo
        {
            Currency = normalized,
            KeyRatePercent = keyRate,
            CreditAnnualRate = await GetCreditAnnualRateAsync(normalized, cancellationToken),
            DepositAnnualRate = await GetDepositAnnualRateAsync(normalized, cancellationToken)
        };
    }

    private static string NormalizeCurrency(string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new InvalidOperationException("Укажите валюту.");
        }

        var normalized = currency.Trim().ToUpperInvariant();
        if (!BankRates.SupportedCurrencies.Contains(normalized))
        {
            throw new InvalidOperationException(
                $"Допустимые валюты: {string.Join(", ", BankRates.SupportedCurrencies)}.");
        }

        return normalized;
    }
}