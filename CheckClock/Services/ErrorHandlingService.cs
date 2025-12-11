using CheckClock.Exceptions;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public interface IErrorHandlingService
    {
        Task<T> HandleAsync<T>(Func<Task<T>> operation, string operationName);
        Task HandleAsync(Func<Task> operation, string operationName);
        string GetUserFriendlyMessage(Exception exception);
    }

    public class ErrorHandlingService : IErrorHandlingService
    {
        private readonly ILogger<ErrorHandlingService>? _logger;

        public ErrorHandlingService(ILogger<ErrorHandlingService>? logger = null)
        {
            _logger = logger;
        }

        public async Task<T> HandleAsync<T>(Func<Task<T>> operation, string operationName)
        {
            try
            {
                return await operation();
            }
            catch (Exception ex)
            {
                LogError(ex, operationName);
                throw;
            }
        }

        public async Task HandleAsync(Func<Task> operation, string operationName)
        {
            try
            {
                await operation();
            }
            catch (Exception ex)
            {
                LogError(ex, operationName);
                throw;
            }
        }

        public string GetUserFriendlyMessage(Exception exception)
        {
            return exception switch
            {
                WorkEntryValidationException ve => string.Join("; ", ve.ValidationErrors),
                DatabaseException de => de.Message,
                ArgumentNullException ane => $"Не указан обязательный параметр: {ane.ParamName}",
                ArgumentException ae => $"Некорректный параметр: {ae.Message}",
                InvalidOperationException ioe => ioe.Message,
                _ => "Произошла непредвиденная ошибка. Попробуйте еще раз или обратитесь в поддержку."
            };
        }

        private void LogError(Exception exception, string operationName)
        {
            var logLevel = exception switch
            {
                WorkEntryValidationException => LogLevel.Warning,
                DatabaseException => LogLevel.Error,
                _ => LogLevel.Error
            };

            _logger?.Log(
                logLevel,
                exception,
                "Ошибка при выполнении операции {OperationName}: {Message}",
                operationName,
                exception.Message);
        }
    }
}

