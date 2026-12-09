using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WinClean.App.ViewModels;

namespace WinClean.App;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void OnRowDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListViewItem { DataContext: EntryViewModel entry } && DataContext is MainViewModel vm)
        {
            vm.OpenCommand.Execute(entry);
            e.Handled = true;
        }
    }
}
