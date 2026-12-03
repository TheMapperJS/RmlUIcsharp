using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    /// <summary>Low-level interop for the RmlUi 6.3 native wrapper.</summary>
    public static unsafe partial class RmlUiNative
    {
        private const string DllName = "RmlUiWrapper";

        public static string? PtrToString(IntPtr ptr) =>
            ptr == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(ptr);
    }
}
