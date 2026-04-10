using AutoSysAdmin.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutoSysAdmin.Application.Services
{
    public class LogAnalyzerService : ILogAnalyzerService
    {
        public Task<IEnumerable<string>> AnalyzeAsync(string logContent, string pattern)
        {
            throw new NotImplementedException();
        }

        public Task<IDictionary<string, int>> GetMatchSummaryAsync(string logContent, string pattern)
        {
            throw new NotImplementedException();
        }
    }
}
