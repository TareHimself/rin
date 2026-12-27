namespace Rin.Checks.Tests;

/// <summary>
///     A throwaway project inside the checkout, so Rin's own build settings apply to it.
/// </summary>
internal sealed class ProbeProject
{
    private readonly string _folder =
        Path.Combine(AppContext.BaseDirectory, "Probes", TestContext.CurrentContext.Test.Name);

    public ProbeProject(string items = "")
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "Probe.csproj"),
            $"<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup>{items}</ItemGroup></Project>");
    }

    public string Write(string file, string code)
    {
        var path = Path.Combine(_folder, file);
        File.WriteAllText(path, code);
        return path;
    }

    /// <summary>
    ///     Builds the probe alone. The projects it references are already built, and other tests may be loading them.
    /// </summary>
    public CommandResult Build() =>
        Command.Dotnet("build", _folder, "--nologo", "-v", "q", "-p:BuildProjectReferences=false",
            "-p:RinShadeSkipCompile=true");
}
