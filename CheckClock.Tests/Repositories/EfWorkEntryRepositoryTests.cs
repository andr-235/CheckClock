using CheckClock.Data;
using CheckClock.Exceptions;
using CheckClock.Models;
using CheckClock.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CheckClock.Tests.Repositories;

public class EfWorkEntryRepositoryTests : IDisposable
{
    private readonly CheckClockDbContext _context;
    private readonly EfWorkEntryRepository _repository;

    public EfWorkEntryRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<CheckClockDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new CheckClockDbContext(options, null);
        _context.Database.EnsureCreated();

        var contextFactory = new TestDbContextFactory(_context);
        _repository = new EfWorkEntryRepository(contextFactory, null);
    }

    [Fact]
    public async Task AddOrUpdateAsync_ShouldAddNewEntry()
    {
        var entry = new WorkEntry
        {
            Date = DateTime.Today,
            Start = TimeSpan.FromHours(9),
            End = TimeSpan.FromHours(17)
        };

        await _repository.AddOrUpdateAsync(entry);

        var saved = await _context.WorkEntries.FindAsync(entry.Id);
        Assert.NotNull(saved);
        Assert.Equal(entry.Date, saved.Date);
    }

    [Fact]
    public async Task AddOrUpdateAsync_ShouldUpdateExistingEntry()
    {
        var entry = new WorkEntry
        {
            Date = DateTime.Today,
            Start = TimeSpan.FromHours(9),
            End = TimeSpan.FromHours(17)
        };

        await _repository.AddOrUpdateAsync(entry);

        entry.Note = "Updated note";
        await _repository.AddOrUpdateAsync(entry);

        var updated = await _context.WorkEntries.FindAsync(entry.Id);
        Assert.NotNull(updated);
        Assert.Equal("Updated note", updated.Note);
    }

    [Fact]
    public async Task GetByDateAsync_ShouldReturnEntriesForDate()
    {
        var date = DateTime.Today;
        var entry1 = new WorkEntry { Date = date, Start = TimeSpan.FromHours(9), End = TimeSpan.FromHours(12) };
        var entry2 = new WorkEntry { Date = date, Start = TimeSpan.FromHours(13), End = TimeSpan.FromHours(17) };
        var entry3 = new WorkEntry { Date = date.AddDays(1), Start = TimeSpan.FromHours(9), End = TimeSpan.FromHours(17) };

        await _repository.AddOrUpdateAsync(entry1);
        await _repository.AddOrUpdateAsync(entry2);
        await _repository.AddOrUpdateAsync(entry3);

        var results = await _repository.GetByDateAsync(date);

        Assert.Equal(2, results.Count);
        Assert.All(results, e => Assert.Equal(date.Date, e.Date.Date));
    }

    [Fact]
    public async Task GetRangeAsync_ShouldReturnEntriesInRange()
    {
        var start = DateTime.Today;
        var end = start.AddDays(2);

        var entry1 = new WorkEntry { Date = start, Start = TimeSpan.FromHours(9), End = TimeSpan.FromHours(17) };
        var entry2 = new WorkEntry { Date = start.AddDays(1), Start = TimeSpan.FromHours(9), End = TimeSpan.FromHours(17) };
        var entry3 = new WorkEntry { Date = start.AddDays(3), Start = TimeSpan.FromHours(9), End = TimeSpan.FromHours(17) };

        await _repository.AddOrUpdateAsync(entry1);
        await _repository.AddOrUpdateAsync(entry2);
        await _repository.AddOrUpdateAsync(entry3);

        var results = await _repository.GetRangeAsync(start, end);

        Assert.Equal(2, results.Count);
        Assert.All(results, e => Assert.True(e.Date >= start && e.Date <= end));
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveEntry()
    {
        var entry = new WorkEntry
        {
            Date = DateTime.Today,
            Start = TimeSpan.FromHours(9),
            End = TimeSpan.FromHours(17)
        };

        await _repository.AddOrUpdateAsync(entry);
        await _repository.DeleteAsync(entry.Id);

        var deleted = await _context.WorkEntries.FindAsync(entry.Id);
        Assert.Null(deleted);
    }

    [Fact]
    public async Task DeleteAsync_ShouldNotThrow_WhenEntryNotFound()
    {
        await _repository.DeleteAsync(Guid.NewGuid());
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}

internal class TestDbContextFactory : IDbContextFactory<CheckClockDbContext>
{
    private readonly CheckClockDbContext _context;

    public TestDbContextFactory(CheckClockDbContext context)
    {
        _context = context;
    }

    public CheckClockDbContext CreateDbContext()
    {
        return _context;
    }

    public async Task<CheckClockDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
    {
        return await Task.FromResult(_context);
    }
}

