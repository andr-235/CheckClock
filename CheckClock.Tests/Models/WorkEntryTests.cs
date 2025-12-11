using CheckClock.Models;
using System.ComponentModel.DataAnnotations;

namespace CheckClock.Tests.Models;

public class WorkEntryTests
{
    [Fact]
    public void Duration_ShouldCalculateCorrectly()
    {
        var entry = new WorkEntry
        {
            Start = TimeSpan.FromHours(9),
            End = TimeSpan.FromHours(17)
        };

        Assert.Equal(TimeSpan.FromHours(8), entry.Duration);
    }

    [Fact]
    public void Validate_ShouldFail_WhenEndIsBeforeStart()
    {
        var entry = new WorkEntry
        {
            Date = DateTime.Today,
            Start = TimeSpan.FromHours(17),
            End = TimeSpan.FromHours(9)
        };

        var results = new List<ValidationResult>();
        var context = new ValidationContext(entry);
        var isValid = Validator.TryValidateObject(entry, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.ErrorMessage?.Contains("окончания") == true);
    }

    [Fact]
    public void Validate_ShouldFail_WhenDurationExceeds24Hours()
    {
        var entry = new WorkEntry
        {
            Date = DateTime.Today,
            Start = TimeSpan.Zero,
            End = TimeSpan.FromHours(25)
        };

        var results = new List<ValidationResult>();
        var context = new ValidationContext(entry);
        var isValid = Validator.TryValidateObject(entry, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.ErrorMessage?.Contains("24 часа") == true);
    }

    [Fact]
    public void Validate_ShouldFail_WhenDateIsInFuture()
    {
        var entry = new WorkEntry
        {
            Date = DateTime.Today.AddDays(1),
            Start = TimeSpan.FromHours(9),
            End = TimeSpan.FromHours(17)
        };

        var results = new List<ValidationResult>();
        var context = new ValidationContext(entry);
        var isValid = Validator.TryValidateObject(entry, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.ErrorMessage?.Contains("будущие") == true);
    }

    [Fact]
    public void Validate_ShouldPass_WhenEntryIsValid()
    {
        var entry = new WorkEntry
        {
            Date = DateTime.Today,
            Start = TimeSpan.FromHours(9),
            End = TimeSpan.FromHours(17),
            Note = "Test note"
        };

        var results = new List<ValidationResult>();
        var context = new ValidationContext(entry);
        var isValid = Validator.TryValidateObject(entry, context, results, true);

        Assert.True(isValid);
    }

    [Fact]
    public void Id_ShouldBeGenerated_WhenCreated()
    {
        var entry = new WorkEntry();
        Assert.NotEqual(Guid.Empty, entry.Id);
    }
}

