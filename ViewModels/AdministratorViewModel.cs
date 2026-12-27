using System.Collections.ObjectModel;
using System.Windows.Input;
using BankSystem.Models;
using BankSystem.Services;

namespace BankSystem.ViewModels;

public sealed class AdministratorViewModel : WorkspaceViewModelBase
{
    private AccountRow? _selectedAccount;
    private ClientRow? _selectedClient;
    private string _issueStaffRole = "Manager";
    private string _issueCount = "1";
    private string _keyRateInfo = "";

    public AdministratorViewModel(BankServices banking, ICurrentUserSession session, NavigationService navigation)
        : base(banking, session, navigation)
    {
        Clients = [];
        ClientAccounts = [];
        StaffNumberPool = [];

        LoadClientsCommand = new RelayCommand(LoadClients);
        LoadClientAccountsCommand = new RelayCommand(LoadClientAccounts, () => SelectedClient is not null);
        FreezeAccountCommand = new RelayCommand(FreezeAccount, () => SelectedAccount is not null);
        UnfreezeAccountCommand = new RelayCommand(UnfreezeAccount, () => SelectedAccount is not null);
        IssueStaffNumbersCommand = new RelayCommand(IssueStaffNumbers);
        LoadStaffNumberPoolCommand = new RelayCommand(LoadStaffNumberPool);
        RefreshKeyRateCommand = new AsyncRelayCommand(RefreshKeyRateAsync);

        LoadClients();
        LoadStaffNumberPool();
        _ = RefreshKeyRateAsync();
    }

    public ObservableCollection<ClientRow> Clients { get; }
    public ObservableCollection<AccountRow> ClientAccounts { get; }
    public ObservableCollection<StaffNumberRow> StaffNumberPool { get; }

    public IReadOnlyList<string> IssueStaffRoleOptions { get; } = ["Manager", "Administrator"];

    public ClientRow? SelectedClient
    {
        get => _selectedClient;
        set
        {
            if (SetProperty(ref _selectedClient, value))
            {
                (LoadClientAccountsCommand as RelayCommand)?.RaiseCanExecuteChanged();
                if (value is not null)
                {
                    LoadClientAccounts();
                }
            }
        }
    }

    public AccountRow? SelectedAccount
    {
        get => _selectedAccount;
        set
        {
            if (SetProperty(ref _selectedAccount, value))
            {
                (FreezeAccountCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (UnfreezeAccountCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string FreezeReason { get; set; } = "Проверка безопасности";

    public string IssueStaffRole
    {
        get => _issueStaffRole;
        set => SetProperty(ref _issueStaffRole, value);
    }

    public string IssueCount
    {
        get => _issueCount;
        set => SetProperty(ref _issueCount, value);
    }

    public string KeyRateInfo
    {
        get => _keyRateInfo;
        private set => SetProperty(ref _keyRateInfo, value);
    }

    public ICommand LoadClientsCommand { get; }
    public ICommand LoadClientAccountsCommand { get; }
    public ICommand FreezeAccountCommand { get; }
    public ICommand UnfreezeAccountCommand { get; }
    public ICommand IssueStaffNumbersCommand { get; }
    public ICommand LoadStaffNumberPoolCommand { get; }
    public ICommand RefreshKeyRateCommand { get; }

    private void LoadClients()
    {
        Run(() =>
        {
            var clients = Banking.Admin.GetClients();
            var rows = clients.Select(ViewModelHelpers.ToClientRow).OrderBy(c => c.FullName).ToList();
            ViewModelHelpers.Replace(Clients, rows);
            SelectedClient = rows.FirstOrDefault();
            StatusMessage = $"Клиентов: {Clients.Count}";
        });
    }

    private void LoadClientAccounts()
    {
        Run(() =>
        {
            if (SelectedClient is null)
            {
                throw new InvalidOperationException("Выберите клиента.");
            }

            var accounts = Banking.Admin.GetClientAccountsForAdministrator(
                Session.UserId!,
                SelectedClient.Id);
            ViewModelHelpers.Replace(ClientAccounts, accounts.Select(ViewModelHelpers.ToAccountRow));
            SelectedAccount = ClientAccounts.FirstOrDefault();
            StatusMessage = $"Счетов клиента {SelectedClient.FullName}: {ClientAccounts.Count}";
        });
    }

    private void FreezeAccount()
    {
        Run(() =>
        {
            if (SelectedAccount is null)
            {
                throw new InvalidOperationException("Выберите счёт в списке.");
            }

            Banking.Admin.FreezeAccount(Session.UserId!, SelectedAccount.Id, FreezeReason);
            StatusMessage = "Счёт заморожен";
            LoadClientAccounts();
        });
    }

    private void UnfreezeAccount()
    {
        Run(() =>
        {
            if (SelectedAccount is null)
            {
                throw new InvalidOperationException("Выберите счёт в списке.");
            }

            Banking.Admin.UnfreezeAccount(Session.UserId!, SelectedAccount.Id);
            StatusMessage = "Счёт разморожен";
            LoadClientAccounts();
        });
    }

    private void IssueStaffNumbers()
    {
        Run(() =>
        {
            if (!int.TryParse(IssueCount.Trim(), out var count) || count is < 1 or > 20)
            {
                throw new InvalidOperationException("Укажите количество от 1 до 20.");
            }

            var role = Enum.Parse<StaffRole>(IssueStaffRole, ignoreCase: true);
            var issued = Banking.Admin.IssueStaffNumbers(Session.UserId!, role, count);
            LoadStaffNumberPool();
            StatusMessage = $"Выпущены табельные номера: {string.Join(", ", issued)}";
        });
    }

    private void LoadStaffNumberPool()
    {
        Run(() =>
        {
            var pool = Banking.Admin.GetStaffNumberPool();
            ViewModelHelpers.Replace(
                StaffNumberPool,
                pool.Select(e => new StaffNumberRow
                {
                    Number = e.Number,
                    Role = e.Role.ToString(),
                    Status = e.IsUsed ? "использован" : "свободен",
                    IssuedAt = e.IssuedAt
                }));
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
