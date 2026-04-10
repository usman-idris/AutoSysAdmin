using AutoSysAdmin.Application.DTOs;

namespace AutoSysAdmin.Application.Interfaces
{
    public interface ILogAnalyzerService
    {
        Task<IEnumerable<string>> AnalyzeAsync(string logContent, string pattern);
        Task<IDictionary<string, int>> GetMatchSummaryAsync(string logContent, string pattern);

        // Rich overload used directly by the controller
        Task<LogAnalysisResultDto> AnalyzeAsync(
            string logContent, string pattern, string logSource = "Pasted Text");
    }
}