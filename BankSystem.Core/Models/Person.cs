using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Text.RegularExpressions;
using BankSystem.Configuration;

namespace BankSystem.Models;

public abstract class Person : Entity
{
    private static readonly Regex FullNameWordPattern = new(@"^[\p{L}][\p{L}\-'.]*$", RegexOptions.Compiled);
    private static readonly Regex EmailPattern = new(
        @"^[a-z0-9._%+\-]+@[a-z0-9.\-]+\.[a-z]{2,}$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string FullName { get; protected set; } = string.Empty;
    public string Phone { get; protected set; } = string.Empty;
    public string Email { get; protected set; } = string.Empty;

    protected Person()
    {
    }

    protected Person(string fullName, string phone, string email)
    {
        FullName = ValidateFullName(fullName);
        Phone = ValidatePhone(phone);
        Email = ValidateEmail(email);
    }

    public string GetFullName() => FullName;

    public void SetFullName(string name) => FullName = ValidateFullName(name);

    public string GetPhone() => Phone;

    public void SetPhone(string phone) => Phone = ValidatePhone(phone);

    public string GetEmail() => Email;

    public void SetEmail(string email) => Email = ValidateEmail(email);

    /// <summary>Восстановление из JSON без повторной валидации (старые записи могут быть некорректны).</summary>
    internal void RestoreProfile(string fullName, string phone, string email)
    {
        FullName = fullName?.Trim() ?? "";
        Phone = phone?.Trim() ?? "";
        Email = email?.Trim() ?? "";
    }

    protected static string ValidateFullName(string? value)
    {
        var trimmed = RequireText(value, "ФИО");
        trimmed = Regex.Replace(trimmed.Replace('\u00A0', ' '), @"\s+", " ").Trim();

        if (trimmed.Length < 2 || trimmed.Length > RegistrationFieldLimits.FullName)
        {
            throw new InvalidOperationException($"ФИО: от 2 до {RegistrationFieldLimits.FullName} символов.");
        }

        var words = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            throw new InvalidOperationException("Поле «ФИО» обязательно.");
        }

        foreach (var word in words)
        {
            if (!FullNameWordPattern.IsMatch(word))
            {
                throw new InvalidOperationException(
                    "ФИО может содержать только буквы, пробелы, дефисы, точки и апостроф.");
            }
        }

        if (trimmed.Any(char.IsDigit))
        {
            throw new InvalidOperationException("ФИО: цифры не допускаются.");
        }

        return trimmed;
    }

    protected static string ValidatePhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException("Поле «Телефон» обязательно.");
        }

        if (value.Trim().Length > RegistrationFieldLimits.Phone)
        {
            throw new InvalidOperationException(
                $"Телефон: не более {RegistrationFieldLimits.Phone} символов.");
        }

        if (value.Any(char.IsLetter))
        {
            throw new InvalidOperationException("Телефон: допускаются только цифры.");
        }

        return NormalizePhoneInput(value);
    }

    /// <summary>Извлекает цифры и приводит номер к формату E.164 (+XXXXXXXXXXX).</summary>
    private static string NormalizePhoneInput(string input)
    {
        var digits = ExtractAsciiDigits(input);
        if (digits.Length == 0)
        {
            throw new InvalidOperationException(
                "Телефон: введите номер цифрами, например +79001234567, 89001234567 или 9001234567.");
        }

        if (digits[0] == '0')
        {
            throw new InvalidOperationException("Телефон: номер не может начинаться с 0.");
        }

        // 89001234567 → 79001234567
        if (digits.Length == 11 && digits[0] == '8')
        {
            digits = "7" + digits[1..];
        }

        // 9001234567 → 79001234567
        if (digits.Length == 10 && digits[0] == '9')
        {
            digits = "7" + digits;
        }

        if (digits.Length is < 10 or > 15)
        {
            throw new InvalidOperationException(
                $"Телефон: в номере {digits.Length} цифр. Нужно 10–11 для РФ или 10–15 для международного.");
        }

        return "+" + digits;
    }

    protected static string ValidateEmail(string? value)
    {
        var trimmed = RequireText(value, "Email").Trim();
        var normalized = trimmed.ToLowerInvariant();

        if (normalized.Length > RegistrationFieldLimits.Email)
        {
            throw new InvalidOperationException(
                $"Email: не более {RegistrationFieldLimits.Email} символов.");
        }

        if (!EmailPattern.IsMatch(normalized))
        {
            throw new InvalidOperationException("Укажите корректный email (например user@bank.ru).");
        }

        return normalized;
    }

    protected static string RequireText(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"Поле «{fieldName}» обязательно.");
        }

        return value.Trim();
    }

    private static string ExtractAsciiDigits(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (ch is >= '0' and <= '9')
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }
}
