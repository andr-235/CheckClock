using CheckClock.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public interface IImportService
    {
        Task<ImportResult> ImportFromCsvAsync(string filePath, CancellationToken cancellationToken = default);
        
        Task<ImportResult> ImportFromJsonAsync(string filePath, CancellationToken cancellationToken = default);
        
        ImportResult ValidateImportData(List<WorkEntry> entries);
        
        Task<ImportResult> ImportEntriesAsync(List<WorkEntry> entries, ImportConflictResolution resolution, CancellationToken cancellationToken = default);
    }

    public enum ImportConflictResolution
    {
        Skip,
        Replace,
        Merge
    }
}

