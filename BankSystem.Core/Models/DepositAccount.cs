using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System;
namespace BankSystem.Models;

public class DepositAccount : BalanceAccount
{
    private float _interestRate;
    private DateTime _expiryDate;

    public DepositAccount()
    {
    }

    public DepositAccount(string currency, Client owner, float interestRate, DateTime expiryDate) : base(currency, owner)
    {
        _interestRate = interestRate;
        _expiryDate = expiryDate;
    }

    public override Transaction Withdraw(float amount)
    {
        if (!IsExpired())
        {
            var failedTransaction = new Transaction(amount, "withdraw", this, null, "Deposit is not expired yet");
            failedTransaction.Execute();
            return failedTransaction;
        }

        return base.Withdraw(amount);
    }

    public Transaction CloseDeposit()
    {
        if (!IsExpired())
        {
            var failedTransaction = new Transaction(0, "withdraw", this, null, "Deposit cannot be closed before expiry");
            failedTransaction.Execute();
            return failedTransaction;
        }

        return Withdraw(Balance);
    }

    public float GetInterestRate() => _interestRate;

    public float GetInterestRatePercent() => _interestRate * 100f;

    public DateTime GetExpiryDate() => _expiryDate;

    public bool IsExpired()
    {
        return DateTime.UtcNow >= _expiryDate;
    }

    public override bool CanWithdraw(float amount)
    {
        return IsExpired() && base.CanWithdraw(amount);
    }
}
