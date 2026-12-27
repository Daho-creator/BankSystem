using BankSystem.Models;

namespace BankSystem.Services;

public sealed class AuthService : IAuthService
{
    private readonly IBankRepository _repository;
    private readonly ICurrentUserSession _session;

    public AuthService(IBankRepository repository, ICurrentUserSession session)
    {
        _repository = repository;
        _session = session;
    }

    public void SignInClient(string clientId)
    {
        clientId = BankingValidation.ValidateLoginId(clientId, UserRole.Client);
        var store = _repository.Load();
        if (!store.Clients.Any(c => c.Id == clientId))
        {
            throw new InvalidOperationException($"Клиент '{clientId}' не найден.");
        }

        _session.SignIn(clientId, UserRole.Client);
    }

    public void SignInStaff(string staffId, StaffRole role)
    {
        var userRole = role switch
        {
            StaffRole.Manager => UserRole.Manager,
            StaffRole.Administrator => UserRole.Administrator,
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };

        staffId = BankingValidation.ValidateLoginId(staffId, userRole);
        var store = _repository.Load();
        var exists = role switch
        {
            StaffRole.Manager => store.Managers.Any(m => m.Id == staffId),
            StaffRole.Administrator => store.Administrators.Any(a => a.Id == staffId),
            _ => false
        };

        if (!exists)
        {
            throw new InvalidOperationException(
                $"Сотрудник '{staffId}' ({UserAuthorization.GetRoleName(userRole)}) не найден.");
        }

        _session.SignIn(staffId, userRole);
    }

    public void SignOut() => _session.SignOut();

    public ICurrentUserSession GetSession() => _session;
}
