using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Stocking.Desktop.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();

        CommandBindings.Add(new CommandBinding(ApplicationCommands.Find, (_, _) =>
        {
            SearchTextBox.Focus();
            SearchTextBox.SelectAll();
        }));
    }
}

