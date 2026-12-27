using BankSystem.Data.Json;
using BankSystem.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BankSystem.Infrastructure;

public static class CoreServiceRegistration
{
    public static void RegisterBankCoreServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var dataDirectory = configuration["BankDataDirectory"] ?? "data";
        var dataFile = configuration["BankDataFile"] ?? "banksystem.json";
        var legacyPath = Path.Combine(dataDirectory, dataFile);

        services.AddSingleton<IBankRepository>(_ =>
            new SplitJsonBankRepository(dataDirectory, legacyPath));

        services.AddSingleton(_ => new HttpClient());
        services.AddSingleton<ICbrKeyRateProvider, CbrKeyRateProvider>();
        services.AddSingleton<IBankRateService, BankRateService>();
        services.AddSingleton<ICurrentUserSession, CurrentUserSession>();

        services.AddSingleton<RegistrationService>();
        services.AddSingleton<AuthService>();
        services.AddSingleton<IAuthService>(provider => provider.GetRequiredService<AuthService>());
        services.AddSingleton<ClientBankingService>();
        services.AddSingleton<ManagerService>();
        services.AddSingleton<AdministratorService>();
        services.AddSingleton<BankServices>();
    }
}
