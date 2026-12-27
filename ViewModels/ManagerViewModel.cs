using System.Collections.ObjectModel;
using System.Windows.Input;
using BankSystem.Services;

namespace BankSystem.ViewModels;

public sealed class ManagerViewModel : WorkspaceViewModelBase
{
    private CreditApplicationRow? _selectedApplication;
    private string _keyRateInfo = "";

    public ManagerViewModel(BankServices banking, ICurrentUserSession session, NavigationService navigation)
        : base(banking, session, navigation)
    {
        PendingApplications = [];

        ApproveCreditCommand = new RelayCommand(ApproveCredit, () => SelectedApplication is not null);
        RejectCreditCommand = new RelayCommand(RejectCredit, () => SelectedApplication is not null);
        RefreshPendingCreditsCommand = new RelayCommand(LoadPendingApplications);
        RefreshKeyRateCommand = new AsyncRelayCommand(RefreshKeyRateAsync);

        LoadPendingApplications();
        _ = RefreshKeyRateAsync();
    }

    public ObservableCollection<CreditApplicationRow> PendingApplications { get; }

    public string KeyRateInfo
    {
        get => _keyRateInfo;
        private set => SetProperty(ref _keyRateInfo, value);
    }

    public CreditApplicationRow? SelectedApplication
    {
        get => _selectedApplication;
        set
        {
            if (SetProperty(ref _selectedApplication, value))
            {
                (ApproveCreditCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (RejectCreditCommand as RelayCommand)?.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(SelectedApplicationSummary));
            }
        }
    }

    public string SelectedApplicationSummary =>
        SelectedApplication is null
            ? "Выберите заявку в списке"
            : $"{SelectedApplication.ClientName} · {SelectedApplication.RequestedAmount:N0} {SelectedApplication.Currency} · {SelectedApplication.InterestRatePercent:F1}%";

    public string CreditRejectReason { get; set; } = "Не соответствует требованиям банка";

    public ICommand ApproveCreditCommand { get; }
    public ICommand RejectCreditCommand { get; }
    public ICommand RefreshPendingCreditsCommand { get; }
    public ICommand RefreshKeyRateCommand { get; }

    private void ApproveCredit()
    {
        Run(() =>
        {
            if (SelectedApplication is null)
            {
                throw new InvalidOperationException("Выберите заявку в списке.");
            }

            Banking.Manager.ApproveCredit(Session.UserId!, SelectedApplication.AccountId);
            StatusMessage = $"Кредит одобрен: {SelectedApplication.ClientName}";
            LoadPendingApplications();
        });
    }

    private void RejectCredit()
    {
        Run(() =>
        {
            if (SelectedApplication is null)
            {
                throw new InvalidOperationException("Выберите заявку в списке.");
            }

            Banking.Manager.RejectCredit(
                Session.UserId!,
                SelectedApplication.AccountId,
                CreditRejectReason);
            StatusMessage = $"Кредит отклонён: {SelectedApplication.ClientName}";
            LoadPendingApplications();
        });
    }

    private void LoadPendingApplications()
    {
        Run(() =>
        {
            var applications = Banking.Manager.GetPendingCreditApplications();
            ViewModelHelpers.Replace(PendingApplications, applications.Select(ViewModelHelpers.ToCreditApplicationRow));
            SelectedApplication = PendingApplications.FirstOrDefault();
            StatusMessage = $"Заявок на кредит: {PendingApplications.Count}";
        });
    }

    private async Task RefreshKeyRateAsync()
    {
        await RunRateAsync(async () =>
        {
            var rates = await Banking.Rates.GetRateInfoAsync("RUB");
            KeyRateInfo =
                $"Ключевая ставка ЦБ: {rates.KeyRatePercent:F2}% · " +
                $"Депозит RUB: {rates.DepositAnnualRate * 100f:F2}% · " +
                $"Кредит RUB: {rates.CreditAnnualRate * 100f:F2}%";
        });
    }
}
