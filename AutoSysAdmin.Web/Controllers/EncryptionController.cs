using AutoSysAdmin.Application.DTOs;
using AutoSysAdmin.Application.Interfaces;
using AutoSysAdmin.Infrastructure.UnitOfWork;
using AutoSysAdmin.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AutoSysAdmin.Web.Controllers
{
    public class EncryptionController : Controller
    {
        private readonly IEncryptionService _encService;
        private readonly IFileManagerService _fileService;
        private readonly IUnitOfWork _uow;

        public EncryptionController(
            IEncryptionService encService,
            IFileManagerService fileService,
            IUnitOfWork uow)
        {
            _encService = encService;
            _fileService = fileService;
            _uow = uow;
        }

        // ── Index ─────────────────────────────────────────────────────

        public async Task<IActionResult> Index()
            => View(await BuildViewModelAsync());

        // ── Encrypt ───────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Encrypt(string filePath, string password)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                TempData["Error"] = "Please select a file to encrypt.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                TempData["Error"] = "Password must be at least 6 characters.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var outputRel = await _encService.EncryptFileAsync(filePath, password);
                TempData["Success"] =
                    $"File encrypted successfully. Output: {System.IO.Path.GetFileName(outputRel)}";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Encryption failed: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // ── Decrypt ───────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decrypt(string filePath, string password, bool legacyFormat = false)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                TempData["Error"] = "Please select an encrypted file (.enc).";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Password is required.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var outputRel = await _encService.DecryptFileAsync(filePath, password, legacyFormat);
                TempData["Success"] =
                    $"File decrypted successfully. Output: {System.IO.Path.GetFileName(outputRel)}";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Decryption failed: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // ── Archive ───────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Archive(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
            {
                TempData["Error"] = "Please select a folder to archive.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var outputRel = await _encService.ArchiveDirectoryAsync(folderPath);
                TempData["Success"] =
                    $"Folder archived successfully. Output: {System.IO.Path.GetFileName(outputRel)}";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Archive failed: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // ── Extract ───────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Extract(string archivePath, string destinationPath)
        {
            if (string.IsNullOrWhiteSpace(archivePath))
            {
                TempData["Error"] = "Please select a .zip archive to extract.";
                return RedirectToAction(nameof(Index));
            }

            var dest = string.IsNullOrWhiteSpace(destinationPath)
                ? System.IO.Path.GetFileNameWithoutExtension(archivePath) + "_extracted"
                : destinationPath;

            try
            {
                await _encService.ExtractArchiveAsync(archivePath, dest);
                TempData["Success"] = $"Archive extracted successfully to: {dest}";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Extraction failed: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // ── Download Result ───────────────────────────────────────────

        public async Task<IActionResult> Download(string filePath)
        {
            try
            {
                var bytes = await _fileService.GetFileForDownloadAsync(filePath);
                var fileName = _fileService.GetFileName(filePath);
                return File(bytes, "application/octet-stream", fileName);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Download failed: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // ── Helpers ───────────────────────────────────────────────────

        private async Task<EncryptionViewModel> BuildViewModelAsync()
        {
            var allItems = (await _fileService.GetContentsAsync(null)).ToList();
            var records = (await _uow.EncryptionRecords.GetAllAsync())
                           .OrderByDescending(r => r.CreatedAt)
                           .Take(20)
                           .ToList();

            return new EncryptionViewModel
            {
                AvailableFiles = allItems.Where(f => !f.IsDirectory).ToList(),
                AvailableFolders = allItems.Where(f => f.IsDirectory).ToList(),
                AvailableZips = allItems.Where(f => !f.IsDirectory
                                        && f.Extension.Equals("zip",
                                            StringComparison.OrdinalIgnoreCase)).ToList(),
                AvailableEncFiles = allItems.Where(f => !f.IsDirectory
                                        && f.Extension.Equals("enc",
                                            StringComparison.OrdinalIgnoreCase)).ToList(),
                RecentRecords = records
            };
        }
    }
}