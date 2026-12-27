using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BankSystem.Models;

namespace BankSystem.Services;

public interface IAuthService
{
    void SignInClient(string clientId);
    void SignInStaff(string staffId, StaffRole role);
    void SignOut();
    ICurrentUserSession GetSession();
}