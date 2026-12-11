using System.Numerics;
using Rin.Core.Graphics;
using Rin.Core.Shared.Pooling;
using Rin.Core.Views.Graphics;
using Rin.Core.Views.Graphics.Quads;

namespace Rin.Core.Tests.Views.Graphics;

public class DefaultCollectedSurfaceDataTests
{
    [Test]
    public void DisposingDataThatWasNeverWrittenReleasesItsCommands()
    {
        var commands = new CommandList { SurfaceSize = new Vector2(800f, 600f) };
        var command = new QuadDrawCommand([Quad.Rect(Matrix4x4.Identity, new Vector2(10f))]);
        commands.Add(command);
        var data = new DefaultCollectedSurfaceData(commands);

        data.Dispose();

        Assert.That(command.Quads.IsEmpty);
        Assert.DoesNotThrow(data.Dispose);
    }

    [Test]
    public void DisposingHandsTheCommandListBackEmptyAndOnlyOnce()
    {
        var lists = new Recycler<CommandList>(() => new CommandList { SurfaceSize = Vector2.Zero });
        var commands = lists.Take();
        commands.Add(new QuadDrawCommand([Quad.Rect(Matrix4x4.Identity, new Vector2(10f))]));
        var data = new DefaultCollectedSurfaceData(commands, lists);

        data.Dispose();
        data.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(lists.Take(), Is.SameAs(commands));
            Assert.That(commands.Commands, Is.Empty);
            Assert.That(lists.Take(), Is.Not.SameAs(commands));
        });
    }

    [Test]
    public void ItRendersAtPixelSizeAndProjectsLogicalUnitsOntoTheWholeImage()
    {
        var commands = new CommandList { SurfaceSize = new Vector2(400f, 300f), Scale = 2f };
        commands.Add(new QuadDrawCommand([Quad.Rect(Matrix4x4.Identity, new Vector2(10f))]));
        using var data = new DefaultCollectedSurfaceData(commands);

        var farCorner = Vector4.Transform(new Vector4(400f, 300f, 0f, 1f), data.SurfaceContext.ProjectionMatrix);

        Assert.Multiple(() =>
        {
            Assert.That(data.SurfaceContext.Extent, Is.EqualTo(new Extent2D(800, 600)));
            Assert.That(farCorner.X, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(farCorner.Y, Is.EqualTo(1f).Within(1e-5f));
        });
    }
}
