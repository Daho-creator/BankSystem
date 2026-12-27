using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BankSystem.Configuration;

namespace BankSystem.Models;

public class Client : Person
{
    private string _passportData = string.Empty;
    public List<Account> Accounts { get; private set; } = [];

    public Client()
    {
    }

    internal void RestorePassport(string passportData)
    {
        _passportData = passportData?.Trim() ?? "";
    }

    public Client(string fullName, string phone, string email, string passportData)
        : base(fullName, phone, email)
    {
        _passportData = ValidatePassport(passportData);
    }

    private static string ValidatePassport(string? value)
    {
        var trimmed = RequireText(value, "Паспорт");
        if (trimmed.Length > RegistrationFieldLimits.Passport)
        {
            throw new InvalidOperationException(
                $"Паспорт: не более {RegistrationFieldLimits.Passport} символов.");
        }

        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        if (!System.Text.RegularExpressions.Regex.IsMatch(digits, @"^\d{10}$"))
        {
            throw new InvalidOperationException("Паспорт РФ: 10 цифр (серия и номер), например 1234 567890.");
        }

        return $"{digits[..4]} {digits[4..]}";
    }

    public string GetPassportData() => _passportData;

    public List<Account> GetAccounts() => [.. Accounts];

    public bool AddAccount(Account account)
    {
        if (Accounts.Contains(account))
        {
            return false;
        }

        Accounts.Add(account);
        return true;
    }

    public bool CloseAccount(int accountId, string reason)
    {
        var account = Accounts.FirstOrDefault(a => ParseNumericId(a.GetId()) == accountId);
        return account is not null && account.Close(reason);
    }

    public bool CloseAccount(string accountId, string reason)
    {
        var account = Accounts.FirstOrDefault(a => a.GetId() == accountId);
        return account is not null && account.Close(reason);
    }

    public bool RemoveAccount(string accountId)
    {
        var account = Accounts.FirstOrDefault(a => a.GetId() == accountId);
        return account is not null && Accounts.Remove(account);
    }

    public float GetTotalBalance()
    {
        return Accounts.Where(a => a.IsActive).Sum(a => a.Balance);
    }

    public DebitAccount OpenDebitAccount(string currency)
    {
        var account = new DebitAccount(currency, this);
        Accounts.Add(account);
        return account;
    }

    public DepositAccount OpenDepositAccount(string currency, float rate, DateTime expiry)
    {
        var account = new DepositAccount(currency, this, rate, expiry);
        Accounts.Add(account);
        return account;
    }

    public CreditAccount ApplyForCreditAccount(float amount, string currency, float interestRate)
    {
        var account = new CreditAccount(currency, this, amount, interestRate);
        Accounts.Add(account);
        return account;
    }

    public Transaction Transfer(Account from, Account to, float amount)
    {
        if (from.Owner.Id != Id || to.Owner.Id != Id)
        {
            throw new InvalidOperationException("Both accounts must belong to the same client.");
        }

        if (from.Currency != to.Currency)
        {
            throw new InvalidOperationException("Currency mismatch between source and destination accounts.");
        }

        var transaction = new Transaction(amount, "transfer", from, to);
        if (transaction.Execute())
        {
            from.RecordTransaction(transaction);
            to.RecordTransaction(transaction);
        }

        return transaction;
    }

    public Transaction DepositToAccount(Account account, float amount)
    {
        return account.Deposit(amount);
    }

    public Transaction WithdrawFromAccount(Account account, float amount)
    {
        return account.Withdraw(amount);
    }

    private static int ParseNumericId(string rawId)
    {
        var parts = rawId.Split('-', StringSplitOptions.RemoveEmptyEntries);
        var numeric = new string(parts.LastOrDefault(string.Empty).Where(char.IsDigit).ToArray());
        return int.TryParse(numeric, out var value) ? value : -1;
    }
}
