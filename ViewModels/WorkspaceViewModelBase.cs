using System.Windows.Input;
using BankSystem.Services;

namespace BankSystem.ViewModels;

public abstract class WorkspaceViewModelBase : ViewModelBase
{
    protected WorkspaceViewModelBase(BankServices banking, ICurrentUserSession session, NavigationService navigation)
    {
        Banking = banking;
        Session = session;
        Navigation = navigation;
        SignOutCommand = new RelayCommand(() => Navigation.SignOut());
    }

    protected BankServices Banking { get; }
    protected ICurrentUserSession Session { get; }
    protected NavigationService Navigation { get; }

    private string _statusMessage = "Готово";

    public string WelcomeText =>
        Session.IsSignedIn
            ? $"{UserAuthorization.GetRoleName(Session.Role!.Value)} · {Session.UserId}"
            : "";

    public string StatusMessage
    {
        get => _statusMessage;
        protected set => SetProperty(ref _statusMessage, value);
    }

    public ICommand SignOutCommand { get; }

    protected void Run(Action action)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException ex)
        {
            StatusMessage = ex.Message;
        }
        catch (UnauthorizedAccessException ex)
        {
            StatusMessage = ex.Message;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка: {ex.Message}";
        }
    }

    protected async Task RunRateAsync(Func<Task> action)
    {
        try
        {
            await action();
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
}
