using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct RmlBoxCorners(float TopLeft, float TopRight, float BottomRight, float BottomLeft);

    /// <summary>A copy of the box geometry needed by RmlUi's mesh generator.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct RmlRenderBoxData(float Width, float Height, float BorderX, float BorderY,
        RmlBoxEdges Border, RmlBoxCorners Radius)
    {
        public Vector2 FillSize => new(Width, Height);
        public Vector2 BorderOffset => new(BorderX, BorderY);
        public Vector2 FillOffset => Border.TopLeft;

        /// <summary>Generates a mesh with vertices relative to the border box. Supply premultiplied RGBA colors.</summary>
        public (RmlVertex[] Vertices, int[] Indices) GenerateMesh(RmlColourB background = default,
            RmlColourB top = default, RmlColourB right = default, RmlColourB bottom = default, RmlColourB left = default)
        {
            var box = this;
            return RmlMeshUtilities.CopyMesh(result => RmlUiNative.RmlUi_RenderBox_GenerateMesh(box,
                RmlMeshUtilities.Pack(background), RmlMeshUtilities.Pack(top), RmlMeshUtilities.Pack(right),
                RmlMeshUtilities.Pack(bottom), RmlMeshUtilities.Pack(left), result));
        }
    }

    public partial class RmlElement
    {
        public bool TryCopyRenderBox(RmlBoxArea fillArea, int index, out RmlRenderBoxData data) =>
            RmlUiNative.RmlUi_Element_CopyRenderBox(ValidatedHandle, fillArea, index, out data);
    }

    public sealed partial class RmlRenderBox
    {
        public RmlRenderBoxData Copy()
        {
            if (!RmlUiNative.RmlUi_RenderBox_Read(Handle, out var data))
                throw new ObjectDisposedException(nameof(RmlRenderBox));
            return data;
        }

        public void Update(RmlRenderBoxData data)
        {
            if (!RmlUiNative.RmlUi_RenderBox_Write(Handle, data))
                throw new ObjectDisposedException(nameof(RmlRenderBox));
        }
    }
}
