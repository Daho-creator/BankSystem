using System;
using System.Collections.Generic;

namespace BankSystem.Configuration;

public static class BankRates
{
    public static readonly IReadOnlySet<string> SupportedCurrencies = new HashSet<string>(
        new[] { "RUB", "USD", "EUR", "GBP", "CNY" },
        StringComparer.OrdinalIgnoreCase);

    public const decimal RubCreditSpread = 0.04m;
    public const decimal RubDepositSpreadPercent = 2.0m;
    public const int DepositTermMonths = 12;

    public static DateTime GetDepositExpiryDate()
    {
        return DateTime.UtcNow.AddMonths(DepositTermMonths);
    }

    public static float GetFixedCreditAnnualRate(string currency)
    {
        return currency.ToUpperInvariant() switch
        {
            "USD" => 0.08f,
            "EUR" => 0.07f,
            "GBP" => 0.075f,
            "CNY" => 0.06f,
            _ => throw new InvalidOperationException($"Валюта '{currency}' не поддерживается для кредитов.")
        };
    }

    public static float GetFixedDepositAnnualRate(string currency)
    {
        return currency.ToUpperInvariant() switch
        {
            "USD" => 0.04f,
            "EUR" => 0.035f,
            "GBP" => 0.038f,
            "CNY" => 0.03f,
            _ => throw new InvalidOperationException($"Валюта '{currency}' не поддерживается для депозитов.")
        };
    }
}