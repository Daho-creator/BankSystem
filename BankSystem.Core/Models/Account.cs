namespace BankSystem.Models;

using System;

/// <summary>Базовый счёт: метаданные, статус и история операций.</summary>
public abstract class Account : Entity
{
    private readonly List<Transaction> _transactions = [];

    public string Currency { get; protected set; } = string.Empty;
    public Client Owner { get; protected set; } = null!;
    public string OwnerId { get; protected set; } = string.Empty;
    protected DateTime OpenedDate { get; set; }

    public bool IsActive { get; private set; } = true;
    public bool IsFrozen { get; private set; }
    public string FreezeReason { get; private set; } = string.Empty;

    public IReadOnlyList<Transaction> Transactions => _transactions;

    public abstract float Balance { get; }
    public abstract bool CanWithdraw(float amount);
    public abstract Transaction Deposit(float amount);
    public abstract Transaction Withdraw(float amount);

    protected Account()
    {
    }

    protected Account(string currency, Client owner)
    {
        Currency = currency;
        Owner = owner;
        OwnerId = owner.Id;
        OpenedDate = DateTime.UtcNow;
        IsActive = true;
    }

    public bool CanAcceptOperations() => IsActive && !IsFrozen;

    public void Freeze(string reason)
    {
        IsFrozen = true;
        FreezeReason = reason;
    }

    public void Unfreeze()
    {
        IsFrozen = false;
        FreezeReason = string.Empty;
    }

    public virtual bool Close(string reason)
    {
        if (!IsActive)
        {
            return false;
        }

        IsActive = false;
        return true;
    }

    public void RecordTransaction(Transaction transaction) => _transactions.Add(transaction);

    public bool Debit(float amount) => TryDebit(amount);

    public void Credit(float amount) => AddCredit(amount);

    protected abstract bool TryDebit(float amount);

    protected abstract void AddCredit(float amount);

    protected static Transaction FailedTransaction(
        float amount,
        string type,
        Account? from,
        Account? to,
        string description)
    {
        var transaction = new Transaction(amount, type, from, to, description);
        transaction.Execute();
        return transaction;
    }
}
