using System;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public interface IWorkNormService
    {
        Task<WorkNormResult> CheckDailyNormAsync(DateTime date, CancellationToken cancellationToken = default);
        
        Task<WorkNormResult> CheckWeeklyNormAsync(DateTime weekStart, CancellationToken cancellationToken = default);
        
        Task<TimeSpan> GetOvertimeAsync(DateTime date, CancellationToken cancellationToken = default);
        
        Task<TimeSpan> GetWeeklyOvertimeAsync(DateTime weekStart, CancellationToken cancellationToken = default);
    }

    public class WorkNormResult
    {
        public bool IsNormMet { get; set; }
        
        public TimeSpan ActualHours { get; set; }
        
        public TimeSpan? NormHours { get; set; }
        
        public TimeSpan Overtime { get; set; }
        
        public double OvertimePercentage { get; set; }
        
        public bool ExceedsThreshold { get; set; }
    }
}

