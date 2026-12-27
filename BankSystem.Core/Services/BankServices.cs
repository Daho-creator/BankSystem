namespace BankSystem.Services;

/// <summary>Фасад для UI: группирует доменные сервисы и общие хелперы валидации.</summary>
public sealed class BankServices
{
    public BankServices(
        RegistrationService registration,
        AuthService auth,
        ClientBankingService client,
        ManagerService manager,
        AdministratorService admin,
        IBankRateService rates)
    {
        Registration = registration;
        Auth = auth;
        Client = client;
        Manager = manager;
        Admin = admin;
        Rates = rates;
    }

    public RegistrationService Registration { get; }
    public AuthService Auth { get; }
    public ClientBankingService Client { get; }
    public ManagerService Manager { get; }
    public AdministratorService Admin { get; }
    public IBankRateService Rates { get; }

    public static float ParseAmount(string? value, string fieldName = "Сумма") =>
        BankingValidation.ParseAmount(value, fieldName);

    public static float ParseCreditAmount(string? value) =>
        BankingValidation.ParseCreditAmount(value);

    public static string NormalizeAccountType(string? value) =>
        BankingValidation.NormalizeAccountType(value);

    public static string NormalizeCurrency(string? value) =>
        BankingValidation.NormalizeCurrency(value);
}
