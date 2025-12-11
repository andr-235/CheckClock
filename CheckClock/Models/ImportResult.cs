using System.Collections.Generic;

namespace CheckClock.Models
{
    public class ImportResult
    {
        public int TotalRecords { get; set; }
        
        public int SuccessfulRecords { get; set; }
        
        public int SkippedRecords { get; set; }
        
        public int ErrorRecords { get; set; }
        
        public List<string> Errors { get; set; } = new();
        
        public List<WorkEntry> ImportedEntries { get; set; } = new();
        
        public List<WorkEntry> SkippedEntries { get; set; } = new();
    }
}

