using CheckClock.Services;
using CheckClock.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;

namespace CheckClock.Views
{
    public sealed partial class LoginPage : Page
    {
        public LoginViewModel ViewModel { get; }

        public LoginPage(LoginViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            DataContext = ViewModel;
            
            ViewModel.LoginSuccess += ViewModel_LoginSuccess;
            ViewModel.PropertyChanged += ViewModel_PropertyChanged;
            
            UpdateUI();
        }

        private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ViewModel.IsRegisterMode) || 
                e.PropertyName == nameof(ViewModel.IsLoading) ||
                e.PropertyName == nameof(ViewModel.ErrorMessage))
            {
                UpdateUI();
            }
        }

        private void UpdateUI()
        {
            if (ViewModel.IsRegisterMode)
            {
                TitleText.Text = "Регистрация";
                ActionButton.Content = "Зарегистрироваться";
                ActionButton.Command = ViewModel.RegisterCommand;
                SwitchModeButton.Content = "Уже есть аккаунт? Войти";
            }
            else
            {
                TitleText.Text = "Вход";
                ActionButton.Content = "Войти";
                ActionButton.Command = ViewModel.LoginCommand;
                SwitchModeButton.Content = "Нет аккаунта? Зарегистрироваться";
            }

            ErrorMessageText.Visibility = string.IsNullOrEmpty(ViewModel.ErrorMessage) 
                ? Visibility.Collapsed 
                : Visibility.Visible;

            LoadingProgressBar.Visibility = ViewModel.IsLoading 
                ? Visibility.Visible 
                : Visibility.Collapsed;

            ActionButton.IsEnabled = !ViewModel.IsLoading;
            SwitchModeButton.IsEnabled = !ViewModel.IsLoading;
            UsernameTextBox.IsEnabled = !ViewModel.IsLoading;
            PasswordBox.IsEnabled = !ViewModel.IsLoading;
        }

        private void ViewModel_LoginSuccess(object? sender, EventArgs e)
        {
            var mainWindow = App.GetService<MainWindow>();
            if (mainWindow != null)
            {
                mainWindow.ShowMainContent();
            }
        }

        private void UsernameTextBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter)
            {
                PasswordBox.Focus(FocusState.Programmatic);
                e.Handled = true;
            }
        }

        private void PasswordBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter)
            {
                if (ViewModel.IsRegisterMode && ViewModel.RegisterCommand.CanExecute(null))
                {
                    ViewModel.RegisterCommand.Execute(null);
                }
                else if (!ViewModel.IsRegisterMode && ViewModel.LoginCommand.CanExecute(null))
                {
                    ViewModel.LoginCommand.Execute(null);
                }
                e.Handled = true;
            }
        }
    }
}

