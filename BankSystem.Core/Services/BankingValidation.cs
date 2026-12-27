using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using BankSystem.Configuration;
using BankSystem.Models;

namespace BankSystem.Services;

public static class BankingValidation
{
    private const float MinAmount = 0.01f;
    private const float MaxAmount = 100_000_000f;

    public static string ValidateCurrency(string? currency)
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

    public static string ValidateAccountType(string? accountType)
    {
        if (string.IsNullOrWhiteSpace(accountType))
        {
            throw new InvalidOperationException("Укажите тип счёта.");
        }

        var normalized = accountType.Trim().ToLowerInvariant();
        if (normalized is not ("debit" or "deposit" or "credit"))
        {
            throw new InvalidOperationException("Тип счёта: debit, deposit или credit.");
        }

        return normalized;
    }

    public static void ValidateOperationAmount(float amount)
    {
        if (amount < MinAmount || amount > MaxAmount)
        {
            throw new InvalidOperationException($"Сумма: от {MinAmount} до {MaxAmount:N0}.");
        }

        if (Math.Round(amount, 2) != amount)
        {
            throw new InvalidOperationException("Сумма: не более 2 знаков после запятой.");
        }
    }

    public static void ValidateCreditAmount(float amount)
    {
        ValidateOperationAmount(amount);
        if (amount < 1000f || amount > 50_000_000f)
        {
            throw new InvalidOperationException("Сумма кредита: от 1 000 до 50 000 000.");
        }
    }

    public static string ValidateReason(string? reason, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new InvalidOperationException($"Поле «{fieldName}» обязательно.");
        }

        var trimmed = reason.Trim();
        if (trimmed.Length < 5 || trimmed.Length > 500)
        {
            throw new InvalidOperationException($"{fieldName}: от 5 до 500 символов.");
        }

        return trimmed;
    }

    public static string ValidateLoginId(string? id, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new InvalidOperationException("Укажите ID для входа.");
        }

        var trimmed = id.Trim().ToUpperInvariant();
        if (!Regex.IsMatch(trimmed, @"^[A-Z]+-[0-9A-F]{12}$"))
        {
            throw new InvalidOperationException("Некорректный ID. Используйте ID, выданный при регистрации.");
        }

        var expectedPrefix = role switch
        {
            UserRole.Client => "CLIENT",
            UserRole.Manager => "MANAGER",
            UserRole.Administrator => "ADMINISTRATOR",
            _ => throw new InvalidOperationException("Неизвестная роль.")
        };

        if (!trimmed.StartsWith($"{expectedPrefix}-", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"ID не соответствует роли «{expectedPrefix}».");
        }

        return trimmed;
    }

    public static string RequireAccountId(string? accountId)
    {
        if (string.IsNullOrWhiteSpace(accountId))
        {
            throw new InvalidOperationException("Счёт не выбран.");
        }

        var trimmed = accountId.Trim();
        if (!Regex.IsMatch(trimmed, @"^[A-Z]+-[0-9A-F]{12}$"))
        {
            throw new InvalidOperationException("Некорректный ID счёта.");
        }

        return trimmed;
    }

    public static float ParseAmount(string? value, string fieldName = "Сумма")
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"Поле «{fieldName}» обязательно.");
        }

        var numeric = value.Trim().Replace(" ", "").Replace(',', '.');
        if (!float.TryParse(numeric, NumberStyles.Float, CultureInfo.InvariantCulture, out var amount))
        {
            throw new InvalidOperationException($"{fieldName}: введите число (например 100.50 или 100,50).");
        }

        ValidateOperationAmount(amount);
        return amount;
    }

    public static float ParseCreditAmount(string? value)
    {
        var amount = ParseAmount(value, "Сумма кредита");
        ValidateCreditAmount(amount);
        return amount;
    }

    public static string NormalizeAccountType(string? value) => ValidateAccountType(value);

    public static string NormalizeCurrency(string? value) => ValidateCurrency(value);
}
