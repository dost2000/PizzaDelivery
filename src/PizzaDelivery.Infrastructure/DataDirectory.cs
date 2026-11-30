namespace PizzaDelivery.Infrastructure;

/// <summary>
/// Finds the shared data/ folder so the console and web apps use the same files
/// no matter which folder they are started from.
/// </summary>
public static class DataDirectory
{
    public const string SolutionFileName = "PizzaDelivery.sln";
    public const string DefaultFolderName = "data";

    /// <summary>Environment variable that overrides the path (same key as appsettings "PizzaDelivery:DataPath").</summary>
    public const string EnvironmentVariable = "PizzaDelivery__DataPath";

    /// <summary>
    /// Absolute path → used as is. Relative path (default "data") → relative to the solution root,
    /// which is searched upwards from the current directory and then from the app's bin folder.
    /// Without a solution file (e.g. a published app) the current directory is used.
    /// </summary>
    public static string Resolve(string? configuredPath = null) =>
        Resolve(configuredPath, [Environment.CurrentDirectory, AppContext.BaseDirectory]);

    /// <summary>Same as <see cref="Resolve(string?)"/>, searching for the solution from the given folders in order.</summary>
    public static string Resolve(string? configuredPath, IEnumerable<string> searchFrom)
    {
        ArgumentNullException.ThrowIfNull(searchFrom);
        var path = string.IsNullOrWhiteSpace(configuredPath) ? DefaultFolderName : configuredPath.Trim();
        if (Path.IsPathRooted(path))
        {
            return Path.GetFullPath(path);
        }

        var root = searchFrom.Select(FindSolutionRoot).FirstOrDefault(r => r is not null)
                   ?? Environment.CurrentDirectory;
        return Path.GetFullPath(Path.Combine(root, path));
    }

    public static string? FindSolutionRoot(string startDirectory)
    {
        for (var dir = new DirectoryInfo(startDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, SolutionFileName)))
            {
                return dir.FullName;
            }
        }

        return null;
    }
}
