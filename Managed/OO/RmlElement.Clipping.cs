using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using System.Runtime.ExceptionServices;

namespace RmlUiSharp
{
    public enum RmlClipMaskOperation { Set, SetInverse, Intersect }

    /// <summary>A copied clip mesh. Transform contains 16 floats in native renderer order when present.</summary>
    public sealed record RmlClipMaskSnapshot(RmlClipMaskOperation Operation, Vector2 Offset, float[]? Transform,
        RmlVertex[] Vertices, int[] Indices);

    public sealed record RmlClippingSnapshot(Rectangle? ScissorRegion, IReadOnlyList<RmlClipMaskSnapshot> Masks);

    public partial class RmlElement
    {
        /// <summary>Copies the scissor rectangle and clip-mask meshes without applying them to the renderer.</summary>
        public unsafe RmlClippingSnapshot CopyClipping(bool forceClipSelf = false)
        {
            var masks = new List<RmlClipMaskSnapshot>();
            ExceptionDispatchInfo? failure = null;
            bool success = RmlUiNative.RmlUi_ElementUtilities_CopyClipping(ValidatedHandle, forceClipSelf,
                out bool hasRegion, out int x, out int y, out int width, out int height,
                (operation, offsetX, offsetY, transform, vertices, vertexCount, indices, indexCount) =>
                {
                    if (failure != null) return;
                    try
                    {
                        masks.Add(new RmlClipMaskSnapshot((RmlClipMaskOperation)operation, new Vector2(offsetX, offsetY),
                            transform == IntPtr.Zero ? null : new ReadOnlySpan<float>((void*)transform, 16).ToArray(),
                            new ReadOnlySpan<RmlVertex>((void*)vertices, vertexCount).ToArray(),
                            new ReadOnlySpan<int>((void*)indices, indexCount).ToArray()));
                    }
                    catch (Exception ex)
                    {
                        failure = ExceptionDispatchInfo.Capture(ex);
                    }
                });
            failure?.Throw();
            if (!success) throw new RmlUiException("RmlUi could not copy the element's clipping geometry.");
            return new RmlClippingSnapshot(hasRegion ? new Rectangle(x, y, width, height) : null, masks.AsReadOnly());
        }
    }
}
