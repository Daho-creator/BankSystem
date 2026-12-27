using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BankSystem.Models;

namespace BankSystem.Services;

public sealed class CurrentUserSession : ICurrentUserSession
{
    public string? UserId { get; private set; }
    public UserRole? Role { get; private set; }
    public bool IsSignedIn => UserId is not null && Role is not null;

    public void SignIn(string userId, UserRole role)
    {
        UserId = userId;
        Role = role;
    }

    public void SignOut()
    {
        UserId = null;
        Role = null;
    }
}
