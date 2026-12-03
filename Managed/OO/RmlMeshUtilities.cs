using System;
using System.Numerics;
using System.Runtime.ExceptionServices;

namespace RmlUiSharp
{
    /// <summary>Generates managed mesh snapshots using premultiplied RGBA colors.</summary>
    public static class RmlMeshUtilities
    {
        public static (RmlVertex[] Vertices, int[] Indices) GenerateQuad(Vector2 origin, Vector2 size, RmlColourB color) =>
            CopyMesh(result => RmlUiNative.RmlUi_MeshUtilities_GenerateQuad(origin.X, origin.Y, size.X, size.Y, Pack(color), result));

        public static (RmlVertex[] Vertices, int[] Indices) GenerateQuad(Vector2 origin, Vector2 size, RmlColourB color,
            Vector2 topLeftTexCoord, Vector2 bottomRightTexCoord) =>
            CopyMesh(result => RmlUiNative.RmlUi_MeshUtilities_GenerateTexturedQuad(origin.X, origin.Y, size.X, size.Y,
                Pack(color), topLeftTexCoord.X, topLeftTexCoord.Y, bottomRightTexCoord.X, bottomRightTexCoord.Y, result));

        public static (RmlVertex[] Vertices, int[] Indices) GenerateLine(Vector2 position, Vector2 size, RmlColourB color) =>
            CopyMesh(result => RmlUiNative.RmlUi_MeshUtilities_GenerateLine(position.X, position.Y, size.X, size.Y, Pack(color), result));

        public static (RmlVertex[] Vertices, int[] Indices) GenerateBackground(RmlRenderBoxData box, RmlColourB color) =>
            CopyMesh(result => RmlUiNative.RmlUi_MeshUtilities_GenerateBackground(box, Pack(color), result));

        public static void GenerateQuad(RmlMesh mesh, Vector2 origin, Vector2 size, RmlColourB color)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            mesh.Append(GenerateQuad(origin, size, color));
        }

        public static void GenerateQuad(RmlMesh mesh, Vector2 origin, Vector2 size, RmlColourB color,
            Vector2 topLeftTexCoord, Vector2 bottomRightTexCoord)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            mesh.Append(GenerateQuad(origin, size, color, topLeftTexCoord, bottomRightTexCoord));
        }

        public static void GenerateLine(RmlMesh mesh, Vector2 position, Vector2 size, RmlColourB color)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            mesh.Append(GenerateLine(position, size, color));
        }

        public static void GenerateBackground(RmlMesh mesh, RmlRenderBoxData box, RmlColourB color)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            mesh.Append(GenerateBackground(box, color));
        }

        public static void GenerateBackgroundBorder(RmlMesh mesh, RmlRenderBoxData box, RmlColourB background,
            RmlColourB top, RmlColourB right, RmlColourB bottom, RmlColourB left)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            mesh.Append(box.GenerateMesh(background, top, right, bottom, left));
        }

        internal static unsafe (RmlVertex[] Vertices, int[] Indices) CopyMesh(Func<RmlUiNative.MeshSnapshotCallback, bool> generate)
        {
            RmlVertex[] vertices = Array.Empty<RmlVertex>();
            int[] indices = Array.Empty<int>();
            ExceptionDispatchInfo? failure = null;
            bool success = generate((vertexData, vertexCount, indexData, indexCount) =>
            {
                try
                {
                    vertices = new ReadOnlySpan<RmlVertex>((void*)vertexData, vertexCount).ToArray();
                    indices = new ReadOnlySpan<int>((void*)indexData, indexCount).ToArray();
                }
                catch (Exception ex)
                {
                    failure = ExceptionDispatchInfo.Capture(ex);
                }
            });
            failure?.Throw();
            if (!success) throw new RmlUiException("RmlUi could not generate the mesh.");
            return (vertices, indices);
        }

        internal static uint Pack(RmlColourB color) => (uint)color.Red | ((uint)color.Green << 8)
            | ((uint)color.Blue << 16) | ((uint)color.Alpha << 24);
    }
}
