using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public interface IRetryService
    {
        Task<T> ExecuteWithRetryAsync<T>(Func<CancellationToken, Task<T>> operation, int maxRetries = 3, TimeSpan? delay = null, CancellationToken cancellationToken = default);
        Task ExecuteWithRetryAsync(Func<CancellationToken, Task> operation, int maxRetries = 3, TimeSpan? delay = null, CancellationToken cancellationToken = default);
    }

    public class RetryService : IRetryService
    {
        private readonly ILogger<RetryService>? _logger;

        public RetryService(ILogger<RetryService>? logger = null)
        {
            _logger = logger;
        }

        public async Task<T> ExecuteWithRetryAsync<T>(Func<CancellationToken, Task<T>> operation, int maxRetries = 3, TimeSpan? delay = null, CancellationToken cancellationToken = default)
        {
            var retryDelay = delay ?? TimeSpan.FromMilliseconds(100);
            var attempt = 0;

            while (attempt < maxRetries)
            {
                try
                {
                    return await operation(cancellationToken);
                }
                catch (Exception ex) when (IsRetryableException(ex) && attempt < maxRetries - 1)
                {
                    attempt++;
                    _logger?.LogWarning(ex, "Повторная попытка {Attempt}/{MaxRetries}", attempt, maxRetries);
                    await Task.Delay(retryDelay, cancellationToken);
                    retryDelay = TimeSpan.FromMilliseconds(retryDelay.TotalMilliseconds * 2);
                }
            }

            return await operation(cancellationToken);
        }

        public async Task ExecuteWithRetryAsync(Func<CancellationToken, Task> operation, int maxRetries = 3, TimeSpan? delay = null, CancellationToken cancellationToken = default)
        {
            await ExecuteWithRetryAsync(async ct =>
            {
                await operation(ct);
                return true;
            }, maxRetries, delay, cancellationToken);
        }

        private static bool IsRetryableException(Exception ex)
        {
            return ex is Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException ||
                   ex is Microsoft.EntityFrameworkCore.DbUpdateException ||
                   (ex.InnerException != null && IsRetryableException(ex.InnerException));
        }
    }
}

