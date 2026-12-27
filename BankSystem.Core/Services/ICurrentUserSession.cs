using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BankSystem.Models;

namespace BankSystem.Services;

public interface ICurrentUserSession
{
    string? UserId { get; }
    UserRole? Role { get; }
    bool IsSignedIn { get; }
    void SignIn(string userId, UserRole role);
    void SignOut();
}