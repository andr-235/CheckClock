using CheckClock.Services;

namespace CheckClock.Tests.Services;

public class HolidayServiceTests
{
    [Fact]
    public void IsHoliday_ShouldReturnTrue_ForNewYear()
    {
        var service = new HolidayService();
        var newYear = new DateTime(2024, 1, 1);

        Assert.True(service.IsHoliday(newYear));
    }

    [Fact]
    public void IsHoliday_ShouldReturnTrue_ForVictoryDay()
    {
        var service = new HolidayService();
        var victoryDay = new DateTime(2024, 5, 9);

        Assert.True(service.IsHoliday(victoryDay));
    }

    [Fact]
    public void IsHoliday_ShouldReturnFalse_ForRegularDay()
    {
        var service = new HolidayService();
        var regularDay = new DateTime(2024, 3, 15);

        Assert.False(service.IsHoliday(regularDay));
    }

    [Fact]
    public void IsWeekend_ShouldReturnTrue_ForSaturday()
    {
        var service = new HolidayService();
        var saturday = new DateTime(2024, 3, 9);

        Assert.True(service.IsWeekend(saturday));
    }

    [Fact]
    public void IsWeekend_ShouldReturnTrue_ForSunday()
    {
        var service = new HolidayService();
        var sunday = new DateTime(2024, 3, 10);

        Assert.True(service.IsWeekend(sunday));
    }

    [Fact]
    public void IsWeekend_ShouldReturnFalse_ForWeekday()
    {
        var service = new HolidayService();
        var monday = new DateTime(2024, 3, 11);

        Assert.False(service.IsWeekend(monday));
    }
}

