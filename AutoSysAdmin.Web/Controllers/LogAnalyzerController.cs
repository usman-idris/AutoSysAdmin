using AutoSysAdmin.Application.Interfaces;
using AutoSysAdmin.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace AutoSysAdmin.Web.Controllers
{
    public class LogAnalyzerController : Controller
    {
        private readonly ILogAnalyzerService _analyzerService;

        // Max upload size: 5 MB
        private const long MaxFileSize = 5 * 1024 * 1024;

        public LogAnalyzerController(ILogAnalyzerService analyzerService)
            => _analyzerService = analyzerService;

        // ── GET ───────────────────────────────────────────────────────

        public IActionResult Index()
            => View(new LogAnalyzerViewModel());

        // ── POST: Analyze pasted or uploaded log ──────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(10 * 1024 * 1024)] // 10 MB request limit
        public async Task<IActionResult> Analyze(
            LogAnalyzerViewModel model,
            IFormFile? logFile)
        {
            // ── Resolve log content ───────────────────────────────────
            string logContent;
            string logSource;

            if (logFile is { Length: > 0 })
            {
                if (logFile.Length > MaxFileSize)
                {
                    TempData["Error"] = "File too large. Maximum allowed size is 5 MB.";
                    return View("Index", model);
                }

                using var reader = new StreamReader(logFile.OpenReadStream(), Encoding.UTF8);
                logContent = await reader.ReadToEndAsync();
                logSource = logFile.FileName;
                model.UploadedFileName = logFile.FileName;
            }
            else if (!string.IsNullOrWhiteSpace(model.LogContent))
            {
                logContent = model.LogContent;
                logSource = "Pasted Text";
            }
            else
            {
                TempData["Error"] = "Please paste log content or upload a log file.";
                return View("Index", model);
            }

            // ── Validate pattern ──────────────────────────────────────
            if (string.IsNullOrWhiteSpace(model.Pattern))
            {
                TempData["Error"] = "Please enter a regex pattern or choose a preset.";
                model.LogContent = logContent;
                return View("Index", model);
            }

            // ── Run analysis ──────────────────────────────────────────
            try
            {
                var result = await _analyzerService.AnalyzeAsync(
                    logContent, model.Pattern, logSource);

                model.Result = result;
                model.LogContent = logContent;

                if (result.TotalMatches == 0)
                    TempData["Info"] = "Analysis complete — no matches found for that pattern.";

                return View("Index", model);
            }
            catch (ArgumentException ex)
            {
                TempData["Error"] = ex.Message;
                model.LogContent = logContent;
                return View("Index", model);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Analysis failed: {ex.Message}";
                return View("Index", model);
            }
        }

        // ── Export matched lines as .txt ──────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Export(string logContent, string pattern)
        {
            if (string.IsNullOrWhiteSpace(logContent) || string.IsNullOrWhiteSpace(pattern))
                return BadRequest("Missing content or pattern.");

            try
            {
                var matched = await _analyzerService.AnalyzeAsync(logContent, pattern);
                var output = string.Join(Environment.NewLine, matched);
                var bytes = Encoding.UTF8.GetBytes(output);
                var name = $"matches_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                return File(bytes, "text/plain", name);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Export failed: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}