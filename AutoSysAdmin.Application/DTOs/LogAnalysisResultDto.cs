namespace AutoSysAdmin.Application.DTOs
{
    public class LogAnalysisResultDto
    {
        public string Pattern { get; set; } = string.Empty;
        public string LogSource { get; set; } = string.Empty;
        public int TotalLines { get; set; }
        public int MatchedLines { get; set; }
        public int TotalMatches { get; set; }
        public List<LogLineDto> Lines { get; set; } = new();
        public Dictionary<string, int> MatchSummary { get; set; } = new();
        public double MatchPercentage =>
            TotalLines == 0 ? 0 : Math.Round(MatchedLines * 100.0 / TotalLines, 1);
        public TimeSpan AnalysisDuration { get; set; }
    }

    public class LogLineDto
    {
        public int LineNumber { get; set; }
        public string RawText { get; set; } = string.Empty;
        public bool HasMatch { get; set; }
        public List<MatchSegmentDto> Segments { get; set; } = new();
    }

    public class MatchSegmentDto
    {
        public string Text { get; set; } = string.Empty;
        public bool IsMatch { get; set; }
    }
}