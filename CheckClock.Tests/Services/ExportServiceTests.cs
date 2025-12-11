using CheckClock.Models;
using CheckClock.Repositories;
using CheckClock.Services;
using Moq;
using Microsoft.Extensions.Logging;

namespace CheckClock.Tests.Services;

public class ExportServiceTests
{
    private readonly Mock<IWorkEntryRepository> _repositoryMock;
    private readonly ExportService _service;

    public ExportServiceTests()
    {
        _repositoryMock = new Mock<IWorkEntryRepository>();
        _service = new ExportService(_repositoryMock.Object, null);
    }

    [Fact]
    public async Task ExportToCsvAsync_ShouldCreateValidCsv()
    {
        var from = DateTime.Today;
        var to = from.AddDays(1);
        var entries = new List<WorkEntry>
        {
            new WorkEntry
            {
                Date = from,
                Start = TimeSpan.FromHours(9),
                End = TimeSpan.FromHours(17),
                Note = "Test note"
            }
        };

        _repositoryMock.Setup(r => r.GetRangeAsync(from, to, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries);

        var tempFile = Path.GetTempFileName();
        try
        {
            await _service.ExportToCsvAsync(from, to, tempFile);

            var content = await File.ReadAllTextAsync(tempFile);
            Assert.Contains("Дата,Начало,Окончание", content);
            Assert.Contains("09:00", content);
            Assert.Contains("17:00", content);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ExportToJsonAsync_ShouldCreateValidJson()
    {
        var from = DateTime.Today;
        var to = from.AddDays(1);
        var entries = new List<WorkEntry>
        {
            new WorkEntry
            {
                Date = from,
                Start = TimeSpan.FromHours(9),
                End = TimeSpan.FromHours(17),
                Note = "Test note"
            }
        };

        _repositoryMock.Setup(r => r.GetRangeAsync(from, to, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries);

        var tempFile = Path.GetTempFileName();
        try
        {
            await _service.ExportToJsonAsync(from, to, tempFile);

            var content = await File.ReadAllTextAsync(tempFile);
            Assert.Contains("\"Date\"", content);
            Assert.Contains("\"Start\"", content);
            Assert.Contains("\"End\"", content);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }
}

