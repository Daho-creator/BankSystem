using System.Windows.Input;
using BankSystem.Models;
using BankSystem.Services;

namespace BankSystem.ViewModels;

public sealed class AuthViewModel : ViewModelBase
{
    private readonly BankServices _banking;
    private readonly NavigationService _navigation;
    private string _statusMessage = "Зарегистрируйтесь, сохраните ID, затем войдите в систему.";
    private bool _isRegisterMode = true;
    private string _loginId = "";
    private UserRole _selectedRole = UserRole.Client;

    public AuthViewModel(BankServices banking, NavigationService navigation)
    {
        _banking = banking;
        _navigation = navigation;

        SubmitCommand = new RelayCommand(Submit);
        ToggleModeCommand = new RelayCommand(ToggleMode);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsRegisterMode
    {
        get => _isRegisterMode;
        private set
        {
            if (SetProperty(ref _isRegisterMode, value))
            {
                OnPropertyChanged(nameof(IsLoginMode));
                OnPropertyChanged(nameof(ModeTitle));
                OnPropertyChanged(nameof(SubmitButtonText));
                OnPropertyChanged(nameof(ToggleModeText));
            }
        }
    }

    public bool IsLoginMode => !IsRegisterMode;

    public string ModeTitle => IsRegisterMode ? "Регистрация" : "Вход";
    public string SubmitButtonText => IsRegisterMode ? "Зарегистрироваться" : "Войти";
    public string ToggleModeText => IsRegisterMode ? "Уже есть аккаунт? Войти" : "Нет аккаунта? Зарегистрироваться";

    public UserRole SelectedRole
    {
        get => _selectedRole;
        private set => SetProperty(ref _selectedRole, value);
    }

    public void SelectRole(UserRole role) => SelectedRole = role;

    private string _fullName = "";
    private string _phone = "";
    private string _email = "";
    private string _passportData = "";
    private string _staffNumber = "";

    public string FullName
    {
        get => _fullName;
        set => SetProperty(ref _fullName, value);
    }

    public string Phone
    {
        get => _phone;
        set => SetProperty(ref _phone, value);
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string PassportData
    {
        get => _passportData;
        set => SetProperty(ref _passportData, value);
    }

    public string StaffNumber
    {
        get => _staffNumber;
        set => SetProperty(ref _staffNumber, value);
    }

    public string LoginId
    {
        get => _loginId;
        set => SetProperty(ref _loginId, value);
    }

    public void SetFormFields(
        string fullName,
        string phone,
        string email,
        string passportData,
        string staffNumber)
    {
        FullName = fullName;
        Phone = phone;
        Email = email;
        PassportData = passportData;
        StaffNumber = staffNumber;
    }

    public ICommand SubmitCommand { get; }
    public ICommand ToggleModeCommand { get; }

    private void ToggleMode() => IsRegisterMode = !IsRegisterMode;

    private void Submit()
    {
        try
        {
            if (IsRegisterMode)
            {
                Register(SelectedRole);
            }
            else
            {
                Login(SelectedRole);
            }
        }
        catch (InvalidOperationException ex)
        {
            StatusMessage = ex.Message;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка: {ex.Message}";
        }
    }

    private void Register(UserRole role)
    {
        var fullName = FullName.Trim();
        var phone = Phone.Trim();
        var email = Email.Trim();
        var passport = PassportData.Trim();
        var staffNumber = StaffNumber.Trim();

        string newId;
        switch (role)
        {
            case UserRole.Client:
            {
                var client = _banking.Registration.RegisterClient(fullName, phone, email, passport);
                newId = client.GetId();
                break;
            }
            case UserRole.Manager:
            case UserRole.Administrator:
            {
                var staffRole = ViewModelHelpers.ParseStaffRole(role);
                var staff = _banking.Registration.RegisterStaff(
                    staffRole,
                    fullName,
                    phone,
                    email,
                    staffNumber);
                newId = staff.GetId();
                break;
            }
            default:
                throw new InvalidOperationException("Неизвестная роль.");
        }

        LoginId = newId;
        IsRegisterMode = false;
        StatusMessage =
            $"Регистрация успешна. Сохраните ID: {newId}. Теперь войдите в систему.";
    }

    private void Login(UserRole role)
    {
        var id = LoginId.Trim();

        switch (role)
        {
            case UserRole.Client:
                _banking.Auth.SignInClient(id);
                break;
            case UserRole.Manager:
                _banking.Auth.SignInStaff(id, StaffRole.Manager);
                break;
            case UserRole.Administrator:
                _banking.Auth.SignInStaff(id, StaffRole.Administrator);
                break;
        }

        _navigation.NavigateToWorkspace(role);
    }
}
