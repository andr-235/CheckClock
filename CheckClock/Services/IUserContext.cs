using CheckClock.Models;
using System;

namespace CheckClock.Services
{
    public interface IUserContext
    {
        User? CurrentUser { get; }
        Guid? CurrentUserId { get; }
        event EventHandler? UserChanged;
        void SetUser(User? user);
    }
}

