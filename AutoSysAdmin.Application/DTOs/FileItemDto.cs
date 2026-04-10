using System;
using System.Collections.Generic;
using System.Text;

namespace AutoSysAdmin.Application.DTOs
{
    public class FileItemDto
    {
        public string Name { get; set; } = string.Empty;
        public string RelativePath { get; set; } = string.Empty;
        public bool IsDirectory { get; set; }
        public long SizeBytes { get; set; }
        public DateTime LastModified { get; set; }
        public string Extension { get; set; } = string.Empty;

        public string FormattedSize => IsDirectory
            ? "—"
            : SizeBytes switch
            {
                < 1024 => $"{SizeBytes} B",
                < 1_048_576 => $"{SizeBytes / 1024.0:F1} KB",
                < 1_073_741_824 => $"{SizeBytes / 1_048_576.0:F1} MB",
                _ => $"{SizeBytes / 1_073_741_824.0:F1} GB"
            };

        public string IconClass => IsDirectory
            ? "fa-folder text-warning"
            : Extension.ToLower() switch
            {
                "pdf" => "fa-file-pdf text-danger",
                "doc" or "docx" => "fa-file-word text-primary",
                "xls" or "xlsx" => "fa-file-excel text-success",
                "zip" or "rar" or "7z" => "fa-file-archive text-secondary",
                "jpg" or "jpeg" or "png" or "gif" or "webp" => "fa-file-image text-info",
                "txt" or "log" or "csv" => "fa-file-alt text-muted",
                "cs" or "py" or "js" or "html" or "css" => "fa-file-code text-warning",
                _ => "fa-file text-muted"
            };
    }
}
