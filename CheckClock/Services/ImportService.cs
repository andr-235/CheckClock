using CheckClock.Exceptions;
using CheckClock.Models;
using CheckClock.Repositories;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public class ImportService : IImportService
    {
        private readonly IWorkEntryService _workEntryService;
        private readonly IWorkEntryValidationService _validationService;
        private readonly ILogger<ImportService>? _logger;

        public ImportService(
            IWorkEntryService workEntryService,
            IWorkEntryValidationService validationService,
            ILogger<ImportService>? logger = null)
        {
            _workEntryService = workEntryService ?? throw new ArgumentNullException(nameof(workEntryService));
            _validationService = validationService ?? throw new ArgumentNullException(nameof(validationService));
            _logger = logger;
        }

        public async Task<ImportResult> ImportFromCsvAsync(string filePath, CancellationToken cancellationToken = default)
        {
            try
            {
                var lines = await File.ReadAllLinesAsync(filePath, Encoding.UTF8, cancellationToken);
                if (lines.Length < 2)
                {
                    throw new InvalidOperationException("CSV файл должен содержать заголовок и хотя бы одну строку данных");
                }

                var entries = new List<WorkEntry>();
                var errors = new List<string>();

                for (int i = 1; i < lines.Length; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    try
                    {
                        var line = lines[i];
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        var parts = ParseCsvLine(line);
                        if (parts.Length < 3)
                        {
                            errors.Add($"Строка {i + 1}: недостаточно данных");
                            continue;
                        }

                        var entry = new WorkEntry
                        {
                            Date = DateTime.ParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                            Start = TimeSpan.ParseExact(parts[1], @"hh\:mm", CultureInfo.InvariantCulture),
                            End = TimeSpan.ParseExact(parts[2], @"hh\:mm", CultureInfo.InvariantCulture),
                            Category = parts.Length > 5 ? (parts[5].Trim('"') ?? "Дежурство") : "Дежурство",
                            Note = parts.Length > 6 ? parts[6].Trim('"') : null
                        };

                        entries.Add(entry);
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"Строка {i + 1}: {ex.Message}");
                    }
                }

                var validationResult = ValidateImportData(entries);
                validationResult.Errors.AddRange(errors);
                validationResult.TotalRecords = lines.Length - 1;

                return validationResult;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при импорте из CSV");
                throw new InvalidOperationException($"Ошибка при импорте из CSV: {ex.Message}", ex);
            }
        }

        public async Task<ImportResult> ImportFromJsonAsync(string filePath, CancellationToken cancellationToken = default)
        {
            try
            {
                var json = await File.ReadAllTextAsync(filePath, Encoding.UTF8, cancellationToken);
                var entries = JsonSerializer.Deserialize<List<WorkEntry>>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (entries == null || entries.Count == 0)
                {
                    throw new InvalidOperationException("JSON файл не содержит данных");
                }

                var result = ValidateImportData(entries);
                result.TotalRecords = entries.Count;

                return result;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при импорте из JSON");
                throw new InvalidOperationException($"Ошибка при импорте из JSON: {ex.Message}", ex);
            }
        }

        public ImportResult ValidateImportData(List<WorkEntry> entries)
        {
            var result = new ImportResult
            {
                TotalRecords = entries.Count
            };

            foreach (var entry in entries)
            {
                try
                {
                    var validationResult = _validationService.ValidateEntry(entry);
                    if (!validationResult.IsValid)
                    {
                        result.ErrorRecords++;
                        result.Errors.AddRange(validationResult.Errors.Select(e => $"{entry.Date:yyyy-MM-dd}: {e}"));
                        continue;
                    }

                    result.ImportedEntries.Add(entry);
                }
                catch (Exception ex)
                {
                    result.ErrorRecords++;
                    result.Errors.Add($"{entry.Date:yyyy-MM-dd}: {ex.Message}");
                }
            }

            result.SuccessfulRecords = result.ImportedEntries.Count;
            return result;
        }

        public async Task<ImportResult> ImportEntriesAsync(List<WorkEntry> entries, ImportConflictResolution resolution, CancellationToken cancellationToken = default)
        {
            var result = new ImportResult
            {
                TotalRecords = entries.Count
            };

            foreach (var entry in entries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var hasOverlap = await _validationService.HasTimeOverlapAsync(
                        entry.Date, entry.Start, entry.End, null, cancellationToken);

                    if (hasOverlap)
                    {
                        switch (resolution)
                        {
                            case ImportConflictResolution.Skip:
                                result.SkippedRecords++;
                                result.SkippedEntries.Add(entry);
                                continue;

                            case ImportConflictResolution.Replace:
                                var existingEntries = await _workEntryService.GetEntriesByDateAsync(entry.Date, cancellationToken);
                                var overlapping = existingEntries.Where(e =>
                                    (e.Start < entry.End && e.End > entry.Start)).ToList();
                                
                                foreach (var overlappingEntry in overlapping)
                                {
                                    await _workEntryService.DeleteEntryAsync(overlappingEntry.Id, cancellationToken);
                                }
                                break;

                            case ImportConflictResolution.Merge:
                                var existingForMerge = await _workEntryService.GetEntriesByDateAsync(entry.Date, cancellationToken);
                                var overlappingEntryForMerge = existingForMerge.FirstOrDefault(e =>
                                    (e.Start < entry.End && e.End > entry.Start));
                                
                                if (overlappingEntryForMerge != null)
                                {
                                    overlappingEntryForMerge.Start = TimeSpan.FromTicks(Math.Min(overlappingEntryForMerge.Start.Ticks, entry.Start.Ticks));
                                    overlappingEntryForMerge.End = TimeSpan.FromTicks(Math.Max(overlappingEntryForMerge.End.Ticks, entry.End.Ticks));
                                    entry.Id = overlappingEntryForMerge.Id;
                                }
                                break;
                        }
                    }

                    await _workEntryService.SaveEntryAsync(entry, cancellationToken);
                    result.SuccessfulRecords++;
                    result.ImportedEntries.Add(entry);
                }
                catch (WorkEntryValidationException ex)
                {
                    result.ErrorRecords++;
                    result.Errors.AddRange(ex.ValidationErrors.Select(e => $"{entry.Date:yyyy-MM-dd}: {e}"));
                }
                catch (Exception ex)
                {
                    result.ErrorRecords++;
                    result.Errors.Add($"{entry.Date:yyyy-MM-dd}: {ex.Message}");
                }
            }

            return result;
        }

        private string[] ParseCsvLine(string line)
        {
            var result = new List<string>();
            var current = new StringBuilder();
            var inQuotes = false;

            foreach (var c in line)
            {
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }

            result.Add(current.ToString());
            return result.ToArray();
        }
    }
}

