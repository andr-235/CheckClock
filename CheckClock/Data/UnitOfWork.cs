using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Data
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly CheckClockDbContext _context;
        private readonly ILogger<UnitOfWork>? _logger;
        private IDbContextTransaction? _transaction;

        public UnitOfWork(CheckClockDbContext context, ILogger<UnitOfWork>? logger = null)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger;
        }

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _context.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при сохранении изменений");
                throw;
            }
        }

        public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_transaction != null)
            {
                throw new InvalidOperationException("Транзакция уже начата");
            }

            _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            _logger?.LogDebug("Транзакция начата");
        }

        public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_transaction == null)
            {
                throw new InvalidOperationException("Транзакция не начата");
            }

            try
            {
                await _transaction.CommitAsync(cancellationToken);
                _logger?.LogDebug("Транзакция зафиксирована");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при фиксации транзакции");
                await RollbackTransactionAsync(cancellationToken);
                throw;
            }
            finally
            {
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_transaction == null)
            {
                return;
            }

            try
            {
                await _transaction.RollbackAsync(cancellationToken);
                _logger?.LogDebug("Транзакция отменена");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при откате транзакции");
                throw;
            }
            finally
            {
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public void Dispose()
        {
            _transaction?.Dispose();
            _context?.Dispose();
        }
    }
}

