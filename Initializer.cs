using System.Diagnostics;

namespace slnsync;

internal static class Initializer
{
    public static async Task InitializeAsync(Config config, CancellationToken cancellationToken)
    {
        foreach (var project in config.ProjectPaths)
        {
            if (string.IsNullOrWhiteSpace(project.Remote)) continue;
            await CloneAsync(project, cancellationToken);
        }
    }

    private static async Task CloneAsync(ProjectRef project, CancellationToken cancellationToken)
    {
        if (File.Exists(project.Path))
        {
            Console.WriteLine($"Skipping {project.Remote}: {project.Path} already exists.");
            return;
        }

        var destination = string.IsNullOrWhiteSpace(project.CloneFolder)
            ? Path.GetDirectoryName(project.Path)!
            : Path.GetFullPath(project.CloneFolder);
        if (Directory.Exists(destination) && Directory.EnumerateFileSystemEntries(destination).Any())
        {
            throw new InvalidOperationException(
                $"Cannot clone {project.Remote}: destination '{destination}' exists and is not empty.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);

        var branch = string.IsNullOrWhiteSpace(project.Branch) ? null : project.Branch;
#pragma warning disable S4036 // Resolve git through the user's PATH.
        var startInfo = new ProcessStartInfo("git")
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(destination)!
        };
#pragma warning restore S4036

        startInfo.ArgumentList.Add("clone");
        if (branch is not null)
        {
            startInfo.ArgumentList.Add("--branch");
            startInfo.ArgumentList.Add(branch);
        }

        startInfo.ArgumentList.Add(project.Remote!);
        startInfo.ArgumentList.Add(destination);

        Console.WriteLine($"Cloning {project.Remote} ({branch ?? "default branch"}) into {destination}...");

        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException("Could not start git.");
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"git clone failed for {project.Remote} (exit code {process.ExitCode}).");
        }
    }
}
