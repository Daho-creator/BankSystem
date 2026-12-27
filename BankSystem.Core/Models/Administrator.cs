using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace BankSystem.Models;

public class Administrator : StaffMember
{
    public override StaffRole Role => StaffRole.Administrator;

    public Administrator()
    {
    }

    public Administrator(string fullName, string phone, string email, string staffNumber)
        : base(fullName, phone, email, staffNumber)
    {
    }

    public void FreezeAccount(Account account, string reason)
    {
        account.Freeze(reason);
    }

    public void UnfreezeAccount(Account account)
    {
        account.Unfreeze();
    }

    public Account? GetClientAccount(Client client, string accountId)
    {
        return client.GetAccounts().FirstOrDefault(a => a.GetId() == accountId);
    }

    public List<Account> GetClientAccounts(Client client)
    {
        return client.GetAccounts();
    }
}
