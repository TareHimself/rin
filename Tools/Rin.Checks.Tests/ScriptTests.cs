using Rin.TestSupport;

namespace Rin.Checks.Tests;

[Parallelizable(ParallelScope.Children)]
public class ScriptTests
{
    [Test]
    public void ACopyOfExistingCodeFailsTheCopyCheck()
    {
        if (!Directory.Exists(Path.Combine(RepoFiles.Root, "node_modules")))
            Assert.Ignore("The copy check is not installed. Run pnpm install to test it.");

        var folder = Directory.CreateTempSubdirectory("rin-copy");
        try
        {
            File.Copy(Path.Combine(RepoFiles.Root, "Engine", "Rin.Core", "Views", "View.cs"),
                Path.Combine(folder.FullName, "Copied.cs"));

            var clean = Command.Script("scripts/check_copies.sh", []);
            var copied = Command.Script("scripts/check_copies.sh", [folder.FullName]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(clean.ExitCode, Is.Zero, clean.Output);
                Assert.That(copied.ExitCode, Is.Not.Zero);
                Assert.That(copied.Output, Does.Contain("Copied.cs"));
            }
        }
        finally
        {
            folder.Delete(true);
        }
    }

    [Test]
    public void OneCommandPublishesTheFakesAndRunsEveryTestProject()
    {
        var tools = Path.Combine(AppContext.BaseDirectory, "RecordingTools");
        Directory.CreateDirectory(tools);
        foreach (var tool in new[] { "dotnet", "uv" })
            File.WriteAllText(Path.Combine(tools, tool), $"#!/bin/sh\necho \"RAN {tool} $*\"\necho ' RID: probe-rid'\n");
        if (!OperatingSystem.IsWindows())
            foreach (var tool in Directory.GetFiles(tools))
                File.SetUnixFileMode(tool, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        var output = Command.Script("scripts/run_all_tests.sh", [], tools).Output;

        var publish = output.IndexOf("RAN uv run python scripts/publish_native_fakes.py probe-rid",
            StringComparison.Ordinal);
        var test = output.IndexOf("RAN dotnet test rin.sln", StringComparison.Ordinal);
        var solution = File.ReadAllText(Path.Combine(RepoFiles.Root, "rin.sln"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(publish, Is.Not.Negative, output);
            Assert.That(test, Is.GreaterThan(publish), output);
            foreach (var project in TestProjects()) Assert.That(solution, Does.Contain($"\\{project}\""));
        }
    }

    [Test]
    public void ATestNameThatDoesNotExistFailsTheSingleTestRun()
    {
        var probe = new ProbeProject(
            """
            <PackageReference Include="Microsoft.NET.Test.Sdk"/>
            <PackageReference Include="NUnit"/>
            <PackageReference Include="NUnit3TestAdapter"/>
            """);
        const string sample =
            "namespace Probe; public class {0} {{ [NUnit.Framework.Test] public void {1}() => NUnit.Framework.Assert.Pass(); }}";
        probe.Write("OtherSampleTests.cs", string.Format(sample, "OtherSampleTests", "Elsewhere"));
        var file = probe.Write("SampleTests.cs", string.Format(sample, "SampleTests", "Exists")).Replace('\\', '/');

        var existing = Command.Script("scripts/run_one_test.sh", [file, "Exists"]);
        var partOfAName = Command.Script("scripts/run_one_test.sh", [file, "Exist"]);
        var inAnotherClass = Command.Script("scripts/run_one_test.sh", [file, "Elsewhere"]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(existing.ExitCode, Is.Zero, existing.Output);
            Assert.That(partOfAName.ExitCode, Is.Not.Zero, partOfAName.Output);
            Assert.That(inAnotherClass.ExitCode, Is.Not.Zero, inAnotherClass.Output);
        }
    }

    private static IEnumerable<string> TestProjects() =>
        new[] { "Engine", "Shade", "Slang", "Examples", "Tools" }
            .SelectMany(folder => Directory.EnumerateDirectories(Path.Combine(RepoFiles.Root, folder), "*Tests"))
            .Select(folder => $"{Path.GetFileName(folder)}.csproj");
}
