using Avalonia.Controls;
using BankSystem.ViewModels;

namespace BankSystem.Views;

public partial class AdministratorWindow : Window
{
    public AdministratorWindow(AdministratorViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
