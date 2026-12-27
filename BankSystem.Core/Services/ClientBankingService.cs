using BankSystem.Configuration;
using BankSystem.Models;

namespace BankSystem.Services;

public sealed class ClientBankingService : BankServiceBase
{
    private readonly IBankRateService _rateService;

    public ClientBankingService(
        IBankRepository repository,
        ICurrentUserSession session,
        IBankRateService rateService)
        : base(repository, session)
    {
        _rateService = rateService;
    }

    public DebitAccount OpenDebitAccount(string clientId, string currency)
    {
        EnsureClientAccess(clientId);
        currency = BankingValidation.ValidateCurrency(currency);

        var store = Repository.Load();
        var client = BankDomainHelpers.GetClient(store, clientId);
        var account = new DebitAccount(currency, client);
        client.AddAccount(account);
        Repository.Save(store);
        return account;
    }

    public DepositAccount OpenDepositAccount(string clientId, string currency, float depositRate)
    {
        EnsureClientAccess(clientId);
        currency = BankingValidation.ValidateCurrency(currency);
        var expiry = BankRates.GetDepositExpiryDate();

        var store = Repository.Load();
        var client = BankDomainHelpers.GetClient(store, clientId);
        var account = new DepositAccount(currency, client, depositRate, expiry);
        client.AddAccount(account);
        Repository.Save(store);
        return account;
    }

    public CreditAccount ApplyForCredit(string clientId, float requestedAmount, string currency, float creditRate)
    {
        EnsureClientAccess(clientId);
        currency = BankingValidation.ValidateCurrency(currency);
        BankingValidation.ValidateCreditAmount(requestedAmount);

        var store = Repository.Load();
        var client = BankDomainHelpers.GetClient(store, clientId);
        if (client.GetAccounts().OfType<CreditAccount>().Any(c => c.IsPendingApproval()))
        {
            throw new InvalidOperationException("У вас уже есть активная заявка на кредит.");
        }

        var account = new CreditAccount(currency, client, requestedAmount, creditRate);
        client.AddAccount(account);
        Repository.Save(store);
        return account;
    }

    public float GetDepositRate(string currency) =>
        _rateService.GetDepositAnnualRateAsync(currency).GetAwaiter().GetResult();

    public float GetCreditRate(string currency) =>
        _rateService.GetCreditAnnualRateAsync(currency).GetAwaiter().GetResult();

    public Transaction Deposit(string accountId, float amount)
    {
        accountId = BankingValidation.RequireAccountId(accountId);
        BankingValidation.ValidateOperationAmount(amount);

        var store = Repository.Load();
        var account = BankDomainHelpers.GetAccount(store, accountId);
        EnsureClientOwnsAccount(account);
        BankDomainHelpers.EnsureCreditAccessible(account);
        BankDomainHelpers.EnsureAccountIsOperable(account, "пополнение");
        var transaction = account.Deposit(amount);
        if (transaction.GetStatus() != "Completed")
        {
            throw BankDomainHelpers.BuildOperationFailure(account, amount, "пополнение");
        }

        Repository.Save(store);
        return transaction;
    }

    public Transaction Withdraw(string accountId, float amount)
    {
        accountId = BankingValidation.RequireAccountId(accountId);
        BankingValidation.ValidateOperationAmount(amount);

        var store = Repository.Load();
        var account = BankDomainHelpers.GetAccount(store, accountId);
        EnsureClientOwnsAccount(account);
        BankDomainHelpers.EnsureCreditAccessible(account);
        BankDomainHelpers.EnsureAccountIsOperable(account, "снятие");
        BankDomainHelpers.EnsureEnoughFundsForWithdraw(account, amount);
        var transaction = account.Withdraw(amount);
        if (transaction.GetStatus() != "Completed")
        {
            throw BankDomainHelpers.BuildOperationFailure(account, amount, "снятие");
        }

        Repository.Save(store);
        return transaction;
    }

    public Transaction Transfer(
        string clientId,
        string fromAccountId,
        string toAccountId,
        float amount)
    {
        EnsureClientAccess(clientId);
        fromAccountId = BankingValidation.RequireAccountId(fromAccountId);
        toAccountId = BankingValidation.RequireAccountId(toAccountId);
        BankingValidation.ValidateOperationAmount(amount);

        if (fromAccountId == toAccountId)
        {
            throw new InvalidOperationException("Счёт назначения должен отличаться от счёта списания.");
        }

        var store = Repository.Load();
        var client = BankDomainHelpers.GetClient(store, clientId);
        var from = client.GetAccounts().FirstOrDefault(a => a.Id == fromAccountId)
            ?? throw new InvalidOperationException($"Счёт '{fromAccountId}' не принадлежит клиенту.");
        var to = client.GetAccounts().FirstOrDefault(a => a.Id == toAccountId)
            ?? throw new InvalidOperationException($"Счёт '{toAccountId}' не принадлежит клиенту.");
        BankDomainHelpers.EnsureCreditAccessible(from);
        BankDomainHelpers.EnsureCreditAccessible(to);
        BankDomainHelpers.EnsureAccountIsOperable(from, "перевод");
        BankDomainHelpers.EnsureAccountIsOperable(to, "перевод");
        BankDomainHelpers.EnsureEnoughFundsForWithdraw(from, amount);

        var transaction = client.Transfer(from, to, amount);
        if (transaction.GetStatus() != "Completed")
        {
            throw BankDomainHelpers.BuildOperationFailure(from, amount, "перевод");
        }

        Repository.Save(store);
        return transaction;
    }

    public List<Account> FindClientAccountsByPhone(string requesterClientId, string phone)
    {
        EnsureClientAccess(requesterClientId);
        var normalizedPhone = BankDomainHelpers.NormalizePhoneForLookup(phone);

        var store = Repository.Load();
        var targetClient = store.Clients
            .FirstOrDefault(c => BankDomainHelpers.TryNormalizePhoneForLookup(c.GetPhone()) == normalizedPhone);

        if (targetClient is null)
        {
            throw new InvalidOperationException("Клиент с таким номером телефона не найден.");
        }

        if (targetClient.GetId() == requesterClientId)
        {
            throw new InvalidOperationException("Нельзя переводить по собственному номеру. Используйте перевод между своими счетами.");
        }

        return targetClient.GetAccounts()
            .Where(a => a.IsActive && !a.IsFrozen)
            .ToList();
    }

    public Transaction TransferToPhoneAccount(
        string requesterClientId,
        string fromAccountId,
        string recipientPhone,
        string recipientAccountId,
        float amount)
    {
        EnsureClientAccess(requesterClientId);
        fromAccountId = BankingValidation.RequireAccountId(fromAccountId);
        recipientAccountId = BankingValidation.RequireAccountId(recipientAccountId);
        BankingValidation.ValidateOperationAmount(amount);

        var normalizedPhone = BankDomainHelpers.NormalizePhoneForLookup(recipientPhone);
        var store = Repository.Load();
        var fromOwner = BankDomainHelpers.GetClient(store, requesterClientId);
        var from = fromOwner.GetAccounts().FirstOrDefault(a => a.Id == fromAccountId)
            ?? throw new InvalidOperationException($"Счёт '{fromAccountId}' не принадлежит клиенту.");

        var toOwner = store.Clients
            .FirstOrDefault(c => BankDomainHelpers.TryNormalizePhoneForLookup(c.GetPhone()) == normalizedPhone)
            ?? throw new InvalidOperationException("Клиент с таким номером телефона не найден.");

        var to = toOwner.GetAccounts().FirstOrDefault(a => a.Id == recipientAccountId)
            ?? throw new InvalidOperationException("У получателя не найден выбранный счёт.");

        BankDomainHelpers.EnsureCreditAccessible(from);
        BankDomainHelpers.EnsureCreditAccessible(to);
        BankDomainHelpers.EnsureAccountIsOperable(from, "перевод");
        BankDomainHelpers.EnsureAccountIsOperable(to, "перевод");
        BankDomainHelpers.EnsureEnoughFundsForWithdraw(from, amount);

        if (!from.Currency.Equals(to.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Валюта счёта отправителя и получателя должна совпадать.");
        }

        var transaction = new Transaction(amount, "transfer", from, to);
        if (!transaction.Execute())
        {
            throw BankDomainHelpers.BuildOperationFailure(from, amount, "перевод");
        }

        from.RecordTransaction(transaction);
        to.RecordTransaction(transaction);
        Repository.Save(store);
        return transaction;
    }

    public List<Account> GetMyAccounts()
    {
        UserAuthorization.EnsureRole(Session, UserRole.Client);
        var store = Repository.Load();
        return BankDomainHelpers.GetClient(store, Session.UserId!).GetAccounts();
    }

    public List<Transaction> GetAccountTransactions(string accountId)
    {
        UserAuthorization.EnsureRole(Session, UserRole.Client);
        accountId = BankingValidation.RequireAccountId(accountId);

        var store = Repository.Load();
        var account = BankDomainHelpers.GetAccount(store, accountId);
        EnsureClientOwnsAccount(account);
        BankDomainHelpers.EnsureCreditAccessible(account);

        return account.Transactions
            .OrderByDescending(t => t.GetTimestamp())
            .ToList();
    }
}
