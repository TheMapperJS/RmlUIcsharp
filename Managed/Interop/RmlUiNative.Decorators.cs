using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        // ─────────────────────────────────────────────────────────────────────
        // Delegates – Decorators
        // ─────────────────────────────────────────────────────────────────────

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr DecoratorInstanceDelegate([MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void DecoratorReleaseDelegate(IntPtr decoratorData);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void DecoratorRenderDelegate(IntPtr decoratorData, IntPtr element, IntPtr elementHandle);

        // ─────────────────────────────────────────────────────────────────────
        // Decorators
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_RegisterDecoratorInstancer(string name, DecoratorInstanceDelegate instCb, DecoratorReleaseDelegate relCb, DecoratorRenderDelegate rndCb);
    }
}
