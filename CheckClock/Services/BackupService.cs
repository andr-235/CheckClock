using System;
using System.Data.Common;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using CheckClock.Data;

namespace CheckClock.Services
{
    public class BackupService : IBackupService
    {
        private readonly string _dbPath;
        private readonly IDbContextFactory<CheckClockDbContext> _contextFactory;
        private readonly ILogger<BackupService>? _logger;

        public BackupService(
            IDbContextFactory<CheckClockDbContext> contextFactory,
            ILogger<BackupService>? logger = null)
        {
            _dbPath = CheckClockDbContext.GetDatabasePath();
            _contextFactory = contextFactory;
            _logger = logger;
        }

        public async Task<string> CreateBackupAsync(string backupPath, CancellationToken cancellationToken = default)
        {
            try
            {
                var backupDir = Path.GetDirectoryName(backupPath);
                if (!string.IsNullOrEmpty(backupDir) && !Directory.Exists(backupDir))
                {
                    Directory.CreateDirectory(backupDir);
                }

                await using var context = await _contextFactory.CreateDbContextAsync();
                var connection = context.Database.GetDbConnection() as SqliteConnection;
                
                if (connection == null)
                {
                    throw new InvalidOperationException("Не удалось получить SqliteConnection из контекста");
                }

                if (connection.State != System.Data.ConnectionState.Open)
                {
                    await connection.OpenAsync(cancellationToken);
                }

                await Task.Run(() =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    using var backupConnection = new SqliteConnection($"Data Source={backupPath}");
                    backupConnection.Open();
                    connection.BackupDatabase(backupConnection);
                }, cancellationToken);

                _logger?.LogInformation("Резервная копия создана через Online Backup API: {BackupPath}", backupPath);

                return backupPath;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при создании резервной копии");
                throw new InvalidOperationException($"Ошибка при создании резервной копии: {ex.Message}", ex);
            }
        }

        public async Task RestoreBackupAsync(string backupPath, CancellationToken cancellationToken = default)
        {
            try
            {
                if (!File.Exists(backupPath))
                {
                    throw new FileNotFoundException("Резервная копия не найдена", backupPath);
                }

                var tempPath = _dbPath + ".tmp";
                
                if (File.Exists(_dbPath))
                {
                    await Task.Run(() => File.Move(_dbPath, tempPath, overwrite: true), cancellationToken);
                }

                try
                {
                    await using var backupConnection = new SqliteConnection($"Data Source={backupPath}");
                    await backupConnection.OpenAsync(cancellationToken);

                    await Task.Run(() =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        using var mainConnection = new SqliteConnection($"Data Source={_dbPath}");
                        mainConnection.Open();
                        backupConnection.BackupDatabase(mainConnection);
                    }, cancellationToken);

                    _logger?.LogInformation("Резервная копия восстановлена через Online Backup API: {BackupPath}", backupPath);

                    await using var context = await _contextFactory.CreateDbContextAsync();
                    await context.Database.MigrateAsync(cancellationToken);

                    if (File.Exists(tempPath))
                    {
                        await Task.Run(() => File.Delete(tempPath), cancellationToken);
                    }
                }
                catch
                {
                    if (File.Exists(tempPath))
                    {
                        await Task.Run(() => File.Move(tempPath, _dbPath, overwrite: true));
                    }
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при восстановлении резервной копии");
                throw new InvalidOperationException($"Ошибка при восстановлении резервной копии: {ex.Message}", ex);
            }
        }
    }
}

