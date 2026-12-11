using System.Numerics;
using Rin.Core.Graphics;
using Rin.Core.Graphics.Windows;
using Rin.Core.Views.Events;
using Rin.Core.Views.Window;
using Rin.Graphics.Null;

namespace Rin.Core.Tests.Views.Window;

public class WindowSurfaceTests : FakeApplicationFixture
{
    private static (WindowSurface Surface, FakeWindow Window) NewSurface(float scale)
    {
        var window = new FakeWindow { Size = new Extent2D(800, 600), Scale = scale };
        var surface = new WindowSurface(new FakeWindowRenderer(window), new NullGraphicsModule());
        surface.Init();
        return (surface, window);
    }

    [Test]
    public void ItsSizeIsTheWindowsPixelsDividedByTheScale()
    {
        var (surface, _) = NewSurface(2f);

        Assert.Multiple(() =>
        {
            Assert.That(surface.GetSize(), Is.EqualTo(new Vector2(400f, 300f)));
            Assert.That(surface.GetScale(), Is.EqualTo(2f));
        });
    }

    [Test]
    public void ACursorEventReachesViewsInLogicalUnits()
    {
        var (surface, window) = NewSurface(2f);
        Vector2? received = null;
        surface.OnCursorUp += e => received = e.Position;

        window.RaiseCursorButton(new Vector2(100f, 60f), InputState.Released);

        Assert.That(received, Is.EqualTo(new Vector2(50f, 30f)));
    }

    [Test]
    public void TheCursorPositionIsReadAndWrittenInLogicalUnits()
    {
        var (surface, window) = NewSurface(2f);
        window.Cursor = new Vector2(100f, 60f);

        surface.SetCursorPosition(new Vector2(10f, 20f));

        Assert.Multiple(() =>
        {
            Assert.That(surface.GetCursorPosition(), Is.EqualTo(new Vector2(50f, 30f)));
            Assert.That(window.LastCursorSet, Is.EqualTo(new Vector2(20f, 40f)));
        });
    }

    [Test]
    public void TheTypingRectReachesTheWindowInPixels()
    {
        var (surface, window) = NewSurface(1.5f);

        surface.SetTypingRect(null!, new Rect2D(new Vector2(10f, 20f), new Vector2(2f, 16f)));

        Assert.Multiple(() =>
        {
            Assert.That(window.LastTypingRect?.Offset, Is.EqualTo(new Vector2(15f, 30f)));
            Assert.That(window.LastTypingRect?.Size, Is.EqualTo(new Vector2(3f, 24f)));
        });
    }

    [Test]
    public void AResizePicksUpANewScaleEvenWhenThePixelSizeIsUnchanged()
    {
        var (surface, window) = NewSurface(1f);

        window.Scale = 2f;
        window.RaiseResize();

        Assert.Multiple(() =>
        {
            Assert.That(surface.GetSize(), Is.EqualTo(new Vector2(400f, 300f)));
            Assert.That(surface.GetScale(), Is.EqualTo(2f));
        });
    }

    [Test]
    public void AScaleChangeLaysViewsOutAtTheNewLogicalSize()
    {
        var window = new FakeWindow { Size = new Extent2D(800, 600), Scale = 1f };
        var surface = RecordingSurface.Create(window);

        window.Scale = 2f;
        window.RaiseScaleChanged();

        Assert.That(surface.LaidOutSizes, Is.EqualTo(new[] { new Vector2(400f, 300f) }));
    }

    [Test]
    public void ADpiChangeLaysViewsOutOnceEvenThoughTheWindowRaisesAResizeAndAScaleChange()
    {
        var window = new FakeWindow { Size = new Extent2D(800, 600), Scale = 1f };
        var surface = RecordingSurface.Create(window);

        window.Size = new Extent2D(1600, 1000);
        window.Scale = 2f;
        window.RaiseResize();
        window.RaiseScaleChanged();

        Assert.That(surface.LaidOutSizes, Is.EqualTo(new[] { new Vector2(800f, 500f) }));
    }

    [Test]
    public void ASurfaceThatOverridesItsScaleIgnoresTheWindowsDpi()
    {
        var window = new FakeWindow { Size = new Extent2D(800, 600), Scale = 2f };
        var surface = RecordingSurface.Create(window, ownScale: 1f);
        Vector2? received = null;
        surface.OnCursorUp += e => received = e.Position;

        window.RaiseCursorButton(new Vector2(100f, 60f), InputState.Released);
        window.Scale = 3f;
        window.RaiseScaleChanged();

        Assert.Multiple(() =>
        {
            Assert.That(surface.GetSize(), Is.EqualTo(new Vector2(800f, 600f)));
            Assert.That(received, Is.EqualTo(new Vector2(100f, 60f)));
            Assert.That(surface.LaidOutSizes, Is.Empty);
        });
    }

    [Test]
    public void ASurfaceWithItsOwnScaleLaysOutAgainWhenItChanges()
    {
        var window = new FakeWindow { Size = new Extent2D(800, 600), Scale = 1f };
        var surface = RecordingSurface.Create(window, ownScale: 1f);

        surface.OwnScale = 4f;

        Assert.That(surface.LaidOutSizes, Is.EqualTo(new[] { new Vector2(200f, 150f) }));
    }

    /// <summary>
    ///     Records every size views are laid out at, and optionally uses its own scale in place of the window's.
    /// </summary>
    private sealed class RecordingSurface(IWindowRenderer renderer) : WindowSurface(renderer, new NullGraphicsModule())
    {
        private float? _ownScale;

        public List<Vector2> LaidOutSizes { get; } = [];

        public float OwnScale
        {
            set
            {
                _ownScale = value;
                NotifyScaleChanged();
            }
        }

        public static RecordingSurface Create(FakeWindow window, float? ownScale = null)
        {
            var surface = new RecordingSurface(new FakeWindowRenderer(window)) { _ownScale = ownScale };
            surface.Init();
            return surface;
        }

        public override float GetScale()
        {
            return _ownScale ?? base.GetScale();
        }

        public override void ReceiveResize(ResizeSurfaceEvent e)
        {
            LaidOutSizes.Add(e.Size);
            base.ReceiveResize(e);
        }
    }
}
