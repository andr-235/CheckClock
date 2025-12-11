using System;

namespace CheckClock.Models
{
    public class WeeklyStatistic
    {
        public DateTime WeekStart { get; set; }
        
        public DateTime WeekEnd { get; set; }
        
        public TimeSpan TotalHours { get; set; }
        
        public int EntryCount { get; set; }
        
        public int DaysWithEntries { get; set; }
        
        public double MaxHours { get; set; }
        
        public double HoursPercentage => MaxHours > 0 ? (TotalHours.TotalHours / MaxHours) * 100 : 0;
        
        public string WeekLabel => $"{WeekStart:dd.MM} - {WeekEnd:dd.MM}";
    }
}

