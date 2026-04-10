using AutoSysAdmin.Application.DTOs;
using AutoSysAdmin.Application.Interfaces;
using AutoSysAdmin.Core.Enums;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace AutoSysAdmin.Application.Services
{
    public class LogAnalyzerService : ILogAnalyzerService
    {
        private readonly IOperationLogService _logService;

        // Hard limit — prevents locking the server on huge pastes
        private const int MaxLines = 10_000;

        public LogAnalyzerService(IOperationLogService logService)
            => _logService = logService;

        // ── Main Analysis ─────────────────────────────────────────────

        public async Task<LogAnalysisResultDto> AnalyzeAsync(
            string logContent, string pattern, string logSource = "Pasted Text")
        {
            var sw = Stopwatch.StartNew();

            var result = new LogAnalysisResultDto
            {
                Pattern = pattern,
                LogSource = logSource
            };

            if (string.IsNullOrWhiteSpace(logContent))
            {
                await _logService.LogAsync(OperationType.LogAnalysis,
                    "Log analysis skipped — no content provided.",
                    isSuccess: false,
                    errorMessage: "Empty log content.");
                return result;
            }

            // Validate regex before processing
            Regex regex;
            try
            {
                regex = new Regex(pattern,
                    RegexOptions.Compiled | RegexOptions.IgnoreCase,
                    TimeSpan.FromSeconds(5));
            }
            catch (ArgumentException ex)
            {
                await _logService.LogAsync(OperationType.LogAnalysis,
                    $"Log analysis failed — invalid regex: {pattern}",
                    isSuccess: false,
                    errorMessage: ex.Message);

                throw new ArgumentException($"Invalid regular expression: {ex.Message}", ex);
            }

            var allLines = logContent
                .Split('\n', StringSplitOptions.None)
                .Take(MaxLines)
                .ToList();

            result.TotalLines = allLines.Count;

            var summaryDict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var (raw, index) in allLines.Select((l, i) => (l, i)))
            {
                var line = raw.TrimEnd('\r');

                MatchCollection matches;
                try
                {
                    matches = regex.Matches(line);
                }
                catch (RegexMatchTimeoutException)
                {
                    // Skip pathological lines rather than crashing
                    result.Lines.Add(new LogLineDto
                    {
                        LineNumber = index + 1,
                        RawText = line,
                        HasMatch = false,
                        Segments = new List<MatchSegmentDto>
                            { new() { Text = line, IsMatch = false } }
                    });
                    continue;
                }

                var lineDto = new LogLineDto
                {
                    LineNumber = index + 1,
                    RawText = line,
                    HasMatch = matches.Count > 0,
                    Segments = BuildSegments(line, matches)
                };

                if (matches.Count > 0)
                {
                    result.MatchedLines++;
                    result.TotalMatches += matches.Count;

                    // Build frequency summary keyed on matched value
                    foreach (Match m in matches)
                    {
                        var key = m.Value;
                        summaryDict[key] = summaryDict.TryGetValue(key, out var count)
                            ? count + 1
                            : 1;
                    }
                }

                result.Lines.Add(lineDto);
            }

            result.MatchSummary = summaryDict
                .OrderByDescending(kv => kv.Value)
                .ToDictionary(kv => kv.Key, kv => kv.Value);

            sw.Stop();
            result.AnalysisDuration = sw.Elapsed;

            await _logService.LogAsync(
                OperationType.LogAnalysis,
                $"Analyzed {result.TotalLines} lines with pattern \"{pattern}\" " +
                $"— {result.TotalMatches} match(es) in {result.MatchedLines} line(s).",
                logSource);

            return result;
        }

        // ── Interface Members (simple wrappers) ───────────────────────

        async Task<IEnumerable<string>> ILogAnalyzerService.AnalyzeAsync(
            string logContent, string pattern)
        {
            var result = await AnalyzeAsync(logContent, pattern);
            return result.Lines
                .Where(l => l.HasMatch)
                .Select(l => l.RawText);
        }

        async Task<IDictionary<string, int>> ILogAnalyzerService.GetMatchSummaryAsync(
            string logContent, string pattern)
        {
            var result = await AnalyzeAsync(logContent, pattern);
            return result.MatchSummary;
        }

        // ── Segment Builder ───────────────────────────────────────────
        // Splits a line into alternating non-match / match segments
        // so the view can highlight only the matched portions.

        private static List<MatchSegmentDto> BuildSegments(string line, MatchCollection matches)
        {
            var segments = new List<MatchSegmentDto>();

            if (matches.Count == 0)
            {
                segments.Add(new MatchSegmentDto { Text = line, IsMatch = false });
                return segments;
            }

            int cursor = 0;
            foreach (Match m in matches)
            {
                if (m.Index > cursor)
                    segments.Add(new MatchSegmentDto
                    { Text = line[cursor..m.Index], IsMatch = false });

                segments.Add(new MatchSegmentDto
                { Text = m.Value, IsMatch = true });

                cursor = m.Index + m.Length;
            }

            if (cursor < line.Length)
                segments.Add(new MatchSegmentDto
                { Text = line[cursor..], IsMatch = false });

            return segments;
        }
    }
}