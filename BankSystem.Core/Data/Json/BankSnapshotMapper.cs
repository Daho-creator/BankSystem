using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using BankSystem.Models;

namespace BankSystem.Data.Json;

public static class BankSnapshotMapper
{
    public static BankSnapshot ToSnapshot(BankStore store)
    {
        return new BankSnapshot
        {
            Clients = store.Clients.Select(ToClientSnapshot).ToList(),
            Managers = store.Managers.Select(ToStaffSnapshot).ToList(),
            Administrators = store.Administrators.Select(ToStaffSnapshot).ToList()
        };
    }

    public static BankStore FromSnapshot(BankSnapshot snapshot)
    {
        var clients = snapshot.Clients.Select(FromClientSnapshot).ToList();
        var clientById = clients.ToDictionary(c => c.Id);

        foreach (var clientSnapshot in snapshot.Clients)
        {
            var client = clientById[clientSnapshot.Id];
            foreach (var accountSnapshot in clientSnapshot.Accounts)
            {
                var account = FromAccountSnapshot(accountSnapshot, client);
                client.AddAccount(account);
            }
        }

        return new BankStore
        {
            Clients = clients,
            Managers = snapshot.Managers.Select(s => FromStaffSnapshot<Manager>(s)).ToList(),
            Administrators = snapshot.Administrators.Select(s => FromStaffSnapshot<Administrator>(s)).ToList()
        };
    }

    private static ClientSnapshot ToClientSnapshot(Client client)
    {
        return new ClientSnapshot
        {
            Id = client.Id,
            FullName = client.FullName,
            Phone = client.Phone,
            Email = client.Email,
            PassportData = client.GetPassportData(),
            CreatedAt = client.CreatedAt,
            Accounts = client.GetAccounts().Select(ToAccountSnapshot).ToList()
        };
    }

    private static Client FromClientSnapshot(ClientSnapshot snapshot)
    {
        var client = new Client();
        client.RestoreIdentity(snapshot.Id, snapshot.CreatedAt);
        client.RestoreProfile(snapshot.FullName, snapshot.Phone, snapshot.Email);
        client.RestorePassport(snapshot.PassportData);
        return client;
    }

    private static StaffSnapshot ToStaffSnapshot(StaffMember staff)
    {
        return new StaffSnapshot
        {
            Id = staff.Id,
            FullName = staff.FullName,
            Phone = staff.Phone,
            Email = staff.Email,
            StaffNumber = staff.StaffNumber,
            CreatedAt = staff.CreatedAt
        };
    }

    private static TStaff FromStaffSnapshot<TStaff>(StaffSnapshot snapshot)
        where TStaff : StaffMember, new()
    {
        var staff = new TStaff();
        staff.RestoreIdentity(snapshot.Id, snapshot.CreatedAt);
        staff.RestoreProfile(snapshot.FullName, snapshot.Phone, snapshot.Email);
        SetStaffNumber(staff, snapshot.StaffNumber);
        return staff;
    }

    private static AccountSnapshot ToAccountSnapshot(Account account)
    {
        AccountSnapshot snapshot = account switch
        {
            DepositAccount deposit => new DepositAccountSnapshot
            {
                Rate = GetField<float>(deposit, "_interestRate"),
                Expiry = GetField<DateTime>(deposit, "_expiryDate")
            },
            CreditAccount credit => new CreditAccountSnapshot
            {
                CreditLimit = GetField<float>(credit, "_creditLimit"),
                Debt = GetField<float>(credit, "_debt"),
                InterestRate = GetField<float>(credit, "_interestRate"),
                PaymentDueDate = GetField<DateTime>(credit, "_paymentDueDate"),
                RequestedAmount = credit.GetRequestedAmount(),
                IsApproved = credit.GetApprovalStatus(),
                IsRejected = credit.GetIsRejected(),
                ApprovedById = credit.ApprovedById
            },
            _ => new DebitAccountSnapshot()
        };

        snapshot.Id = account.Id;
        snapshot.OwnerId = account.OwnerId;
        snapshot.Currency = account.Currency;
        snapshot.Balance = account.Balance;
        snapshot.IsActive = account.IsActive;
        snapshot.IsFrozen = account.IsFrozen;
        snapshot.FreezeReason = account.FreezeReason;
        snapshot.OpenedDate = GetProperty<DateTime>(account, "OpenedDate");
        snapshot.CreatedAt = account.CreatedAt;
        snapshot.Transactions = account.Transactions.Select(ToTransactionSnapshot).ToList();
        return snapshot;
    }

    private static Account FromAccountSnapshot(AccountSnapshot snapshot, Client owner)
    {
        Account account = snapshot switch
        {
            DepositAccountSnapshot deposit => new DepositAccount(
                deposit.Currency,
                owner,
                deposit.Rate,
                deposit.Expiry),
            CreditAccountSnapshot credit => CreateCreditAccount(credit, owner),
            _ => new DebitAccount(snapshot.Currency, owner)
        };

        account.RestoreIdentity(snapshot.Id, snapshot.CreatedAt);
        SetProperty(account, "OwnerId", snapshot.OwnerId);
        SetProperty(account, "Currency", snapshot.Currency);
        SetProperty(account, "BalanceCore", snapshot.Balance);
        SetProperty(account, "IsActive", snapshot.IsActive);
        SetProperty(account, "IsFrozen", snapshot.IsFrozen);
        SetProperty(account, "FreezeReason", snapshot.FreezeReason);
        SetProperty(account, "OpenedDate", snapshot.OpenedDate);

        foreach (var transactionSnapshot in snapshot.Transactions)
        {
            var transaction = FromTransactionSnapshot(transactionSnapshot, account);
            account.RecordTransaction(transaction);
        }

        return account;
    }

    private static CreditAccount CreateCreditAccount(CreditAccountSnapshot snapshot, Client owner)
    {
        var account = new CreditAccount(snapshot.Currency, owner, snapshot.RequestedAmount, snapshot.InterestRate);
        if (snapshot.IsApproved && snapshot.ApprovedById is not null)
        {
            var manager = new Manager();
            manager.RestoreIdentity(snapshot.ApprovedById, snapshot.CreatedAt);
            account.Approve(manager);
        }

        SetField(account, "_debt", snapshot.Debt);
        SetField(account, "_creditLimit", snapshot.CreditLimit);
        SetField(account, "_interestRate", snapshot.InterestRate);
        SetField(account, "_paymentDueDate", snapshot.PaymentDueDate);
        if (snapshot.IsRejected)
        {
            SetField(account, "_isRejected", true);
        }

        return account;
    }

    private static TransactionSnapshot ToTransactionSnapshot(Transaction transaction)
    {
        return new TransactionSnapshot
        {
            Id = transaction.Id,
            Amount = transaction.GetAmount(),
            Type = transaction.GetType(),
            Status = transaction.GetStatus(),
            Description = transaction.GetDescription(),
            Timestamp = transaction.GetTimestamp(),
            CreatedAt = transaction.CreatedAt,
            FromAccountId = transaction.FromAccountId,
            ToAccountId = transaction.ToAccountId
        };
    }

    private static Transaction FromTransactionSnapshot(TransactionSnapshot snapshot, Account ownerContext)
    {
        var from = snapshot.FromAccountId == ownerContext.Id ? ownerContext : null;
        var to = snapshot.ToAccountId == ownerContext.Id ? ownerContext : null;
        var transaction = new Transaction(snapshot.Amount, snapshot.Type, from, to, snapshot.Description);
        transaction.RestoreIdentity(snapshot.Id, snapshot.CreatedAt);
        SetField(transaction, "_status", snapshot.Status);
        SetProperty(transaction, "Timestamp", snapshot.Timestamp);
        return transaction;
    }

    private static T GetField<T>(object target, string name)
    {
        var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        return (T)(field?.GetValue(target) ?? default(T)!);
    }

    private static void SetField(object target, string name, object value)
    {
        var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        field?.SetValue(target, value);
    }

    private static T GetProperty<T>(object target, string name)
    {
        var property = FindProperty(target.GetType(), name);
        return (T)(property?.GetValue(target) ?? default(T)!);
    }

    private static void SetProperty(object target, string name, object value)
    {
        var property = FindProperty(target.GetType(), name);
        var setter = property?.GetSetMethod(nonPublic: true);
        setter?.Invoke(target, [value]);
    }

    private static void SetStaffNumber(StaffMember staff, string staffNumber)
    {
        SetProperty(staff, "StaffNumber", staffNumber);
    }

    private static PropertyInfo? FindProperty(Type type, string name)
    {
        var current = type;
        while (current is not null)
        {
            var property = current.GetProperty(
                name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (property is not null)
            {
                return property;
            }

            current = current.BaseType;
        }

        return null;
    }
}
