using System.Collections.ObjectModel;
using System.Windows.Input;
using BankSystem.Configuration;
using BankSystem.Models;
using BankSystem.Services;

namespace BankSystem.ViewModels;

public sealed class ClientViewModel : WorkspaceViewModelBase
{
    private AccountRow? _selectedAccount;
    private bool _isAccountWorkspace;
    private string _accountType = "debit";
    private string _accountCurrency = "USD";
    private AccountRow? _selectedTransferTarget;
    private string _transferRecipientPhone = "";
    private string _bankRateHint = "Загрузка ставки...";

    public ClientViewModel(BankServices banking, ICurrentUserSession session, NavigationService navigation)
        : base(banking, session, navigation)
    {
        Accounts = [];
        Transactions = [];
        TransferTargetAccounts = [];
        Currencies = BankRates.SupportedCurrencies;
        CurrencyOptions = Currencies.OrderBy(c => c).ToList();

        OpenAccountCommand = new RelayCommand(OpenAccount);
        EnterAccountCommand = new RelayCommand(EnterAccount, () => SelectedAccount is not null);
        LeaveAccountCommand = new RelayCommand(LeaveAccount);
        DepositCommand = new RelayCommand(Deposit, () => IsAccountWorkspace);
        WithdrawCommand = new RelayCommand(Withdraw, () => IsAccountWorkspace);
        TransferCommand = new RelayCommand(Transfer, () => IsAccountWorkspace);
        FindRecipientAccountsCommand = new RelayCommand(FindRecipientAccounts, () => IsAccountWorkspace);
        RefreshAccountsCommand = new RelayCommand(LoadAccounts);
        RefreshTransactionsCommand = new RelayCommand(LoadTransactions, () => IsAccountWorkspace);

        LoadAccounts();
        _ = RefreshBankRateHintAsync();
    }

    public ObservableCollection<AccountRow> Accounts { get; }
    public ObservableCollection<AccountRow> TransferTargetAccounts { get; }
    public ObservableCollection<TransactionRow> Transactions { get; }

    public IReadOnlyList<string> AccountTypeOptions { get; } = ["debit", "deposit", "credit"];
    public IReadOnlySet<string> Currencies { get; }
    public IReadOnlyList<string> CurrencyOptions { get; }

    public bool IsAccountWorkspace
    {
        get => _isAccountWorkspace;
        private set
        {
            if (SetProperty(ref _isAccountWorkspace, value))
            {
                OnPropertyChanged(nameof(IsAccountsListVisible));
                RaiseCommandStates();
            }
        }
    }

    public bool IsAccountsListVisible => !IsAccountWorkspace;

    public AccountRow? SelectedAccount
    {
        get => _selectedAccount;
        set
        {
            if (SetProperty(ref _selectedAccount, value))
            {
                (EnterAccountCommand as RelayCommand)?.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(CanWithdrawFromActiveAccount));
            }
        }
    }

    public string ActiveAccountTitle =>
        SelectedAccount is null ? "" : $"{SelectedAccount.AccountType} · {SelectedAccount.Currency} · {SelectedAccount.Id}";

    public string ActiveAccountRateInfo => SelectedAccount?.RateInfo ?? "";

    public string ActiveAccountInterestDisplay => SelectedAccount?.InterestRateDisplay ?? "—";

    public bool ShowActiveAccountRate => SelectedAccount is not null
        && SelectedAccount.AccountType is not "Debit";

    public string AccountType
    {
        get => _accountType;
        set
        {
            if (SetProperty(ref _accountType, value))
            {
                OnPropertyChanged(nameof(IsCreditType));
                OnPropertyChanged(nameof(IsDepositType));
                _ = RefreshBankRateHintAsync();
            }
        }
    }

    public bool IsCreditType => AccountType == "credit";
    public bool IsDepositType => AccountType == "deposit";

    public string AccountCurrency
    {
        get => _accountCurrency;
        set
        {
            if (SetProperty(ref _accountCurrency, value))
            {
                _ = RefreshBankRateHintAsync();
            }
        }
    }

    public string BankRateHint
    {
        get => _bankRateHint;
        private set => SetProperty(ref _bankRateHint, value);
    }

    private async Task RefreshBankRateHintAsync()
    {
        try
        {
            if (AccountType == "debit")
            {
                BankRateHint = "Дебетовый счёт: без процентной ставки";
                return;
            }

            var currency = BankServices.NormalizeCurrency(AccountCurrency);
            var rates = await Banking.Rates.GetRateInfoAsync(currency);
            BankRateHint = AccountType switch
            {
                "deposit" => currency == "RUB"
                    ? $"Ставка: {rates.DepositAnnualRate * 100f:F1}% (ключевая ЦБ {rates.KeyRatePercent:F1}% − 2 п.п.), срок {BankRates.DepositTermMonths} мес."
                    : $"Ставка банка: {rates.DepositAnnualRate * 100f:F1}% годовых, срок {BankRates.DepositTermMonths} мес.",
                "credit" => currency == "RUB"
                    ? $"Ставка по кредиту: {rates.CreditAnnualRate * 100f:F1}% (ключевая ЦБ {rates.KeyRatePercent:F1}% + 3 п.п.)"
                    : $"Ставка по кредиту: {rates.CreditAnnualRate * 100f:F1}% годовых",
                _ => "Дебетовый счёт: без процентной ставки"
            };
        }
        catch (InvalidOperationException ex)
        {
            BankRateHint = ex.Message;
        }
        catch (Exception ex)
        {
            BankRateHint = $"Не удалось получить ставку: {ex.Message}";
        }
    }

    public string CreditRequestedAmount { get; set; } = "10000";
    public string OperationAmount { get; set; } = "";

    public AccountRow? SelectedTransferTarget
    {
        get => _selectedTransferTarget;
        set => SetProperty(ref _selectedTransferTarget, value);
    }

    public string TransferAmount { get; set; } = "";
    public string TransferRecipientPhone
    {
        get => _transferRecipientPhone;
        set => SetProperty(ref _transferRecipientPhone, value);
    }

    public bool CanWithdrawFromActiveAccount =>
        SelectedAccount is not null && SelectedAccount.AccountType != "Credit";

    public ICommand OpenAccountCommand { get; }
    public ICommand EnterAccountCommand { get; }
    public ICommand LeaveAccountCommand { get; }
    public ICommand DepositCommand { get; }
    public ICommand WithdrawCommand { get; }
    public ICommand TransferCommand { get; }
    public ICommand FindRecipientAccountsCommand { get; }
    public ICommand RefreshAccountsCommand { get; }
    public ICommand RefreshTransactionsCommand { get; }

    private string ClientId => Session.UserId!;

    private void OpenAccount()
    {
        Run(() =>
        {
            if (IsAccountWorkspace)
            {
                throw new InvalidOperationException("Выйдите из счёта, чтобы открыть новый.");
            }

            var currency = BankServices.NormalizeCurrency(AccountCurrency);
            var accountType = BankServices.NormalizeAccountType(AccountType);

            Account account = accountType switch
            {
                "deposit" => Banking.Client.OpenDepositAccount(
                    ClientId,
                    currency,
                    Banking.Client.GetDepositRate(currency)),
                "credit" => Banking.Client.ApplyForCredit(
                    ClientId,
                    BankServices.ParseCreditAmount(CreditRequestedAmount),
                    currency,
                    Banking.Client.GetCreditRate(currency)),
                _ => Banking.Client.OpenDebitAccount(ClientId, currency)
            };

            StatusMessage = $"Счёт открыт: {account.GetId()}";
            LoadAccounts();
        });
    }

    private void EnterAccount()
    {
        Run(() =>
        {
            if (SelectedAccount is null)
            {
                throw new InvalidOperationException("Выберите счёт в списке.");
            }

            if (SelectedAccount.IsFrozen)
            {
                throw new InvalidOperationException("Счёт заморожен администратором и недоступен для операций.");
            }

            if (SelectedAccount.AccountType == "Credit" &&
                SelectedAccount.RateInfo.Contains("Ожидает решения", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Кредитный счёт ещё не одобрен менеджером.");
            }

            IsAccountWorkspace = true;
            UpdateTransferTargets();
            OnPropertyChanged(nameof(ActiveAccountTitle));
            OnPropertyChanged(nameof(ActiveAccountRateInfo));
            OnPropertyChanged(nameof(ActiveAccountInterestDisplay));
            OnPropertyChanged(nameof(ShowActiveAccountRate));
            OnPropertyChanged(nameof(CanWithdrawFromActiveAccount));
            StatusMessage = $"Вы вошли в счёт {SelectedAccount.Id}";
            LoadTransactions();
        });
    }

    private void LeaveAccount()
    {
        IsAccountWorkspace = false;
        Transactions.Clear();
        StatusMessage = "Выберите счёт или откройте новый";
    }

    private void Deposit()
    {
        Run(() =>
        {
            EnsureInAccount();
            var amount = BankServices.ParseAmount(OperationAmount);
            var tx = Banking.Client.Deposit(SelectedAccount!.Id, amount);
            StatusMessage = $"Пополнение: {tx.GetStatus()}";
            LoadAccounts();
            LoadTransactions();
        });
    }

    private void Withdraw()
    {
        Run(() =>
        {
            EnsureInAccount();
            if (!CanWithdrawFromActiveAccount)
            {
                throw new InvalidOperationException("С кредитного счёта снятие недоступно.");
            }

            var amount = BankServices.ParseAmount(OperationAmount);
            var tx = Banking.Client.Withdraw(SelectedAccount!.Id, amount);
            StatusMessage = $"Снятие: {tx.GetStatus()}";
            LoadAccounts();
            LoadTransactions();
        });
    }

    private void Transfer()
    {
        Run(() =>
        {
            EnsureInAccount();
            if (SelectedTransferTarget is null)
            {
                throw new InvalidOperationException("Сначала найдите получателя по номеру телефона и выберите его счёт.");
            }

            if (string.IsNullOrWhiteSpace(TransferRecipientPhone))
            {
                throw new InvalidOperationException("Введите номер телефона получателя.");
            }

            var amount = BankServices.ParseAmount(TransferAmount, "Сумма перевода");
            var tx = Banking.Client.TransferToPhoneAccount(
                ClientId,
                SelectedAccount!.Id,
                TransferRecipientPhone,
                SelectedTransferTarget.Id,
                amount);
            StatusMessage = $"Перевод: {tx.GetStatus()}";
            LoadAccounts();
            LoadTransactions();
        });
    }

    private void FindRecipientAccounts()
    {
        Run(() =>
        {
            EnsureInAccount();
            var accounts = Banking.Client.FindClientAccountsByPhone(ClientId, TransferRecipientPhone);
            ViewModelHelpers.Replace(TransferTargetAccounts, accounts.Select(ViewModelHelpers.ToAccountRow));
            SelectedTransferTarget = TransferTargetAccounts.FirstOrDefault();
            StatusMessage = $"Найдено счетов получателя: {TransferTargetAccounts.Count}";
        });
    }

    private void LoadAccounts()
    {
        Run(() =>
        {
            var accounts = Banking.Client.GetMyAccounts();
            var rows = accounts.Select(ViewModelHelpers.ToAccountRow).ToList();
            ViewModelHelpers.Replace(Accounts, rows);

            if (SelectedAccount is not null)
            {
                SelectedAccount = rows.FirstOrDefault(a => a.Id == SelectedAccount.Id);
            }

            if (IsAccountWorkspace)
            {
                UpdateTransferTargets();
            }

            StatusMessage = $"Мои счета: {Accounts.Count}";
        });
    }

    private void LoadTransactions()
    {
        Run(() =>
        {
            EnsureInAccount();
            var transactions = Banking.Client.GetAccountTransactions(SelectedAccount!.Id);
            ViewModelHelpers.Replace(Transactions, transactions.Select(t => new TransactionRow
            {
                Id = t.GetTransactionId(),
                Type = t.GetType(),
                Amount = t.GetAmount(),
                Status = t.GetStatus(),
                Timestamp = t.GetTimestamp(),
                FromAccountId = t.FromAccountId,
                ToAccountId = t.ToAccountId,
                Description = t.GetDescription()
            }));
            StatusMessage = $"Транзакций по счёту: {Transactions.Count}";
        });
    }

    private void UpdateTransferTargets()
    {
        TransferTargetAccounts.Clear();
        SelectedTransferTarget = null;
    }

    private void EnsureInAccount()
    {
        if (!IsAccountWorkspace || SelectedAccount is null)
        {
            throw new InvalidOperationException("Сначала выберите счёт и нажмите «Войти в счёт».");
        }
    }

    private void RaiseCommandStates()
    {
        (DepositCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (WithdrawCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (TransferCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (FindRecipientAccountsCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (RefreshTransactionsCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }
}
