using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_Element_CopyLayoutBox(IntPtr element, int index,
            out RmlLayoutBox box, out float x, out float y);

        [LibraryImport(DllName)]
        internal static partial void RmlUi_Element_SetLayoutBox(IntPtr element, in RmlLayoutBox box);

        [LibraryImport(DllName)]
        internal static partial void RmlUi_Element_AddLayoutBox(IntPtr element, in RmlLayoutBox box, float x, float y);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_ElementUtilities_BuildBox(IntPtr element, float width, float height,
            [MarshalAs(UnmanagedType.I1)] bool inlineElement, out RmlLayoutBox output);

        [LibraryImport(DllName)]
        internal static partial void RmlUi_ElementUtilities_FormatElement(IntPtr element, float width, float height);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_ElementUtilities_GetBoundingBox(IntPtr element, RmlBoxArea area,
            out float left, out float top, out float right, out float bottom);

        [LibraryImport(DllName)]
        internal static partial float RmlUi_ElementUtilities_GetDensityIndependentPixelRatio(IntPtr element);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_ElementUtilities_PositionElement(IntPtr element, float x, float y, RmlPositionAnchor anchor);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int RmlUi_ElementUtilities_GetStringWidth(IntPtr element, string text, nuint length, uint previous);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_ElementUtilities_ApplyTransform(IntPtr element);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_ElementUtilities_GetClippingRegion(IntPtr element,
            [MarshalAs(UnmanagedType.I1)] bool forceClipSelf, out int x, out int y, out int width, out int height);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_ElementUtilities_SetClippingRegion(IntPtr element,
            [MarshalAs(UnmanagedType.I1)] bool forceClipSelf);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void ClipMaskSnapshotCallback(int operation, float x, float y, IntPtr transform,
            IntPtr vertices, int vertexCount, IntPtr indices, int indexCount);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_ElementUtilities_CopyClipping(IntPtr element,
            [MarshalAs(UnmanagedType.I1)] bool forceClipSelf, [MarshalAs(UnmanagedType.I1)] out bool hasRegion,
            out int x, out int y, out int width, out int height, ClipMaskSnapshotCallback callback);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_ElementUtilities_ApplyDataViewsControllers(IntPtr element);
    }
}
