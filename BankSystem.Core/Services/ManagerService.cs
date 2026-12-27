using BankSystem.Models;

namespace BankSystem.Services;

public sealed class ManagerService : BankServiceBase
{
    public ManagerService(IBankRepository repository, ICurrentUserSession session)
        : base(repository, session)
    {
    }

    public void ApproveCredit(string managerId, string creditAccountId)
    {
        UserAuthorization.EnsureActor(Session, managerId, UserRole.Manager);
        creditAccountId = BankingValidation.RequireAccountId(creditAccountId);

        var store = Repository.Load();
        var manager = store.Managers.SingleOrDefault(m => m.Id == managerId)
            ?? throw new InvalidOperationException($"Менеджер '{managerId}' не найден.");
        var creditAccount = BankDomainHelpers.FindCreditAccount(store, creditAccountId)
            ?? throw new InvalidOperationException($"Кредитный счёт '{creditAccountId}' не найден.");

        if (!creditAccount.IsPendingApproval())
        {
            throw new InvalidOperationException("Заявка уже обработана.");
        }

        manager.ApproveCredit(creditAccount);
        Repository.Save(store);
    }

    public void RejectCredit(string managerId, string creditAccountId, string reason)
    {
        UserAuthorization.EnsureActor(Session, managerId, UserRole.Manager);
        creditAccountId = BankingValidation.RequireAccountId(creditAccountId);
        reason = BankingValidation.ValidateReason(reason, "Причина отказа");

        var store = Repository.Load();
        var manager = store.Managers.SingleOrDefault(m => m.Id == managerId)
            ?? throw new InvalidOperationException($"Менеджер '{managerId}' не найден.");
        var creditAccount = BankDomainHelpers.FindCreditAccount(store, creditAccountId)
            ?? throw new InvalidOperationException($"Кредитный счёт '{creditAccountId}' не найден.");

        if (!creditAccount.IsPendingApproval())
        {
            throw new InvalidOperationException("Заявка уже обработана.");
        }

        manager.RejectCredit(creditAccount, reason);
        var owner = store.Clients.FirstOrDefault(c => c.Id == creditAccount.OwnerId);
        owner?.RemoveAccount(creditAccount.GetId());
        Repository.Save(store);
    }

    public List<CreditApplicationInfo> GetPendingCreditApplications()
    {
        UserAuthorization.EnsureRole(Session, UserRole.Manager);
        var store = Repository.Load();

        return store.Clients
            .SelectMany(client => client.GetAccounts()
                .OfType<CreditAccount>()
                .Where(c => c.IsPendingApproval())
                .Select(credit => new CreditApplicationInfo
                {
                    AccountId = credit.GetId(),
                    ClientId = client.GetId(),
                    ClientName = client.GetFullName(),
                    ClientPhone = client.GetPhone(),
                    RequestedAmount = credit.GetRequestedAmount(),
                    Currency = credit.Currency,
                    InterestRatePercent = credit.GetInterestRatePercent(),
                    CreatedAt = credit.GetCreatedAt()
                }))
            .OrderBy(a => a.CreatedAt)
            .ToList();
    }
}
