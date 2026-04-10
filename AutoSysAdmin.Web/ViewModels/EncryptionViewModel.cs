using AutoSysAdmin.Application.DTOs;
using AutoSysAdmin.Core.Entities;

namespace AutoSysAdmin.Web.ViewModels
{
    public class EncryptionViewModel
    {
        // File list for dropdowns
        public List<FileItemDto> AvailableFiles { get; set; } = new();
        public List<FileItemDto> AvailableFolders { get; set; } = new();
        public List<FileItemDto> AvailableZips { get; set; } = new();
        public List<FileItemDto> AvailableEncFiles { get; set; } = new();

        // Recent records from DB
        public List<EncryptionRecord> RecentRecords { get; set; } = new();

        // Result feedback
        public EncryptionResultDto? LastResult { get; set; }
    }
}