using System;

namespace CheckClock.Services
{
    public interface IHolidayService
    {
        bool IsHoliday(DateTime date);
        bool IsWeekend(DateTime date);
    }
}

