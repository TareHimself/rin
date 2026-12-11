using System.Numerics;
using Rin.Core.Graphics;
using Rin.Core.Views.Graphics.Quads;
using Rin.Shade;

namespace Rin.Core.Views.Graphics.Shaders;

[Shader]
public partial class QuadBatchShader : ViewShader<QuadBatchShader.FragmentIn>
{
    public struct PushConstants
    {
        public Matrix4x4 Projection;

        /// <summary>
        ///     Pixels per logical unit, to bring the pixel fragment position into the quads' logical space.
        /// </summary>
        public float Scale;

        public DeviceSpan<Quad> Quads;
    }

    public struct VertexIn
    {
        [InstanceId] public int InstanceId;
        [VertexId] public int VertexId;
    }

    public struct VertexOut
    {
        [Semantic("UV")] public Vector2 Uv;
        [Semantic("QUAD_INDEX")] public int QuadIndex;
        [Position] public Vector4 Position;
    }

    public struct FragmentIn
    {
        [Semantic("UV")] public Vector2 Uv;
        [Semantic("QUAD_INDEX")] public int QuadIndex;
        [Position] public Vector2 Coordinate;
    }

    [Push] protected PushConstants Push;

    [Vertex]
    public VertexOut Vertex(VertexIn input)
    {
        var quad = Push.Quads[input.InstanceId];
        var corners = new[]
        {
            new Vector2(0f, 0f), new Vector2(quad.Size.X, 0f), new Vector2(quad.Size.X, quad.Size.Y),
            new Vector2(0f, 0f), new Vector2(quad.Size.X, quad.Size.Y), new Vector2(0f, quad.Size.Y)
        };

        var corner = corners[input.VertexId];
        var projected = Vector4.Transform(Vector4.Transform(new Vector4(corner, 0f, 1f), quad.Transform), Push.Projection);

        VertexOut output;
        output.QuadIndex = input.InstanceId;
        output.Position = new Vector4(projected.X, projected.Y, 0f, 1f);
        output.Uv = corner / quad.Size;
        return output;
    }

    private static Vector4 ColorOf(Color color)
    {
        return new Vector4(color.R, color.G, color.B, color.A);
    }

    private static Vector4 Coverage(Vector4 color, float distance)
    {
        var aaWidth = 0.5f * Max(Fwidth(distance), 1e-6f);
        if (distance > aaWidth) Discard();

        var alpha = SmoothStep(-aaWidth, aaWidth, distance);
        return Lerp(color, new Vector4(color.XYZ, 0f), alpha);
    }

    private static Vector2 AtlasUv(Vector2 uv, Vector4 mapping)
    {
        return mapping.XY + (mapping.ZW - mapping.XY) * uv;
    }

    protected override Vector4 Color(FragmentIn input)
    {
        var quad = Push.Quads[input.QuadIndex];
        var mode = quad.Mode;
        var position = input.Coordinate / Push.Scale;
        var pixel = 1f / Push.Scale;

        switch (mode)
        {
            case Quad.RenderMode.Line:
            {
                var data = quad.LineInfo;
                var distance = Sd.Segment(position, data.Begin, data.End) - data.Thickness * 0.5f;
                return Coverage(ColorOf(data.Color), distance);
            }

            case Quad.RenderMode.Circle:
            {
                var data = quad.CircleInfo;
                var local = ViewShaderMath.TransformPoint(position, data.InverseTransform);
                var distance = Sd.Circle(local, new Vector2(data.Radius), data.Radius);
                return Coverage(ColorOf(data.Color), distance);
            }

            case Quad.RenderMode.Rectangle:
            {
                var data = quad.RectangleInfo;
                var local = ViewShaderMath.TransformPoint(position, data.InverseTransform);
                var halfSize = quad.Size / 2f;
                var distance = ViewShaderMath.SdRoundedBox(local - halfSize, halfSize, data.BorderRadius);
                return Coverage(ColorOf(data.Color), distance);
            }

            case Quad.RenderMode.QuadraticCurve:
            {
                var data = quad.QuadraticCurveInfo;
                var distance = Sd.Bezier(position, data.Begin, data.End, data.Control) - data.Thickness * 0.5f;
                return Coverage(ColorOf(data.Color), distance);
            }

            case Quad.RenderMode.CubicCurve:
            {
                var data = quad.CubicCurveInfo;
                var distance = Sd.Cubic(position, data.Begin, data.End, data.ControlA, data.ControlB) -
                               data.Thickness * 0.5f;
                return Coverage(ColorOf(data.Color), distance);
            }

            case Quad.RenderMode.Texture:
            {
                var data = quad.TextureInfo;
                var uv = AtlasUv(input.Uv, data.UV);
                var color = BindlessData.SampleTexture(data.ImageHandle, uv, ImageTiling.Repeat, ImageFilter.Linear) * data.Tint;
                return ViewShaderMath.ApplyBorderRadius(position, color, data.BorderRadius, quad.Size,
                    data.InverseTransform, pixel);
            }

            case Quad.RenderMode.Mtsdf:
            {
                var data = quad.MtsdfInfo;
                var uv = AtlasUv(input.Uv, data.UV);
                var msd = BindlessData.SampleTexture(data.ImageHandle, uv, ImageTiling.ClampEdge, ImageFilter.Linear).XYZ;
                var textureSize = BindlessData.GetTextureSize(data.ImageHandle);
                var actualSize = textureSize * (data.UV.ZW - data.UV.XY);

                var sd = ViewShaderMath.Median(msd.X, msd.Y, msd.Z);
                var distance = ViewShaderMath.ScreenPxRange(input.Uv, actualSize, data.PixelRange) * (sd - 0.5f);
                var opacity = 1f - Clamp(distance + 0.5f, 0f, 1f);
                return new Vector4(data.Color.XYZ, data.Color.W * opacity);
            }

            case Quad.RenderMode.ColorWheel:
            {
                var data = quad.ColorWheelInfo;
                var centered = input.Uv * 2f - new Vector2(1f);
                var radius = Sqrt(centered.X * centered.X + centered.Y * centered.Y);
                const float pi = 3.14159265359f;
                var hue = (Atan2(centered.Y, centered.X) + pi) / (pi * 2f);
                var rgb = ViewShaderMath.Hsv2Rgb(new Vector3(hue, radius, 1f));
                return ViewShaderMath.ApplyBorderRadius(position, new Vector4(rgb, 1f), BorderRadius.All(quad.Size.X / 2f),
                    quad.Size, data.InverseTransform, pixel);
            }

            case Quad.RenderMode.Gradient:
            {
                var data = quad.GradientInfo;
                var axis = data.End - data.Begin;
                var offset = input.Uv - data.Begin;
                var along = Dot(offset, axis) / Max(Dot(axis, axis), 1e-6f);
                var color = Lerp(ColorOf(data.From), ColorOf(data.To), Clamp(along, 0f, 1f));
                return ViewShaderMath.ApplyBorderRadius(position, color, data.BorderRadius, quad.Size,
                    data.InverseTransform, pixel);
            }

            default:
                return new Vector4(1f);
        }
    }
}
