using System.Windows.Controls;
using Stocking.Desktop.ViewModels;

namespace Stocking.Desktop.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
    }

    private void PasswordBox_PasswordChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is not LoginViewModel vm)
            return;

        if (sender is not PasswordBox pb)
            return;

        vm.Password = pb.Password;
    }
}

