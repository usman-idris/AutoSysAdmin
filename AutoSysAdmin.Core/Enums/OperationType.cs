namespace AutoSysAdmin.Core.Enums
{
    public enum OperationType
    {
        FileUpload,
        FileDelete,
        FileCopy,
        FileMove,
        FileDownload,
        FolderCreate,
        FolderDelete,
        Encrypt,
        Decrypt,      // ← add
        Archive,
        Extract,      // ← add
        LogAnalysis,
        TaskCreated,
        TaskExecuted,
        TaskDeleted
    }
}