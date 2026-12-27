using System.Text;
using BankSystem.Data;
using BankSystem.Models;

namespace BankSystem.Services;

internal static class BankDomainHelpers
{
    public static void EnsureCreditAccessible(Account account)
    {
        if (account is not CreditAccount credit)
        {
            return;
        }

        if (credit.IsPendingApproval())
        {
            throw new InvalidOperationException("Кредитный счёт ожидает решения менеджера и пока недоступен.");
        }

        if (credit.GetIsRejected())
        {
            throw new InvalidOperationException("Заявка на кредит отклонена.");
        }
    }

    public static void EnsureAccountIsOperable(Account account, string operationName)
    {
        if (!account.IsActive)
        {
            throw new InvalidOperationException($"Нельзя выполнить «{operationName}»: счёт закрыт.");
        }

        if (account.IsFrozen)
        {
            throw new InvalidOperationException("Счёт заморожен администратором. Операции недоступны.");
        }
    }

    public static void EnsureEnoughFundsForWithdraw(Account account, float amount)
    {
        if (account is CreditAccount)
        {
            throw new InvalidOperationException("С кредитного счёта снятие и переводы недоступны.");
        }

        if (account.Balance < amount)
        {
            throw new InvalidOperationException("Недостаточно средств на счёте.");
        }
    }

    public static InvalidOperationException BuildOperationFailure(Account account, float amount, string operationName)
    {
        if (account.IsFrozen)
        {
            return new InvalidOperationException("Счёт заморожен администратором. Операции недоступны.");
        }

        if (!account.IsActive)
        {
            return new InvalidOperationException($"Нельзя выполнить «{operationName}»: счёт закрыт.");
        }

        if (account is CreditAccount)
        {
            return new InvalidOperationException("С кредитного счёта снятие и переводы недоступны.");
        }

        if (account.Balance < amount && operationName is "снятие" or "перевод")
        {
            return new InvalidOperationException("Недостаточно средств на счёте.");
        }

        return new InvalidOperationException($"Операция «{operationName}» не выполнена.");
    }

    public static string NormalizePhoneForLookup(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException("Введите номер телефона.");
        }

        var digitsBuilder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (char.IsDigit(ch))
            {
                digitsBuilder.Append(ch);
            }
        }

        var digits = digitsBuilder.ToString();
        if (digits.Length == 11 && digits[0] == '8')
        {
            digits = "7" + digits[1..];
        }

        if (digits.Length == 10 && digits[0] == '9')
        {
            digits = "7" + digits;
        }

        if (digits.Length is < 10 or > 15)
        {
            throw new InvalidOperationException("Некорректный номер телефона.");
        }

        return "+" + digits;
    }

    public static string? TryNormalizePhoneForLookup(string? value)
    {
        try
        {
            return NormalizePhoneForLookup(value);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public static Client GetClient(BankStore store, string clientId)
    {
        return store.Clients.SingleOrDefault(c => c.Id == clientId)
            ?? throw new InvalidOperationException($"Клиент '{clientId}' не найден.");
    }

    public static Account GetAccount(BankStore store, string accountId)
    {
        return store.Clients
            .SelectMany(c => c.GetAccounts())
            .SingleOrDefault(a => a.Id == accountId)
            ?? throw new InvalidOperationException($"Счёт '{accountId}' не найден.");
    }

    public static CreditAccount? FindCreditAccount(BankStore store, string accountId)
    {
        return store.Clients
            .SelectMany(c => c.GetAccounts())
            .OfType<CreditAccount>()
            .SingleOrDefault(a => a.Id == accountId);
    }
}
