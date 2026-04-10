namespace AutoSysAdmin.Application.Interfaces
{
    public interface ILogAnalyzerService
    {
        Task<IEnumerable<string>> AnalyzeAsync(string logContent, string pattern);
        Task<IDictionary<string, int>> GetMatchSummaryAsync(string logContent, string pattern);
    }
}