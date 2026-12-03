using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_Context_ProcessMouseWheelVector(IntPtr context, float x, float y, int modifiers);

        [LibraryImport(DllName)]
        internal static partial void RmlUi_Element_ScrollIntoViewWithOptions(IntPtr element,
            RmlScrollAlignment vertical, RmlScrollAlignment horizontal, RmlScrollBehavior behavior, RmlScrollParentage parentage);
    }
}
