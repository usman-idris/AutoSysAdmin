using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace AutoSysAdmin.Application.Services;

internal sealed class ManagedFileStorage
{
    private readonly string _root;

    public ManagedFileStorage(IWebHostEnvironment environment, IConfiguration configuration)
    {
        var configuredRoot = configuration["FileStorage:RootPath"] ?? "App_Data/managed-files";
        _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(configuredRoot, environment.ContentRootPath));
        var webRoot = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"));

        if (Contains(webRoot, _root) || Contains(_root, webRoot) || Contains(_root, environment.ContentRootPath))
            throw new InvalidOperationException("Choose a dedicated managed directory outside the web root.");

        CheckPath(_root);
        Directory.CreateDirectory(_root);
    }

    public string Resolve(string? relativePath, bool allowRoot = false)
    {
        relativePath = string.IsNullOrWhiteSpace(relativePath) ? "." : relativePath;
        if (Path.IsPathRooted(relativePath) || relativePath.Contains(':'))
            throw new UnauthorizedAccessException("Managed paths must be relative to the storage directory.");

        if (OperatingSystem.IsWindows() &&
            relativePath.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries).Any(segment =>
                segment is not "." and not ".." &&
                (segment.EndsWith('.') || segment.EndsWith(' ') ||
                    segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)))
            throw new UnauthorizedAccessException("Managed paths must use valid file and folder names.");

        var fullPath = Path.GetFullPath(relativePath, _root);
        var relative = Relative(fullPath);
        if (!Contains(_root, fullPath) || (!allowRoot && relative == "."))
            throw new UnauthorizedAccessException("This operation must stay within the managed directory.");

        CheckPath(fullPath);
        return fullPath;
    }

    public string Child(string parentPath, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." ||
            name.IndexOfAny(['/', '\\', ':']) >= 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            (OperatingSystem.IsWindows() && (name.EndsWith('.') || name.EndsWith(' '))))
            throw new ArgumentException("Enter a single valid file or folder name.", nameof(name));

        return Resolve(Path.Combine(Relative(parentPath), name));
    }

    public string Relative(string path) => Path.GetRelativePath(_root, path);

    public static bool Contains(string directory, string path)
    {
        directory = Path.TrimEndingDirectorySeparator(directory);
        path = Path.TrimEndingDirectorySeparator(path);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var prefix = Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar;
        return path.Equals(directory, comparison) || path.StartsWith(prefix, comparison);
    }

    public static void CheckTree(string directory)
    {
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
        {
            var attributes = File.GetAttributes(entry);
            RejectLink(attributes);
            if ((attributes & FileAttributes.Directory) != 0)
                CheckTree(entry);
        }
    }

    private static void CheckPath(string path)
    {
        var parents = new Stack<string>();
        for (string? current = path; current != null; current = Path.GetDirectoryName(current))
            parents.Push(current);

        while (parents.TryPop(out var current))
        {
            try
            {
                RejectLink(File.GetAttributes(current));
            }
            catch (FileNotFoundException)
            {
                return;
            }
            catch (DirectoryNotFoundException)
            {
                return;
            }
        }
    }

    private static void RejectLink(FileAttributes attributes)
    {
        if ((attributes & FileAttributes.ReparsePoint) != 0)
            throw new UnauthorizedAccessException("Symbolic links and reparse points are outside the supported storage model.");
    }
}
