using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public interface ICacheService
    {
        Task<HashSet<DateTime>> GetOrSetDatesWithEntriesAsync(DateTime month, Func<Task<HashSet<DateTime>>> factory, CancellationToken cancellationToken = default);
        void InvalidateDatesCache(DateTime? month = null);
        Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null, CancellationToken cancellationToken = default);
        void Invalidate(string key);
    }

    public class CacheService : ICacheService
    {
        private readonly IMemoryCache _cache;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, System.Threading.SemaphoreSlim> _semaphores = new();
        private const string DatesCachePrefix = "dates_";

        public CacheService(IMemoryCache cache)
        {
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        }

        public async Task<HashSet<DateTime>> GetOrSetDatesWithEntriesAsync(DateTime month, Func<Task<HashSet<DateTime>>> factory, CancellationToken cancellationToken = default)
        {
            var key = $"{DatesCachePrefix}{month:yyyy-MM}";
            return await GetOrSetAsync(key, factory, TimeSpan.FromHours(1), cancellationToken);
        }

        public void InvalidateDatesCache(DateTime? month = null)
        {
            if (month.HasValue)
            {
                var key = $"{DatesCachePrefix}{month.Value:yyyy-MM}";
                _cache.Remove(key);
            }
        }

        public async Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
        {
            if (_cache.TryGetValue(key, out T? cachedValue))
            {
                return cachedValue!;
            }

            var semaphore = _semaphores.GetOrAdd(key, _ => new System.Threading.SemaphoreSlim(1, 1));
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                if (_cache.TryGetValue(key, out cachedValue))
                {
                    return cachedValue!;
                }

                var value = await factory();
                var options = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = expiration ?? TimeSpan.FromMinutes(30),
                    Size = 1,
                    Priority = Microsoft.Extensions.Caching.Memory.CacheItemPriority.Normal
                };
                _cache.Set(key, value, options);
                return value;
            }
            finally
            {
                semaphore.Release();
                _semaphores.TryRemove(key, out _);
            }
        }

        public void Invalidate(string key)
        {
            _cache.Remove(key);
        }
    }
}

