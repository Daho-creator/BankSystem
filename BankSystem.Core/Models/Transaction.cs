using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace BankSystem.Models;

public class Transaction : Entity
{
    private float _amount;
    private string _type = string.Empty;
    private string _status = "Pending";
    private string _description = string.Empty;

    public DateTime Timestamp { get; private set; }
    public string? FromAccountId { get; private set; }
    public string? ToAccountId { get; private set; }
    public Account? FromAccount { get; private set; }
    public Account? ToAccount { get; private set; }

    public Transaction()
    {
        Timestamp = DateTime.UtcNow;
    }

    public Transaction(float amount, string type, Account? fromAccount, Account? toAccount = null, string description = "")
    {
        _amount = amount;
        _type = type;
        FromAccount = fromAccount;
        ToAccount = toAccount;
        FromAccountId = fromAccount?.Id;
        ToAccountId = toAccount?.Id;
        _description = description;
        Timestamp = DateTime.UtcNow;
        _status = "Pending";
    }

    ~Transaction()
    {
    }

    public bool Execute()
    {
        if (_status != "Pending" || _amount <= 0)
        {
            return false;
        }

        bool success = _type.ToLowerInvariant() switch
        {
            "deposit" => ExecuteDeposit(),
            "withdraw" => ExecuteWithdraw(),
            "transfer" => ExecuteTransfer(),
            _ => false
        };

        _status = success ? "Completed" : "Failed";
        return success;
    }

    public bool Cancel()
    {
        if (_status != "Pending")
        {
            return false;
        }

        _status = "Cancelled";
        return true;
    }

    public string GetReceipt()
    {
        return $"{Id} | {_type} | {_amount:F2} | {_status} | {Timestamp:O}";
    }

    public string GetTransactionId() => Id;

    public float GetAmount() => _amount;

    public new string GetType() => _type;

    public DateTime GetTimestamp() => Timestamp;

    public string GetStatus() => _status;

    public string GetDescription() => _description;

    private bool ExecuteDeposit()
    {
        if (ToAccount is null || !ToAccount.CanAcceptOperations())
        {
            return false;
        }

        ToAccount.Credit(_amount);
        return true;
    }

    private bool ExecuteWithdraw()
    {
        if (FromAccount is null || !FromAccount.CanAcceptOperations())
        {
            return false;
        }

        return FromAccount.Debit(_amount);
    }

    private bool ExecuteTransfer()
    {
        if (FromAccount is null || ToAccount is null)
        {
            return false;
        }

        if (!FromAccount.CanAcceptOperations() || !ToAccount.CanAcceptOperations())
        {
            return false;
        }

        if (!FromAccount.Debit(_amount))
        {
            return false;
        }

        ToAccount.Credit(_amount);
        return true;
    }
}
