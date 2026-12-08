using System.Windows;
using CorleonMatch.Agent.ViewModels;

namespace CorleonMatch.Agent;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
    }
}
