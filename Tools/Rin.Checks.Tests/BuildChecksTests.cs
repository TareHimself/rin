using System.Xml.Linq;
using Rin.TestSupport;

namespace Rin.Checks.Tests;

[Parallelizable(ParallelScope.Children)]
public class BuildChecksTests
{
    [Test]
    public void CleanCodeBuilds()
    {
        var probe = new ProbeProject();
        probe.Write("Clean.cs", "internal static class Clean { public static int Twice(int value) => value * 2; }");

        var result = probe.Build();

        Assert.That(result.ExitCode, Is.Zero, result.Output);
    }

    [Test]
    public void AWarningFailsTheBuildAndNamesTheFileAndLine()
    {
        var probe = new ProbeProject();
        probe.Write("Warns.cs",
            """
            internal static class Warns
            {
                public static int LengthOf(string? text) => text.Length;
            }
            """);

        AssertFails(probe, "Warns.cs(3,", "error CS8602");
    }

    [Test]
    public void CodeOverASizeLimitFailsTheBuild()
    {
        var probe = new ProbeProject();
        var branches = string.Join('\n', Enumerable.Range(0, 90).Select(i => $"if (a == {i}) sum += {i};"));
        var padding = string.Join('\n', Enumerable.Range(0, 1000).Select(i => $"public const int Value{i} = {i};"));
        probe.Write("TooBig.cs",
            $$"""
              internal static class TooBig
              {
                  public static int Sum(int a, int b, int c, int d, int e, int f, int g, int h)
                  {
                      var sum = b + c + d + e + f + g + h;
                      if (a > 0) { if (b > 0) { if (c > 0) { if (d > 0) { sum++; } } } }
                      {{branches}}
                      return sum;
                  }
                  {{padding}}
              }
              """);

        AssertFails(probe, "error S3776", "error S134", "error S138", "error S107", "error S104");
    }

    [Test]
    public void AnUnusedMemberAndAnUnusedProjectReferenceFailTheBuild()
    {
        var probe = new ProbeProject("<ProjectReference Include=\"$(ShadeDir)Rin.Shade\\Rin.Shade.csproj\" />");
        probe.Write("Unused.cs", "internal static class Unused { private static int Never() => 1; }");

        AssertFails(probe, "error S1144", "error IDE0051", "error RT0002");
    }

    [Test]
    public void CodeWithTheReferencesOfCoreCannotUseTheWorld()
    {
        var core = XDocument.Load(Path.Combine(RepoFiles.Root, "Engine", "Rin.Core", "Rin.Core.csproj"));
        var probe = new ProbeProject(string.Concat(core.Descendants("ProjectReference")));
        probe.Write("UsesWorld.cs", "using Rin.World; internal static class UsesWorld;");

        AssertFails(probe, "UsesWorld.cs(1,", "error CS0234");
    }

    private static void AssertFails(ProbeProject probe, params string[] expected)
    {
        var result = probe.Build();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ExitCode, Is.Not.Zero);
            foreach (var text in expected) Assert.That(result.Output, Does.Contain(text));
        }
    }
}
