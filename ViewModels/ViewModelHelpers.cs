using System.Collections.ObjectModel;
using System.Globalization;
using BankSystem.Configuration;
using BankSystem.Models;

namespace BankSystem.ViewModels;

internal static class ViewModelHelpers
{
    public static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }

    public static float ParseFloat(string value, float defaultValue = 0)
    {
        return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            ? result
            : defaultValue;
    }

    public static StaffRole ParseStaffRole(UserRole role) =>
        role switch
        {
            UserRole.Manager => StaffRole.Manager,
            UserRole.Administrator => StaffRole.Administrator,
            _ => throw new InvalidOperationException("Роль не является сотрудником банка.")
        };

    public static ClientRow ToClientRow(Client client) => new()
    {
        Id = client.GetId(),
        FullName = client.GetFullName(),
        Phone = client.GetPhone(),
        Email = client.GetEmail(),
        PassportData = client.GetPassportData(),
        CreatedAt = client.GetCreatedAt()
    };

    public static AccountRow ToAccountRow(Account account)
    {
        string interestDisplay = "—";
        string rateInfo = "";

        switch (account)
        {
            case DepositAccount deposit:
                interestDisplay = $"{deposit.GetInterestRatePercent():F1}%";
                rateInfo = $"Ставка банка, срок {BankRates.DepositTermMonths} мес.";
                break;
            case CreditAccount credit:
                interestDisplay = $"{credit.GetInterestRatePercent():F1}%";
                rateInfo = credit.IsPendingApproval()
                    ? $"Ожидает решения менеджера · заявка {credit.GetRequestedAmount():N0} {credit.Currency}"
                    : credit.GetApprovalStatus()
                        ? $"Кредит одобрен · лимит {credit.GetAvailableCredit():N0} {credit.Currency}"
                        : "Заявка отклонена";
                break;
        }

        return new AccountRow
        {
            Id = account.GetId(),
            AccountType = account.GetType().Name.Replace("Account", ""),
            Currency = account.Currency,
            Balance = account.Balance,
            IsActive = account.IsActive,
            IsFrozen = account.IsFrozen,
            FreezeReason = account.FreezeReason,
            OwnerId = account.OwnerId,
            InterestRateDisplay = interestDisplay,
            RateInfo = rateInfo
        };
    }

    public static CreditApplicationRow ToCreditApplicationRow(CreditApplicationInfo info) => new()
    {
        AccountId = info.AccountId,
        ClientId = info.ClientId,
        ClientName = info.ClientName,
        ClientPhone = info.ClientPhone,
        RequestedAmount = info.RequestedAmount,
        Currency = info.Currency,
        InterestRatePercent = info.InterestRatePercent,
        CreatedAt = info.CreatedAt
    };
}
