using BankSystem.Models;

namespace BankSystem.Services;

public sealed class AdministratorService : BankServiceBase
{
    public AdministratorService(IBankRepository repository, ICurrentUserSession session)
        : base(repository, session)
    {
    }

    public IReadOnlyList<string> IssueStaffNumbers(string administratorId, StaffRole role, int count)
    {
        UserAuthorization.EnsureActor(Session, administratorId, UserRole.Administrator);
        if (count is < 1 or > 20)
        {
            throw new InvalidOperationException("Можно выпустить от 1 до 20 табельных номеров за раз.");
        }

        var store = Repository.Load();
        _ = store.Administrators.SingleOrDefault(a => a.Id == administratorId)
            ?? throw new InvalidOperationException($"Администратор '{administratorId}' не найден.");

        var prefix = StaffMember.GetStaffNumberPrefix(role);
        var nextIndex = store.StaffNumberPool
            .Where(e => e.Number.StartsWith($"{prefix}-", StringComparison.OrdinalIgnoreCase))
            .Select(e => int.TryParse(e.Number[(prefix.Length + 1)..], out var value) ? value : 0)
            .DefaultIfEmpty(0)
            .Max();

        var issued = new List<string>(count);
        for (var i = 1; i <= count; i++)
        {
            var number = $"{prefix}-{nextIndex + i}";
            store.StaffNumberPool.Add(new StaffNumberEntry
            {
                Number = number,
                Role = role,
                IsUsed = false,
                IssuedAt = DateTime.UtcNow,
                IssuedByAdministratorId = administratorId
            });
            issued.Add(number);
        }

        Repository.Save(store);
        return issued;
    }

    public List<StaffNumberEntry> GetStaffNumberPool()
    {
        UserAuthorization.EnsureRole(Session, UserRole.Administrator);
        var store = Repository.Load();
        return store.StaffNumberPool
            .OrderBy(e => e.Role)
            .ThenBy(e => e.Number, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public void FreezeAccount(string administratorId, string accountId, string reason)
    {
        UserAuthorization.EnsureActor(Session, administratorId, UserRole.Administrator);
        accountId = BankingValidation.RequireAccountId(accountId);
        reason = BankingValidation.ValidateReason(reason, "Причина заморозки");

        var store = Repository.Load();
        var administrator = store.Administrators.SingleOrDefault(a => a.Id == administratorId)
            ?? throw new InvalidOperationException($"Администратор '{administratorId}' не найден.");
        var account = BankDomainHelpers.GetAccount(store, accountId);

        if (account.IsFrozen)
        {
            throw new InvalidOperationException("Счёт уже заморожен.");
        }

        administrator.FreezeAccount(account, reason);
        Repository.Save(store);
    }

    public void UnfreezeAccount(string administratorId, string accountId)
    {
        UserAuthorization.EnsureActor(Session, administratorId, UserRole.Administrator);
        accountId = BankingValidation.RequireAccountId(accountId);

        var store = Repository.Load();
        var administrator = store.Administrators.SingleOrDefault(a => a.Id == administratorId)
            ?? throw new InvalidOperationException($"Администратор '{administratorId}' не найден.");
        var account = BankDomainHelpers.GetAccount(store, accountId);

        if (!account.IsFrozen)
        {
            throw new InvalidOperationException("Счёт не заморожен.");
        }

        administrator.UnfreezeAccount(account);
        Repository.Save(store);
    }

    public List<Account> GetClientAccountsForAdministrator(string administratorId, string clientId)
    {
        UserAuthorization.EnsureActor(Session, administratorId, UserRole.Administrator);
        clientId = BankingValidation.ValidateLoginId(clientId, UserRole.Client);

        var store = Repository.Load();
        var administrator = store.Administrators.SingleOrDefault(a => a.Id == administratorId)
            ?? throw new InvalidOperationException($"Администратор '{administratorId}' не найден.");
        var client = BankDomainHelpers.GetClient(store, clientId);

        return administrator.GetClientAccounts(client);
    }

    public List<Client> GetClients()
    {
        var store = Repository.Load();
        return store.Clients.ToList();
    }

    public List<Manager> GetManagers()
    {
        var store = Repository.Load();
        return store.Managers.ToList();
    }

    public List<Administrator> GetAdministrators()
    {
        var store = Repository.Load();
        return store.Administrators.ToList();
    }

    public List<Account> GetAccounts()
    {
        var store = Repository.Load();
        return store.Clients.SelectMany(c => c.GetAccounts()).ToList();
    }
}
