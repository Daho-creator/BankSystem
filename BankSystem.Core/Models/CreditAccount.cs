using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace BankSystem.Models;

using System;
public class CreditAccount : Account
{
    private float _creditLimit;
    private float _debt;
    private float _interestRate;
    private DateTime _paymentDueDate;
    private float _requestedAmount;
    private bool _isApproved;
    private bool _isRejected;
    private Manager? _approvedBy;
    private float _surplusBalance;
    public string? ApprovedById { get; private set; }

    public CreditAccount()
    {
    }

    public CreditAccount(string currency, Client owner, float requestedAmount, float interestRate) : base(currency, owner)
    {
        _requestedAmount = requestedAmount;
        _creditLimit = requestedAmount;
        _interestRate = interestRate;
        _paymentDueDate = DateTime.UtcNow.AddMonths(1);
    }

    public override float Balance => _isApproved ? GetAvailableCredit() : 0f;

    public override bool CanWithdraw(float amount)
    {
        return CanAcceptOperations() && _isApproved && amount > 0 && _debt + amount <= _creditLimit;
    }

    public override Transaction Deposit(float amount)
    {
        // Логика погашения долга (бывшая RepayDebt)
        if (_debt > 0 && DateTime.UtcNow > _paymentDueDate)
        {
            _debt += _debt * (_interestRate / 12f);
        }

        var transaction = new Transaction(amount, "deposit", null, this);
        if (transaction.Execute())
        {
            RecordTransaction(transaction);
            _paymentDueDate = DateTime.UtcNow.AddMonths(1);
        }

        return transaction;
    }

    public override Transaction Withdraw(float amount)
    {
        if (!_isApproved)
        {
            return FailedTransaction(amount, "withdraw", this, null, "Credit account is not approved");
        }

        if (!CanWithdraw(amount))
        {
            return FailedTransaction(amount, "withdraw", this, null, "Credit limit exceeded");
        }

        _debt += amount;
        var transaction = new Transaction(amount, "withdraw", this, null);
        if (transaction.Execute())
        {
            RecordTransaction(transaction);
            _paymentDueDate = DateTime.UtcNow.AddMonths(1);
        }

        return transaction;
    }

    protected override bool TryDebit(float amount)
    {
        if (!CanWithdraw(amount))
        {
            return false;
        }

        _debt += amount;
        return true;
    }

    protected override void AddCredit(float amount)
    {
        if (amount <= 0)
        {
            return;
        }

        var repaid = Math.Min(_debt, amount);
        _debt -= repaid;

        var rest = amount - repaid;
        if (rest > 0)
        {
            _surplusBalance += rest;
        }
    }

    // ✅ Специфичные методы CreditAccount
    public float GetDebt() => _debt;

    public float GetAvailableCredit() => _creditLimit - _debt;

    public Transaction RepayDebt(float amount)
    {
        // Перенаправляем на Deposit
        return Deposit(amount);
    }

    public void Approve(Manager manager)
    {
        _isApproved = true;
        _approvedBy = manager;
        ApprovedById = manager.Id;
        _creditLimit = _requestedAmount;
    }

    public void Reject(Manager manager, string reason)
    {
        _isApproved = false;
        _isRejected = true;
        _approvedBy = manager;
        ApprovedById = manager.Id;
    }

    public bool GetApprovalStatus() => _isApproved;

    public bool GetIsRejected() => _isRejected;

    public bool IsPendingApproval() => !_isApproved && !_isRejected;

    public float GetInterestRate() => _interestRate;

    public float GetInterestRatePercent() => _interestRate * 100f;

    public float GetRequestedAmount() => _requestedAmount;
}