using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using BankSystem.Configuration;
using BankSystem.Models;
using BankSystem.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace BankSystem.Views;

public partial class AuthWindow : Window
{
    private AuthViewModel? _viewModel;

    public AuthWindow()
        : this(Design.IsDesignMode ? null! : App.Services.GetRequiredService<AuthViewModel>())
    {
        if (Design.IsDesignMode)
        {
            AvaloniaXamlLoader.Load(this);
        }
    }

    public AuthWindow(AuthViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        AttachInputFilters();
        WireRoleSelection();
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Opened += (_, _) => UpdateRoleUi();
        UpdateRoleUi();
    }

    private void WireRoleSelection()
    {
        ClientRoleButton.IsCheckedChanged += OnRoleChanged;
        ManagerRoleButton.IsCheckedChanged += OnRoleChanged;
        AdministratorRoleButton.IsCheckedChanged += OnRoleChanged;
    }

    private void OnRoleChanged(object? sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { IsChecked: true })
        {
            UpdateRoleUi();
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(AuthViewModel.IsRegisterMode) or nameof(AuthViewModel.IsLoginMode))
        {
            UpdateRoleUi();
        }
    }

    private void UpdateRoleUi()
    {
        var role = GetSelectedRole();
        var isRegisterMode = _viewModel?.IsRegisterMode ?? true;

        ClientFieldsPanel.IsVisible = role == UserRole.Client && isRegisterMode;
        StaffFieldsPanel.IsVisible = role is UserRole.Manager or UserRole.Administrator && isRegisterMode;
        LoginIdBox.IsVisible = !isRegisterMode;

        _viewModel?.SelectRole(role);
    }

    private UserRole GetSelectedRole()
    {
        if (ManagerRoleButton.IsChecked == true)
        {
            return UserRole.Manager;
        }

        if (AdministratorRoleButton.IsChecked == true)
        {
            return UserRole.Administrator;
        }

        return UserRole.Client;
    }

    private void AttachInputFilters()
    {
        FullNameBox.TextChanged += (_, _) => Sanitize(FullNameBox, RegistrationInputFilters.FilterFullName);
        PhoneBox.TextChanged += (_, _) => Sanitize(PhoneBox, RegistrationInputFilters.FilterPhone);
        PassportBox.TextChanged += (_, _) => Sanitize(PassportBox, RegistrationInputFilters.FilterPassport);
    }

    private static void Sanitize(TextBox box, Func<string, string> filter)
    {
        var current = box.Text ?? string.Empty;
        var filtered = filter(current);
        if (filtered == current)
        {
            return;
        }

        var caret = box.CaretIndex;
        box.Text = filtered;
        box.CaretIndex = Math.Clamp(caret - (current.Length - filtered.Length), 0, filtered.Length);
    }

    private void OnSubmitClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null)
        {
            return;
        }

        if (sender is Control control)
        {
            var topLevel = TopLevel.GetTopLevel(control);
            topLevel?.FocusManager?.ClearFocus();
        }

        _viewModel.SelectRole(GetSelectedRole());
        _viewModel.SetFormFields(
            ReadText(FullNameBox),
            ReadText(PhoneBox),
            ReadText(EmailBox),
            ReadText(PassportBox),
            ReadText(StaffNumberBox));

        _viewModel.LoginId = ReadText(LoginIdBox);

        if (_viewModel.SubmitCommand.CanExecute(null))
        {
            _viewModel.SubmitCommand.Execute(null);
        }
    }

    private static string ReadText(TextBox? box) => box?.Text?.Trim() ?? "";
}
