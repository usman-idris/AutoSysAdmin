using AutoSysAdmin.Application.DTOs;

namespace AutoSysAdmin.Web.ViewModels
{
    public class LogAnalyzerViewModel
    {
        // ── Form inputs (persisted across POST/GET) ───────────────────
        public string LogContent { get; set; } = string.Empty;
        public string Pattern { get; set; } = string.Empty;
        public string? UploadedFileName { get; set; }
        public bool ShowMatchesOnly { get; set; } = false;

        // ── Analysis output ───────────────────────────────────────────
        public LogAnalysisResultDto? Result { get; set; }

        // ── Preset patterns for quick-select ──────────────────────────
        public static List<PatternPresetDto> Presets => new()
        {
            new("IP Address",        @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b"),
            new("Email Address",     @"[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}"),
            new("HTTP Status Code",  @"\b[1-5]\d{2}\b"),
            new("Date (YYYY-MM-DD)", @"\d{4}-\d{2}-\d{2}"),
            new("Time (HH:MM:SS)",   @"\b\d{2}:\d{2}:\d{2}\b"),
            new("ERROR / WARN",      @"\b(ERROR|WARN|WARNING|CRITICAL|FATAL)\b"),
            new("URL / URI",         @"https?://[^\s]+"),
            new("Windows File Path", @"[A-Za-z]:\\[^\s]+"),
            new("Linux File Path",   @"\/(?:[a-zA-Z0-9_\-\.]+\/?)+"),
            new("MAC Address",       @"([0-9A-Fa-f]{2}[:\-]){5}[0-9A-Fa-f]{2}"),
        };
    }

    public record PatternPresetDto(string Label, string Pattern);
}