using System;
using System.Collections.Generic;

namespace CheckClock.Services
{
    public class HolidayConfiguration
    {
        public string Region { get; set; } = "RU";
        public List<HolidayDate> Holidays { get; set; } = new();
    }

    public class HolidayDate
    {
        public int Month { get; set; }
        public int Day { get; set; }
        public string? Name { get; set; }
    }
}

