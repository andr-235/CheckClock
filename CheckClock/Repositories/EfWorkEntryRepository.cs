using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CheckClock.Data;
using CheckClock.Exceptions;
using CheckClock.Models;
using CheckClock.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CheckClock.Repositories
{
    public class EfWorkEntryRepository : IWorkEntryRepository
    {
        private readonly IDbContextFactory<CheckClockDbContext> _contextFactory;
        private readonly ILogger<EfWorkEntryRepository>? _logger;
        private readonly IRetryService? _retryService;
        private readonly IUserContext _userContext;

        public EfWorkEntryRepository(
            IDbContextFactory<CheckClockDbContext> contextFactory,
            IUserContext userContext,
            ILogger<EfWorkEntryRepository>? logger = null,
            IRetryService? retryService = null)
        {
            _contextFactory = contextFactory;
            _userContext = userContext ?? throw new ArgumentNullException(nameof(userContext));
            _logger = logger;
            _retryService = retryService;
        }

        public async Task AddOrUpdateAsync(WorkEntry entry, CancellationToken cancellationToken = default)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            try
            {
                if (_retryService != null)
                {
                    await _retryService.ExecuteWithRetryAsync(async ct =>
                    {
                        await using var context = await _contextFactory.CreateDbContextAsync();
                        
                        var userId = _userContext.CurrentUserId;
                        if (!userId.HasValue)
                        {
                            throw new InvalidOperationException("Пользователь не авторизован");
                        }

                        var existing = await context.WorkEntries.FindAsync(new object[] { entry.Id }, ct);
                        if (existing != null)
                        {
                            if (existing.UserId != userId.Value)
                            {
                                throw new UnauthorizedAccessException("Нет доступа к этой записи");
                            }
                            existing.Date = entry.Date;
                            existing.Start = entry.Start;
                            existing.End = entry.End;
                            existing.Note = entry.Note;
                            existing.Category = entry.Category;
                            context.WorkEntries.Update(existing);
                        }
                        else
                        {
                            entry.UserId = userId.Value;
                            await context.WorkEntries.AddAsync(entry, ct);
                        }

                        await context.SaveChangesAsync(ct);
                    }, maxRetries: 3, cancellationToken: cancellationToken);
                }
                else
                {
                    await using var context = await _contextFactory.CreateDbContextAsync();
                    
                    var userId = _userContext.CurrentUserId;
                    if (!userId.HasValue)
                    {
                        throw new InvalidOperationException("Пользователь не авторизован");
                    }

                    var existing = await context.WorkEntries.FindAsync(new object[] { entry.Id }, cancellationToken);
                    if (existing != null)
                    {
                        if (existing.UserId != userId.Value)
                        {
                            throw new UnauthorizedAccessException("Нет доступа к этой записи");
                        }
                        existing.Date = entry.Date;
                        existing.Start = entry.Start;
                        existing.End = entry.End;
                        existing.Note = entry.Note;
                        existing.Category = entry.Category;
                        context.WorkEntries.Update(existing);
                    }
                    else
                    {
                        entry.UserId = userId.Value;
                        await context.WorkEntries.AddAsync(entry, cancellationToken);
                    }

                    await context.SaveChangesAsync(cancellationToken);
                }
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger?.LogWarning(ex, "Конфликт параллельного доступа при сохранении записи");
                throw new DatabaseException("Запись была изменена другим пользователем. Обновите данные и попробуйте снова.", ex);
            }
            catch (DbUpdateException ex)
            {
                _logger?.LogError(ex, "Ошибка при сохранении записи");
                throw new DatabaseException($"Ошибка при сохранении записи: {ex.Message}", ex);
            }
        }

        public async Task<List<WorkEntry>> GetByDateAsync(DateTime date, CancellationToken cancellationToken = default)
        {
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "A", location = "EfWorkEntryRepository.cs:94", message = "GetByDateAsync entry", data = new { date = date.ToString("yyyy-MM-dd") }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "B", location = "EfWorkEntryRepository.cs:100", message = "Context created, checking table schema", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                
                // #region agent log
                try {
                    var connection = context.Database.GetDbConnection();
                    await connection.OpenAsync(cancellationToken);
                    using var command = connection.CreateCommand();
                    command.CommandText = "PRAGMA table_info(WorkEntries)";
                    using var reader = await command.ExecuteReaderAsync(cancellationToken);
                    var columns = new System.Collections.Generic.List<string>();
                    while (await reader.ReadAsync(cancellationToken)) {
                        var colName = reader.GetString(1);
                        columns.Add(colName);
                    }
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "EfWorkEntryRepository.cs:110", message = "Table columns", data = new { columns = columns.ToArray(), hasCategory = columns.Contains("Category") }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                } catch (Exception schemaEx) {
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "EfWorkEntryRepository.cs:118", message = "Schema check error", data = new { error = schemaEx.Message }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                }
                // #endregion
                
                var userId = _userContext.CurrentUserId;
                if (!userId.HasValue)
                {
                    return new List<WorkEntry>();
                }

                var query = context.WorkEntries
                    .AsNoTracking()
                    .Where(e => e.Date.Date == date.Date && e.UserId == userId.Value)
                    .OrderBy(e => e.Start)
                    .Select(e => new WorkEntry
                    {
                        Id = e.Id,
                        Date = e.Date,
                        Start = e.Start,
                        End = e.End,
                        Note = e.Note,
                        Category = e.Category,
                        UserId = e.UserId
                    });
                
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "EfWorkEntryRepository.cs:120", message = "Query built, before ToListAsync", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                
                var result = await query.ToListAsync(cancellationToken);
                
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "E", location = "EfWorkEntryRepository.cs:125", message = "GetByDateAsync success", data = new { count = result.Count }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                
                return result;
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "F", location = "EfWorkEntryRepository.cs:132", message = "GetByDateAsync error", data = new { error = ex.ToString(), message = ex.Message, innerException = ex.InnerException?.Message }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                _logger?.LogError(ex, "Ошибка при загрузке записей");
                throw new DatabaseException($"Ошибка при загрузке записей: {ex.Message}", ex);
            }
        }

        public async Task<List<WorkEntry>> GetRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
        {
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "A", location = "EfWorkEntryRepository.cs:122", message = "GetRangeAsync entry", data = new { from = from.ToString("yyyy-MM-dd"), to = to.ToString("yyyy-MM-dd") }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                
                var userId = _userContext.CurrentUserId;
                if (!userId.HasValue)
                {
                    return new List<WorkEntry>();
                }

                var query = context.WorkEntries
                    .AsNoTracking()
                    .Where(e => e.Date.Date >= from.Date && e.Date.Date <= to.Date && e.UserId == userId.Value)
                    .OrderBy(e => e.Date)
                    .ThenBy(e => e.Start)
                    .Select(e => new WorkEntry
                    {
                        Id = e.Id,
                        Date = e.Date,
                        Start = e.Start,
                        End = e.End,
                        Note = e.Note,
                        Category = e.Category,
                        UserId = e.UserId
                    });
                
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "EfWorkEntryRepository.cs:140", message = "GetRangeAsync query built, before ToListAsync", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                
                var result = await query.ToListAsync(cancellationToken);
                
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "E", location = "EfWorkEntryRepository.cs:145", message = "GetRangeAsync success", data = new { count = result.Count }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                
                return result;
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "F", location = "EfWorkEntryRepository.cs:152", message = "GetRangeAsync error", data = new { error = ex.ToString(), message = ex.Message, innerException = ex.InnerException?.Message }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
                _logger?.LogError(ex, "Ошибка при загрузке записей за период");
                throw new DatabaseException($"Ошибка при загрузке записей за период: {ex.Message}", ex);
            }
        }

        public async IAsyncEnumerable<WorkEntry> GetRangeAsyncEnumerable(DateTime from, DateTime to, int? skip = null, int? take = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            
            var userId = _userContext.CurrentUserId;
            if (!userId.HasValue)
            {
                yield break;
            }

            var orderedQuery = context.WorkEntries
                .AsNoTracking()
                .Where(e => e.Date.Date >= from.Date && e.Date.Date <= to.Date && e.UserId == userId.Value)
                .OrderBy(e => e.Date)
                .ThenBy(e => e.Start)
                .Select(e => new WorkEntry
                {
                    Id = e.Id,
                    Date = e.Date,
                    Start = e.Start,
                    End = e.End,
                    Note = e.Note,
                    Category = e.Category,
                    UserId = e.UserId
                });

            IQueryable<WorkEntry> query = orderedQuery;

            if (skip.HasValue)
            {
                query = query.Skip(skip.Value);
            }

            if (take.HasValue)
            {
                query = query.Take(take.Value);
            }

            await foreach (var entry in query.AsAsyncEnumerable().WithCancellation(cancellationToken))
            {
                yield return entry;
            }
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            try
            {
                if (_retryService != null)
                {
                    await _retryService.ExecuteWithRetryAsync(async ct =>
                    {
                        await using var context = await _contextFactory.CreateDbContextAsync();
                        
                        var userId = _userContext.CurrentUserId;
                        if (!userId.HasValue)
                        {
                            throw new InvalidOperationException("Пользователь не авторизован");
                        }

                        var entry = await context.WorkEntries.FindAsync(new object[] { id }, ct);
                        if (entry != null)
                        {
                            if (entry.UserId != userId.Value)
                            {
                                throw new UnauthorizedAccessException("Нет доступа к этой записи");
                            }
                            context.WorkEntries.Remove(entry);
                            await context.SaveChangesAsync(ct);
                        }
                    }, maxRetries: 3, cancellationToken: cancellationToken);
                }
                else
                {
                    await using var context = await _contextFactory.CreateDbContextAsync();
                    
                    var userId = _userContext.CurrentUserId;
                    if (!userId.HasValue)
                    {
                        throw new InvalidOperationException("Пользователь не авторизован");
                    }

                    var entry = await context.WorkEntries.FindAsync(new object[] { id }, cancellationToken);
                    if (entry != null)
                    {
                        if (entry.UserId != userId.Value)
                        {
                            throw new UnauthorizedAccessException("Нет доступа к этой записи");
                        }
                        context.WorkEntries.Remove(entry);
                        await context.SaveChangesAsync(cancellationToken);
                    }
                }
            }
            catch (DbUpdateException ex)
            {
                _logger?.LogError(ex, "Ошибка при удалении записи");
                throw new DatabaseException($"Ошибка при удалении записи: {ex.Message}", ex);
            }
        }
    }
}

