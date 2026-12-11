using Examples.RenderGraphOverlay.Snapshot;
using Rin.Core.Graphics;
using Rin.Core.Graphics.Graph;
using Rin.Core.Graphics.Windows;

namespace Examples.Tests.RenderGraphOverlay.Snapshot;

public class GraphSnapshotServiceTests
{
    [Test]
    public void ARequestSurvivesAFrameThatIsDroppedBeforeItIsRendered()
    {
        var renderer = new CollectingRenderer();
        using var service = new GraphSnapshotService(renderer);
        service.Request();

        renderer.Collect();
        var rendered = renderer.Collect();
        var builder = new CountingBuilder();
        rendered.Write(builder);

        Assert.That(builder.PassCount, Is.EqualTo(1));
    }

    [Test]
    public void OnlyTheFirstRenderedFrameProbesTheGraph()
    {
        var renderer = new CollectingRenderer();
        using var service = new GraphSnapshotService(renderer);
        service.Request();

        var first = renderer.Collect();
        var second = renderer.Collect();
        var builder = new CountingBuilder();
        first.Write(builder);
        second.Write(builder);

        Assert.That(builder.PassCount, Is.EqualTo(1));
    }

    [Test]
    public void NothingIsProbedWithoutARequest()
    {
        var renderer = new CollectingRenderer();
        using var service = new GraphSnapshotService(renderer);

        var builder = new CountingBuilder();
        renderer.Collect().Write(builder);

        Assert.That(builder.PassCount, Is.Zero);
    }

    private sealed class Collected : IGraphCollector
    {
        private readonly List<ICollectedData> _data = [];

        public void Add(ICollectedData data)
        {
            _data.Add(data);
        }

        public void Write(IGraphBuilder builder)
        {
            foreach (var data in _data) data.Write(builder);
        }
    }

    private sealed class CountingBuilder : IGraphBuilder
    {
        public int PassCount { get; private set; }

        public uint AddPass(IPass pass)
        {
            return (uint)++PassCount;
        }

        public uint AddExternalImage(ResourceHandle handle, GraphResourceFlags flags = GraphResourceFlags.None,
            Action? onDispose = null)
        {
            throw new NotSupportedException();
        }

        public uint AddExternalBuffer(in DeviceBufferView view, GraphResourceFlags flags = GraphResourceFlags.None,
            Action? onDispose = null)
        {
            throw new NotSupportedException();
        }

        public void AddDisposable(IDisposable disposable)
        {
        }

        public T GetOrAddShared<T>(object key, Func<IGraphBuilder, T> create) where T : class
        {
            return create(this);
        }
    }

    /// <summary>
    ///     A window renderer that only raises <see cref="OnCollect" />, returning what was collected.
    /// </summary>
    private sealed class CollectingRenderer : IWindowRenderer
    {
        public bool VsyncEnabled => true;

        public uint DestinationImageId => 0;

        public event Action<IGraphCollector>? OnCollect;

        public Collected Collect()
        {
            var collected = new Collected();
            OnCollect?.Invoke(collected);
            return collected;
        }

        IRenderData? IRenderer.Collect()
        {
            return null;
        }

        public bool BeginFrame(IRenderData data, IGraphBuilder builder)
        {
            return false;
        }

        public void EndFrame(IExecutionContext ctx)
        {
        }

        public IWindow GetWindow()
        {
            throw new NotSupportedException();
        }

        public Extent2D GetRenderExtent()
        {
            return new Extent2D(1, 1);
        }

        public void SetVsyncEnabled(bool enabled)
        {
        }

        public void Dispose()
        {
        }
    }
}
