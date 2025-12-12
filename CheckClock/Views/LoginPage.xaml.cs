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
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "LoginPage.xaml.cs:10", message = "LoginPage constructor entry", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            try
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "LoginPage.xaml.cs:15", message = "Before InitializeComponent", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                InitializeComponent();

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "LoginPage.xaml.cs:21", message = "After InitializeComponent", data = new { hasContent = Content != null }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
                DataContext = ViewModel;
                
                ViewModel.LoginSuccess += ViewModel_LoginSuccess;
                ViewModel.PropertyChanged += ViewModel_PropertyChanged;
                
                UpdateUI();

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "LoginPage.xaml.cs:33", message = "LoginPage constructor completed", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "LoginPage.xaml.cs:37", message = "Exception in LoginPage constructor", data = new { ex = ex.ToString(), message = ex.Message, stackTrace = ex.StackTrace }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                throw;
            }
        }

        private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ViewModel.IsRegisterMode) || 
                e.PropertyName == nameof(ViewModel.IsLoading) ||
                e.PropertyName == nameof(ViewModel.ErrorMessage))
            {
                UpdateUI();
            }
            else if (e.PropertyName == nameof(ViewModel.Password))
            {
                if (PasswordBox.Password != ViewModel.Password)
                {
                    PasswordBox.Password = ViewModel.Password;
                }
            }
        }

        private void PasswordBox_PasswordChanged(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (PasswordBox.Password != ViewModel.Password)
            {
                ViewModel.Password = PasswordBox.Password;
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

            var isEnabled = !ViewModel.IsLoading;
            ActionButton.IsEnabled = isEnabled;
            SwitchModeButton.IsEnabled = isEnabled;
            UsernameTextBox.IsEnabled = isEnabled;
            PasswordBox.IsEnabled = isEnabled;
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

