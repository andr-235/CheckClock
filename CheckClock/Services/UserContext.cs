using CheckClock.Models;
using System;
using Microsoft.Extensions.Logging;

namespace CheckClock.Services
{
    public class UserContext : IUserContext
    {
        private User? _currentUser;
        private readonly ILogger<UserContext>? _logger;

        public UserContext(ILogger<UserContext>? logger = null)
        {
            _logger = logger;
        }

        public User? CurrentUser
        {
            get => _currentUser;
            private set
            {
                if (_currentUser?.Id != value?.Id)
                {
                    _currentUser = value;
                    UserChanged?.Invoke(this, EventArgs.Empty);
                    _logger?.LogInformation("Текущий пользователь изменен: {Username}", value?.Username ?? "null");
                }
            }
        }

        public Guid? CurrentUserId => CurrentUser?.Id;

        public event EventHandler? UserChanged;

        public void SetUser(User? user)
        {
            CurrentUser = user;
        }
    }
}

