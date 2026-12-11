using System.Numerics;
using Rin.Core.Graphics;
using Rin.Core.Shared.Math;

namespace Rin.Core.Views.Graphics;

/// <summary>
///     The images a surface renders into. They are <see cref="Extent" /> pixels, while views draw in logical units,
///     so the projection maps <see cref="Extent" /> divided by <see cref="Scale" /> onto them.
/// </summary>
public class SurfaceContext(in Extent2D extent, float scale = 1f)
{
    /// <summary>
    ///     The render extent of the <see cref="MainImageId" /> , <see cref="StencilImageId" /> and <see cref="CopyImageId" />
    /// </summary>
    public Extent2D Extent = extent;

    /// <summary>
    ///     The projection matrix that was used to render this surface
    /// </summary>
    public Matrix4x4 ProjectionMatrix = MathR.ViewportProjection(extent.Width / scale, extent.Height / scale, 0.0f, 1.0f);

    /// <summary>
    ///     How many pixels of <see cref="Extent" /> make one logical unit.
    /// </summary>
    public float Scale = scale;

    /// <summary>
    ///     The id of the image that the surface was rendered to
    /// </summary>
    public uint MainImageId { get; set; }

    /// <summary>
    ///     The id of the stencil image that was used to render the main image
    /// </summary>
    public uint StencilImageId { get; set; }

    /// <summary>
    ///     The id of the copy image that is used for tasks that require some kind of temp copy
    /// </summary>
    public uint CopyImageId { get; set; }
}