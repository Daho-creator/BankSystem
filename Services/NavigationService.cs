using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using BankSystem.Models;
using BankSystem.Views;
using Microsoft.Extensions.DependencyInjection;
using System;
namespace BankSystem.Services;

public sealed class NavigationService
{
    private readonly IServiceProvider _services;
    private readonly ICurrentUserSession _session;
    private Window? _workspaceWindow;
    private AuthWindow? _authWindow;

    public NavigationService(IServiceProvider services, ICurrentUserSession session)
    {
        _services = services;
        _session = session;
    }

    public void ShowAuth()
    {
        if (_workspaceWindow is not null)
        {
            _workspaceWindow.Close();
            _workspaceWindow = null;
        }

        _authWindow ??= _services.GetRequiredService<AuthWindow>();
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = _authWindow;
        }

        _authWindow.Show();
        _authWindow.Activate();
    }

    public void NavigateToWorkspace(UserRole role)
    {
        _authWindow?.Hide();

        _workspaceWindow?.Close();
        _workspaceWindow = role switch
        {
            UserRole.Client => _services.GetRequiredService<ClientWindow>(),
            UserRole.Manager => _services.GetRequiredService<ManagerWindow>(),
            UserRole.Administrator => _services.GetRequiredService<AdministratorWindow>(),
            _ => throw new InvalidOperationException($"Неизвестная роль: {role}")
        };

        _workspaceWindow.Closed += OnWorkspaceClosed;
        _workspaceWindow.Show();
        _workspaceWindow.Activate();
    }

    public void SignOut()
    {
        _session.SignOut();
        ShowAuth();
    }

    private void OnWorkspaceClosed(object? sender, EventArgs e)
    {
        if (sender is Window window)
        {
            window.Closed -= OnWorkspaceClosed;
        }

        _workspaceWindow = null;
        if (!_session.IsSignedIn)
        {
            _authWindow?.Show();
            _authWindow?.Activate();
        }
    }
}