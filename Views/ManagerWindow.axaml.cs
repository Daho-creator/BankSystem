using Avalonia.Controls;
using BankSystem.ViewModels;

namespace BankSystem.Views;

public partial class ManagerWindow : Window
{
    public ManagerWindow(ManagerViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
