using System.Numerics;
using Rin.Core.Graphics;
using Rin.Shade;

namespace Rin.Core.Views.Graphics.Shaders;

/// <summary>
///     Writes the stencil mask for a batch of clip regions: one instance per clip, drawn as a quad, with the
///     fragments outside the clip's rounded rectangle discarded. No color attachment is written.
/// </summary>
[Shader]
public partial class StencilBatchShader : Shader
{
    public struct PushConstants
    {
        public Matrix4x4 Projection;

        /// <summary>
        ///     Pixels per logical unit, to bring the pixel fragment position into the clips' logical space.
        /// </summary>
        public float Scale;

        public DeviceSpan<StencilClip> Clips;
    }

    public struct VertexIn
    {
        [InstanceId] public int InstanceId;
        [VertexId] public int VertexId;
    }

    public struct VertexOut
    {
        [Semantic("QUAD_INDEX")] public int QuadIndex;
        [Position] public Vector4 Position;
    }

    public struct FragmentIn
    {
        [Semantic("QUAD_INDEX")] public int QuadIndex;
        [Position] public Vector2 Coordinate;
    }

    [Push] protected PushConstants Push;

    [Vertex]
    public VertexOut Vertex(VertexIn input)
    {
        var corners = new[]
        {
            new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f),
            new Vector2(-1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f)
        };

        var corner = corners[input.VertexId];

        VertexOut output;
        output.QuadIndex = input.InstanceId;
        output.Position = new Vector4(corner.X, corner.Y, 0f, 1f);
        return output;
    }

    [Fragment, Stencil]
    public void Fragment(FragmentIn input)
    {
        var clip = Push.Clips[input.QuadIndex];
        var result = ViewShaderMath.ApplyBorderRadius(input.Coordinate / Push.Scale, new Vector4(0f, 0f, 0f, 1f),
            BorderRadius.All(0f), clip.Size, clip.InverseTransform, 1f / Push.Scale);

        if (result.W > 0.01f) Discard();
    }
}
