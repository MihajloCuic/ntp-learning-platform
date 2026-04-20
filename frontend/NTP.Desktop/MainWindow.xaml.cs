using NTP.Desktop.model.Users;
using NTP.Desktop.viewModel;
using System;
using System.Windows;

namespace NTP.Desktop
{
    public partial class MainWindow : Window
    {
        public MainWindow(User user)
        {
            InitializeComponent();
            DataContext = new MainViewModel(user);
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.CloseAction = new Action(this.Close);
            }
        }

        private void Exit(object sender, RoutedEventArgs e)
        {
            App.Current.Shutdown();
        }
        private void Minimize(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }
    }
}
