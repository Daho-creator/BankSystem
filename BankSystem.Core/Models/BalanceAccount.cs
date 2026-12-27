namespace BankSystem.Models;

/// <summary>Счёт с денежным балансом: дебетовый и депозитный.</summary>
public abstract class BalanceAccount : Account
{
    protected float BalanceCore { get; set; }

    protected BalanceAccount()
    {
    }

    protected BalanceAccount(string currency, Client owner)
        : base(currency, owner)
    {
    }

    public override float Balance => BalanceCore;

    public override Transaction Deposit(float amount)
    {
        if (!CanAcceptOperations())
        {
            return FailedTransaction(amount, "deposit", null, this, "Account is not available for operations");
        }

        var transaction = new Transaction(amount, "deposit", null, this);
        if (transaction.Execute())
        {
            RecordTransaction(transaction);
        }

        return transaction;
    }

    public override Transaction Withdraw(float amount)
    {
        if (!CanAcceptOperations())
        {
            return FailedTransaction(amount, "withdraw", this, null, "Account is not available for operations");
        }

        var transaction = new Transaction(amount, "withdraw", this, null);
        if (transaction.Execute())
        {
            RecordTransaction(transaction);
        }

        return transaction;
    }

    public override bool CanWithdraw(float amount)
    {
        return CanAcceptOperations() && amount > 0 && BalanceCore >= amount;
    }

    protected override bool TryDebit(float amount)
    {
        if (!CanWithdraw(amount))
        {
            return false;
        }

        BalanceCore -= amount;
        return true;
    }

    protected override void AddCredit(float amount)
    {
        BalanceCore += amount;
    }
}
