using System;

namespace CheckClock.Models
{
    public class MonthlyStatistic
    {
        public DateTime Month { get; set; }
        
        public TimeSpan TotalHours { get; set; }
        
        public int EntryCount { get; set; }
        
        public int DaysWithEntries { get; set; }
        
        public double MaxHours { get; set; }
        
        public double HoursPercentage => MaxHours > 0 ? (TotalHours.TotalHours / MaxHours) * 100 : 0;
        
        public string MonthLabel => Month.ToString("MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
    }
}

