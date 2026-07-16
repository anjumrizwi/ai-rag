namespace RagPipeline.Core;

/// <summary>Locates the repo root by walking up from a starting directory looking for a marker file.</summary>
public static class RepoLocator
{
    public static string FindRepoRoot(string startDirectory, string markerFileName = "requirements.txt")
    {
        var dir = new DirectoryInfo(startDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, markerFileName)))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(
            $"Could not locate repo root (looked for marker file '{markerFileName}') starting from '{startDirectory}'.");
    }
}
