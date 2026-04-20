using NTP.Desktop.model;
using NTP.Desktop.model.Users;
using NTP.Desktop.viewModel.Users;
using System;
using System.Windows;
using System.Windows.Controls;

namespace NTP.Desktop.view.Users
{
    public partial class Register : Window
    {
        public Register()
        {
            InitializeComponent();
            Button confirmButton = (Button)FindName("ConfirmButton");
            confirmButton.Content = "Register";
            DataContext = new RegisterViewModel();
            if (DataContext is RegisterViewModel viewModel)
            {
                viewModel.CloseAction = new Action(this.Close);
            }
        }

        // Edit own profile
        public Register(User user)
        {
            InitializeComponent();
            SetupPage(user.Gender, user.Role == UserRole.Student);

            DataContext = new RegisterViewModel(user);
            if (DataContext is RegisterViewModel viewModel)
            {
                viewModel.CloseAction = new Action(this.Close);
            }
        }

        // Director editing a professor
        public Register(User professor, User director)
        {
            InitializeComponent();
            SetupPage(professor.Gender, false);

            DataContext = new RegisterViewModel(professor, director);
            if (DataContext is RegisterViewModel viewModel)
            {
                viewModel.CloseAction = new Action(this.Close);
            }
        }

        private void SetupPage(Gender gender, bool isStudent)
        {
            Button confirmButton = (Button)FindName("ConfirmButton");
            confirmButton.Content = "Confirm";
            if (gender == Gender.Male)
            {
                RadioButton maleRadioButton = (RadioButton)FindName("MaleButton");
                RadioButton femaleRadioButton = (RadioButton)FindName("FemaleButton");
                maleRadioButton.IsChecked = true;
                femaleRadioButton.IsChecked = false;
            }
            else
            {
                RadioButton maleRadioButton = (RadioButton)FindName("MaleButton");
                RadioButton femaleRadioButton = (RadioButton)FindName("FemaleButton");
                maleRadioButton.IsChecked = false;
                femaleRadioButton.IsChecked = true;
            }

            Label loginLabel = (Label)FindName("loginLabel");
            Button loginButton = (Button)FindName("loginButton");
            TextBox emailTextBox = (TextBox)FindName("emailTextBox");
            loginLabel.Visibility = Visibility.Hidden;
            loginButton.Visibility = Visibility.Hidden;
            emailTextBox.IsEnabled = false;
        }

        private void Exit(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
        private void Minimize(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void ShowPassword(object sender, RoutedEventArgs e)
        {
            PTextBox.Text = PPasswordBox.Password;
            PTextBox.Visibility = Visibility.Visible;
            PPasswordBox.Visibility = Visibility.Collapsed;
        }
        private void HidePassword(object sender, RoutedEventArgs e)
        {
            PPasswordBox.Password = PTextBox.Text;
            PPasswordBox.Visibility = Visibility.Visible;
            PTextBox.Visibility = Visibility.Collapsed;
        }
        private void PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is RegisterViewModel viewModel)
            {
                viewModel.Password = PPasswordBox.Password;
            }
        }

        private void ShowConfirmPassword(object sender, RoutedEventArgs e)
        {
            CPTextBox.Text = CPPasswordBox.Password;
            CPTextBox.Visibility = Visibility.Visible;
            CPPasswordBox.Visibility = Visibility.Collapsed;
        }
        private void HideConfirmPassword(object sender, RoutedEventArgs e)
        {
            CPPasswordBox.Password = CPTextBox.Text;
            CPPasswordBox.Visibility = Visibility.Visible;
            CPTextBox.Visibility = Visibility.Collapsed;
        }
        private void ConfirmPasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is RegisterViewModel viewModel)
            {
                viewModel.ConfirmPassword = CPPasswordBox.Password;
            }
        }
    }
}
