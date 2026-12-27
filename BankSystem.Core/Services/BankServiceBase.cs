using BankSystem.Models;

namespace BankSystem.Services;

public abstract class BankServiceBase
{
    protected IBankRepository Repository { get; }
    protected ICurrentUserSession Session { get; }

    protected BankServiceBase(IBankRepository repository, ICurrentUserSession session)
    {
        Repository = repository;
        Session = session;
    }

    protected void EnsureClientAccess(string clientId)
    {
        if (Session.Role == UserRole.Client && Session.UserId != clientId)
        {
            throw new UnauthorizedAccessException("Клиент может работать только со своими данными.");
        }
    }

    protected void EnsureClientOwnsAccount(Account account)
    {
        if (Session.Role == UserRole.Client && account.OwnerId != Session.UserId)
        {
            throw new UnauthorizedAccessException("Счёт не принадлежит текущему клиенту.");
        }
    }
}
