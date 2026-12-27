using Avalonia.Controls;
using BankSystem.ViewModels;

namespace BankSystem.Views;

public partial class ClientWindow : Window
{
    public ClientWindow(ClientViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
