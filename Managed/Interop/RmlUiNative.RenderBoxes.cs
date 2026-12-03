using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void MeshSnapshotCallback(IntPtr vertices, int vertexCount, IntPtr indices, int indexCount);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_Element_CopyRenderBox(IntPtr element, RmlBoxArea fillArea, int index,
            out RmlRenderBoxData output);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_RenderBox_Read(IntPtr box, out RmlRenderBoxData output);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_RenderBox_Write(IntPtr box, in RmlRenderBoxData data);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_RenderBox_GenerateMesh(in RmlRenderBoxData data, uint background,
            uint top, uint right, uint bottom, uint left, MeshSnapshotCallback result);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_MeshUtilities_GenerateQuad(float x, float y, float width, float height,
            uint color, MeshSnapshotCallback result);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_MeshUtilities_GenerateTexturedQuad(float x, float y, float width, float height,
            uint color, float u0, float v0, float u1, float v1, MeshSnapshotCallback result);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_MeshUtilities_GenerateLine(float x, float y, float width, float height,
            uint color, MeshSnapshotCallback result);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_MeshUtilities_GenerateBackground(in RmlRenderBoxData data, uint color,
            MeshSnapshotCallback result);
    }
}
