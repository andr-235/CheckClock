using CheckClock.Commands;
using CheckClock.Services;
using Microsoft.Extensions.Logging;
using System;
using System.Windows.Input;

namespace CheckClock.ViewModels
{
    public class LoginViewModel : ViewModelBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<LoginViewModel>? _logger;
        private string _username = string.Empty;
        private string _password = string.Empty;
        private bool _isRegisterMode;
        private string? _errorMessage;
        private bool _isLoading;

        public LoginViewModel(
            IAuthService authService,
            ILogger<LoginViewModel>? logger = null)
        {
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            _logger = logger;
            
            LoginCommand = new AsyncRelayCommand(LoginAsync, CanLogin);
            RegisterCommand = new AsyncRelayCommand(RegisterAsync, CanRegister);
            SwitchModeCommand = new RelayCommand(SwitchMode);
        }

        public string Username
        {
            get => _username;
            set
            {
                if (SetProperty(ref _username, value))
                {
                    RaiseCanExecuteChanged(LoginCommand);
                    RaiseCanExecuteChanged(RegisterCommand);
                    ErrorMessage = null;
                }
            }
        }

        public string Password
        {
            get => _password;
            set
            {
                if (SetProperty(ref _password, value))
                {
                    RaiseCanExecuteChanged(LoginCommand);
                    RaiseCanExecuteChanged(RegisterCommand);
                    ErrorMessage = null;
                }
            }
        }

        public bool IsRegisterMode
        {
            get => _isRegisterMode;
            set
            {
                if (SetProperty(ref _isRegisterMode, value))
                {
                    ErrorMessage = null;
                    RaiseCanExecuteChanged(LoginCommand);
                    RaiseCanExecuteChanged(RegisterCommand);
                }
            }
        }

        public string? ErrorMessage
        {
            get => _errorMessage;
            private set => SetProperty(ref _errorMessage, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set => SetProperty(ref _isLoading, value);
        }

        public ICommand LoginCommand { get; }
        public ICommand RegisterCommand { get; }
        public ICommand SwitchModeCommand { get; }

        public event EventHandler? LoginSuccess;

        private bool CanLogin()
        {
            return !IsLoading && !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);
        }

        private bool CanRegister()
        {
            return !IsLoading && !string.IsNullOrWhiteSpace(Username) && Username.Length >= 3 && !string.IsNullOrWhiteSpace(Password) && Password.Length >= 6;
        }

        private void SwitchMode()
        {
            IsRegisterMode = !IsRegisterMode;
            ErrorMessage = null;
        }

        private async System.Threading.Tasks.Task LoginAsync()
        {
            if (!CanLogin())
                return;

            try
            {
                IsLoading = true;
                ErrorMessage = null;

                var success = await _authService.LoginAsync(Username, Password);
                if (success)
                {
                    _logger?.LogInformation("Пользователь успешно вошел: {Username}", Username);
                    LoginSuccess?.Invoke(this, EventArgs.Empty);
                }
                else
                {
                    ErrorMessage = "Неверное имя пользователя или пароль";
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при входе");
                ErrorMessage = $"Ошибка при входе: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async System.Threading.Tasks.Task RegisterAsync()
        {
            if (!CanRegister())
                return;

            try
            {
                IsLoading = true;
                ErrorMessage = null;

                var success = await _authService.RegisterAsync(Username, Password);
                if (success)
                {
                    _logger?.LogInformation("Пользователь зарегистрирован: {Username}", Username);
                    var loginSuccess = await _authService.LoginAsync(Username, Password);
                    if (loginSuccess)
                    {
                        LoginSuccess?.Invoke(this, EventArgs.Empty);
                    }
                    else
                    {
                        ErrorMessage = "Регистрация успешна, но вход не выполнен. Попробуйте войти вручную.";
                    }
                }
                else
                {
                    ErrorMessage = "Не удалось зарегистрироваться. Возможно, пользователь с таким именем уже существует.";
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при регистрации");
                ErrorMessage = $"Ошибка при регистрации: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void RaiseCanExecuteChanged(ICommand? command)
        {
            if (command == null) return;
            
            switch (command)
            {
                case RelayCommand relayCommand:
                    relayCommand.RaiseCanExecuteChanged();
                    break;
                case AsyncRelayCommand asyncRelayCommand:
                    asyncRelayCommand.RaiseCanExecuteChanged();
                    break;
            }
        }
    }
}

