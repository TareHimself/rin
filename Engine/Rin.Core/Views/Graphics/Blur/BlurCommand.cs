using System.Numerics;
using Rin.Core.Graphics;
using Rin.Core.Views.Graphics.Commands;
using Rin.Core.Views.Graphics.PassConfigs;
using Rin.Core.Shared.Math;

namespace Rin.Core.Views.Graphics.Blur;

internal class BlurInitCommand : TCommand<BlurInitPassConfig, BlurInitCommandHandler>
{
    public readonly Vector2 Radius;
    public readonly float Strength;
    public Vector2 BlurP1;
    public Vector2 BlurP2;
    public Vector2 BlurRadius;
    public Vector2 BoundingBoxP1;
    public Vector2 BoundingBoxP2;

    public uint FirstPassImageId;

    // The projection in the AABB rect space
    public Matrix4x4 LocalProjection = Matrix4x4.Identity;

    public uint SecondPassImageId;
    public Vector2 Size;

    public Vector4 Tint;

    // The transform in Surface Space
    public Matrix4x4 Transform;

    /// <remarks>
    ///     The bounding box and radius are in pixels (logical units times <paramref name="scale" />), since they size
    ///     and address the surface's images.
    /// </remarks>
    public BlurInitCommand(in Matrix4x4 transform, float strength, float radius, in Vector2 size,
        in Vector2 surfaceSize, float scale, in Vector4 tint)
    {
        Radius = BlurRadius = new Vector2(radius * scale);
        Strength = strength;
        Size = size;
        Tint = tint;
        var toPixels = transform * Matrix4x4.CreateScale(scale, scale, 1f);
        var boundingBox = Rect2D.Clamp(new Rect2D(Vector2.Zero, size, toPixels),
            new Rect2D(Vector2.Zero, surfaceSize * scale));

        // Need to do pixel rounding for regular bounding box
        BoundingBoxP1 = boundingBox.Offset;
        BoundingBoxP2 = BoundingBoxP1 + boundingBox.Size;
        BoundingBoxP1 = BlurP1 = BoundingBoxP1.Floor();
        BoundingBoxP2 = BlurP2 = BoundingBoxP2.Ceiling();
        Transform = transform;
    }
}

internal class BlurFirstPassCommand(BlurInitCommand initCommand) : TCommand<BlurPassConfig, BlurFirstPassCommandHandler>
{
    public BlurInitCommand InitCommand = initCommand;
}

internal class BlurSecondPassCommand(BlurInitCommand initCommand)
    : TCommand<MainPassConfig, BlurSecondPassCommandHandler>
{
    public BlurInitCommand InitCommand = initCommand;
}

public static class BlurPassExtensions
{
    public static CommandList AddBlur(this CommandList self, in Matrix4x4 transform, in Vector2 size,
        float strength = 5.0f,
        float radius = 5.0f, Vector4? tint = null)
    {
        if (size.X == 0 || size.Y == 0 || strength <= 0 || radius <= 0) return self;
        var initCommand = new BlurInitCommand(transform, strength, radius, size, self.SurfaceSize, self.Scale,
            tint.GetValueOrDefault(Vector4.One));

        var isOffSurface = initCommand.BoundingBoxP2.X <= initCommand.BoundingBoxP1.X ||
                           initCommand.BoundingBoxP2.Y <= initCommand.BoundingBoxP1.Y;
        if (isOffSurface) return self;

        self.Add(initCommand);
        self.Add(new BlurFirstPassCommand(initCommand));
        self.Add(new NoOpCommand());
        self.Add(new BlurSecondPassCommand(initCommand));
        return self;
    }
}
