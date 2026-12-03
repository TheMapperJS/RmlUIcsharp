using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate IntPtr FontEffectCreate(IntPtr name, IntPtr arguments, out uint rgba, out int layer, out int uniqueTexture);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void FontEffectRelease(IntPtr instance);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal delegate bool FontEffectMeasure(IntPtr instance, in RmlNativeGlyphBitmap glyph, ref RmlGlyphEffectMetrics metrics);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void FontEffectGenerate(IntPtr instance, in RmlNativeGlyphBitmap glyph, byte* destination,
            int width, int height, int stride);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_RegisterFontEffect([MarshalAs(UnmanagedType.LPUTF8Str)] string name,
            FontEffectCreate create, FontEffectRelease release, FontEffectMeasure measure, FontEffectGenerate generate);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_FontEffect_GetInfo(IntPtr effect, out uint rgba, out RmlFontEffectLayer layer,
            out nuint fingerprint, [MarshalAs(UnmanagedType.I1)] out bool uniqueTexture);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_FontEffect_GetGlyphMetrics(IntPtr effect, in RmlNativeGlyphBitmap glyph,
            out RmlGlyphEffectMetrics metrics);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_FontEffect_GenerateGlyphTexture(IntPtr effect, in RmlNativeGlyphBitmap glyph,
            byte* destination, nuint length, int stride, out RmlGlyphEffectMetrics metrics);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct RmlNativeGlyphBitmap
    {
        public byte* Bitmap;
        public nuint Length;
        public int Width, Height, BearingX, BearingY, Advance;
        public RmlGlyphBitmapFormat Format;
    }
}
