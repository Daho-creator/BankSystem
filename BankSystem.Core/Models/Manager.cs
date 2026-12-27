using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace BankSystem.Models;

public class Manager : StaffMember
{
    public override StaffRole Role => StaffRole.Manager;

    public Manager()
    {
    }

    public Manager(string fullName, string phone, string email, string staffNumber)
        : base(fullName, phone, email, staffNumber)
    {
    }

    public bool ReviewCreditAccount(CreditAccount creditAccount)
    {
        return !creditAccount.GetApprovalStatus() && creditAccount.GetRequestedAmount() > 0;
    }

    public void ApproveCredit(CreditAccount creditAccount)
    {
        creditAccount.Approve(this);
    }

    public void RejectCredit(CreditAccount creditAccount, string reason)
    {
        creditAccount.Reject(this, reason);
    }
}
