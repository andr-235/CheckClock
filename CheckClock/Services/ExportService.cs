using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CheckClock.Models;
using CheckClock.Repositories;
using Microsoft.Extensions.Logging;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CheckClock.Services
{
    public class ExportService : IExportService
    {
        private readonly IWorkEntryRepository _repository;
        private readonly ILogger<ExportService>? _logger;
        private readonly IConfigurationService? _configurationService;

        public ExportService(
            IWorkEntryRepository repository, 
            ILogger<ExportService>? logger = null,
            IConfigurationService? configurationService = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _logger = logger;
            _configurationService = configurationService;
        }

        private async Task<List<WorkEntry>> GetEntriesAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
        {
            var entries = await _repository.GetRangeAsync(from, to, cancellationToken);
            return entries.OrderBy(e => e.Date).ThenBy(e => e.Start).ToList();
        }

        public async Task<string> ExportToCsvAsync(DateTime from, DateTime to, string filePath, CancellationToken cancellationToken = default)
        {
            try
            {
                var entries = await GetEntriesAsync(from, to, cancellationToken);
                var csv = new StringBuilder();

                csv.AppendLine("Дата,Начало,Окончание,Длительность (часы),Длительность (минуты),Ночные часы,Категория,Комментарий");

                var settings = _configurationService?.GetSettings();
                foreach (var entry in entries)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var date = entry.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    var start = entry.Start.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
                    var end = entry.End.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
                    var hours = entry.Duration.TotalHours.ToString("F2", CultureInfo.InvariantCulture);
                    var minutes = entry.Duration.TotalMinutes.ToString("F0", CultureInfo.InvariantCulture);
                    var nightHours = settings != null 
                        ? entry.CalculateNightHours(settings.NightStart, settings.NightEnd).TotalHours.ToString("F2", CultureInfo.InvariantCulture)
                        : "0.00";
                    var category = entry.Category?.Replace("\"", "\"\"") ?? "Дежурство";
                    var note = entry.Note?.Replace("\"", "\"\"") ?? string.Empty;

                    csv.AppendLine($"{date},{start},{end},{hours},{minutes},{nightHours},\"{category}\",\"{note}\"");
                }

                await File.WriteAllTextAsync(filePath, csv.ToString(), Encoding.UTF8, cancellationToken);
                _logger?.LogInformation("Данные экспортированы в CSV: {FilePath}", filePath);

                return filePath;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при экспорте в CSV");
                throw new InvalidOperationException($"Ошибка при экспорте в CSV: {ex.Message}", ex);
            }
        }

        public async Task<string> ExportToJsonAsync(DateTime from, DateTime to, string filePath, CancellationToken cancellationToken = default)
        {
            try
            {
                var entries = await GetEntriesAsync(from, to, cancellationToken);
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                var json = JsonSerializer.Serialize(entries, options);
                await File.WriteAllTextAsync(filePath, json, Encoding.UTF8, cancellationToken);

                _logger?.LogInformation("Данные экспортированы в JSON: {FilePath}", filePath);

                return filePath;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при экспорте в JSON");
                throw new InvalidOperationException($"Ошибка при экспорте в JSON: {ex.Message}", ex);
            }
        }

        public async Task<string> ExportToExcelAsync(DateTime from, DateTime to, string filePath, CancellationToken cancellationToken = default)
        {
            try
            {
                var entries = await GetEntriesAsync(from, to, cancellationToken);
                
                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("Рабочее время");

                WriteExcelHeader(worksheet);
                
                int row = 2;
                foreach (var entry in entries)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    WriteExcelRow(worksheet, row, entry);
                    row++;
                }

                worksheet.Columns().AdjustToContents();
                workbook.SaveAs(filePath);

                _logger?.LogInformation("Данные экспортированы в Excel: {FilePath}", filePath);
                return filePath;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при экспорте в Excel");
                throw new InvalidOperationException($"Ошибка при экспорте в Excel: {ex.Message}", ex);
            }
        }

        private void WriteExcelHeader(IXLWorksheet worksheet)
        {
            worksheet.Cell(1, 1).Value = "Дата";
            worksheet.Cell(1, 2).Value = "Начало";
            worksheet.Cell(1, 3).Value = "Окончание";
            worksheet.Cell(1, 4).Value = "Длительность (часы)";
            worksheet.Cell(1, 5).Value = "Длительность (минуты)";
            worksheet.Cell(1, 6).Value = "Ночные часы";
            worksheet.Cell(1, 7).Value = "Категория";
            worksheet.Cell(1, 8).Value = "Комментарий";

            var headerRange = worksheet.Range(1, 1, 1, 8);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        private void WriteExcelRow(IXLWorksheet worksheet, int row, WorkEntry entry)
        {
            var settings = _configurationService?.GetSettings();
            worksheet.Cell(row, 1).Value = entry.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            worksheet.Cell(row, 2).Value = entry.Start.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
            worksheet.Cell(row, 3).Value = entry.End.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
            worksheet.Cell(row, 4).Value = entry.Duration.TotalHours;
            worksheet.Cell(row, 5).Value = entry.Duration.TotalMinutes;
            worksheet.Cell(row, 6).Value = settings != null 
                ? entry.CalculateNightHours(settings.NightStart, settings.NightEnd).TotalHours
                : 0.0;
            worksheet.Cell(row, 7).Value = entry.Category ?? "Дежурство";
            worksheet.Cell(row, 8).Value = entry.Note ?? string.Empty;
        }

        public async Task<string> ExportToPdfAsync(DateTime from, DateTime to, string filePath, CancellationToken cancellationToken = default)
        {
            try
            {
                QuestPDF.Settings.License = LicenseType.Community;
                var entries = await GetEntriesAsync(from, to, cancellationToken);

                var document = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(2, Unit.Centimetre);
                        page.Header().Text("Отчет о рабочем времени").FontSize(20).Bold();
                        page.Content().Column(column =>
                        {
                            column.Item().Table(table =>
                            {
                                var settings = _configurationService?.GetSettings();
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn();
                                    columns.RelativeColumn();
                                    columns.RelativeColumn();
                                    columns.RelativeColumn();
                                    columns.RelativeColumn();
                                    columns.RelativeColumn();
                                    columns.RelativeColumn();
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Element(CellStyle).Text("Дата");
                                    header.Cell().Element(CellStyle).Text("Начало");
                                    header.Cell().Element(CellStyle).Text("Окончание");
                                    header.Cell().Element(CellStyle).Text("Длительность");
                                    header.Cell().Element(CellStyle).Text("Ночные часы");
                                    header.Cell().Element(CellStyle).Text("Категория");
                                    header.Cell().Element(CellStyle).Text("Комментарий");
                                });

                                foreach (var entry in entries)
                                {
                                    cancellationToken.ThrowIfCancellationRequested();
                                    var nightHours = settings != null 
                                        ? entry.CalculateNightHours(settings.NightStart, settings.NightEnd)
                                        : TimeSpan.Zero;
                                    table.Cell().Element(CellStyle).Text(entry.Date.ToString("yyyy-MM-dd"));
                                    table.Cell().Element(CellStyle).Text(entry.Start.ToString(@"hh\:mm"));
                                    table.Cell().Element(CellStyle).Text(entry.End.ToString(@"hh\:mm"));
                                    table.Cell().Element(CellStyle).Text($"{entry.Duration.Hours}ч {entry.Duration.Minutes}м");
                                    table.Cell().Element(CellStyle).Text($"{nightHours.Hours}ч {nightHours.Minutes}м");
                                    table.Cell().Element(CellStyle).Text(entry.Category ?? "Дежурство");
                                    table.Cell().Element(CellStyle).Text(entry.Note ?? string.Empty);
                                }
                            });
                        });
                    });
                });

                document.GeneratePdf(filePath);

                _logger?.LogInformation("Данные экспортированы в PDF: {FilePath}", filePath);
                return filePath;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при экспорте в PDF");
                throw new InvalidOperationException($"Ошибка при экспорте в PDF: {ex.Message}", ex);
            }
        }

        private static IContainer CellStyle(IContainer container)
        {
            return container
                .Border(1)
                .Padding(5)
                .AlignLeft()
                .AlignMiddle();
        }
    }
}
