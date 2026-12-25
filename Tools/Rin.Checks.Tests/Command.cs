using System.Diagnostics;
using Rin.TestSupport;

namespace Rin.Checks.Tests;

/// <summary>
///     What a finished command left behind.
/// </summary>
internal sealed record CommandResult(int ExitCode, string Output);

/// <summary>
///     Runs the commands a contributor runs, from the root of the checkout.
/// </summary>
internal static class Command
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

    public static CommandResult Dotnet(params string[] arguments) => Run("dotnet", arguments, []);

    /// <summary>
    ///     Runs a script with <c>bash</c>, looking for programs in <paramref name="pathFirst" /> before anywhere else.
    /// </summary>
    public static CommandResult Script(string script, string[] arguments, params string[] pathFirst) =>
        Run(OperatingSystem.IsWindows() ? GitBash() : "bash", [script, .. arguments], pathFirst);

    private static CommandResult Run(string program, string[] arguments, string[] pathFirst)
    {
        var start = new ProcessStartInfo(program, arguments)
        {
            WorkingDirectory = RepoFiles.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        // A build node that stays alive would keep the output pipe open, and the read below would never end.
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["UseSharedCompilation"] = "false";
        start.Environment["PATH"] = string.Join(Path.PathSeparator, [.. pathFirst, start.Environment["PATH"]]);

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"{program} did not start");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(Timeout))
        {
            process.Kill(true);
            throw new TimeoutException($"{program} {string.Join(' ', arguments)} ran longer than {Timeout}");
        }

        return new CommandResult(process.ExitCode, output.Result + errors.Result);
    }

    // On Windows, plain "bash" can be the one of the Linux subsystem.
    private static string GitBash()
    {
        var gitCore = Run("git", ["--exec-path"], []).Output.Trim();
        return Path.GetFullPath(Path.Combine(gitCore, "..", "..", "..", "bin", "bash.exe"));
    }
}
