using BankSystem.Services;
using BankSystem.ViewModels;
using BankSystem.Views;
using Microsoft.Extensions.DependencyInjection;

namespace BankSystem.Infrastructure;

public static class AppServiceRegistration
{
    public static void AddBankAppServices(this IServiceCollection services)
    {
        services.AddSingleton<NavigationService>();
        services.AddSingleton<AuthViewModel>();
        services.AddSingleton<AuthWindow>();

        services.AddTransient<ClientViewModel>();
        services.AddTransient<ClientWindow>();

        services.AddTransient<ManagerViewModel>();
        services.AddTransient<ManagerWindow>();

        services.AddTransient<AdministratorViewModel>();
        services.AddTransient<AdministratorWindow>();
    }
}