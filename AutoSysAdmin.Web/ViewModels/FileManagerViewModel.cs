using AutoSysAdmin.Application.DTOs;

namespace AutoSysAdmin.Web.ViewModels
{
    public class FileManagerViewModel
    {
        public string CurrentPath { get; set; } = string.Empty;
        public string? ParentPath { get; set; }
        public List<FileItemDto> Items { get; set; } = new();
        public List<string> BreadcrumbParts { get; set; } = new();
        public string? StatusMessage { get; set; }
        public bool IsError { get; set; }
    }
}