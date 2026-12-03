using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate nuint FontEngineCallback(in RmlFontRequest request);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_SetFontEngineCallback(FontEngineCallback? callback);

        [LibraryImport(DllName)]
        internal static partial IntPtr RmlUi_GetFontEffect(IntPtr effects, int index);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_FontMesh_Add(IntPtr output, RmlVertex* vertices, int vertexCount,
            int* indices, int indexCount, string? texturePath, nuint textureKey, byte* pixels, int width, int height);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct RmlFontRequest
    {
        public int Operation;
        public IntPtr Path, Family;
        public byte* Bytes;
        public nuint Length, Face, Effects;
        public int FaceIndex, Style, Weight, Fallback, Size, Direction, Kerning;
        public uint PriorCharacter;
        public float LetterSpacing, X, Y, Opacity;
        public uint Rgba;
        public IntPtr Language, FontEffects;
        public int EffectCount;
        public IntPtr Output;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct RmlNativeFontMetrics
    {
        public int Size;
        public float Ascent, Descent, LineSpacing, XHeight, UnderlinePosition, UnderlineThickness;
        public int HasEllipsis;
    }
}
