using System;
using System.Collections.Generic;
using System.Linq;

namespace CheckClock.Exceptions
{
    public class WorkEntryValidationException : Exception
    {
        public IEnumerable<string> ValidationErrors { get; }

        public WorkEntryValidationException(IEnumerable<string> validationErrors)
            : base($"Ошибки валидации: {string.Join("; ", validationErrors)}")
        {
            ValidationErrors = validationErrors;
        }

        public WorkEntryValidationException(string message)
            : base(message)
        {
            ValidationErrors = new[] { message };
        }
    }
}

