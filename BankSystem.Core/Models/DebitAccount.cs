using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace BankSystem.Models;

public class DebitAccount : BalanceAccount
{
    private string? _cardNumber;
    private DateTime? _cardExpiry;
    private bool _isCardBlocked;

    public DebitAccount()
    {
    }

    public DebitAccount(string currency, Client owner) : base(currency, owner)
    {
    }

    public override bool CanWithdraw(float amount)
    {
        return !_isCardBlocked && base.CanWithdraw(amount);
    }

    public void IssueCard()
    {
        _cardNumber = $"{Random.Shared.NextInt64(1000_0000_0000_0000, 9999_9999_9999_9999)}";
        _cardExpiry = DateTime.UtcNow.AddYears(4);
        _isCardBlocked = false;
    }

    public void BlockCard()
    {
        _isCardBlocked = true;
    }
}
