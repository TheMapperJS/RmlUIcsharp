using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public enum RmlFontEffectLayer { Back, Front }
    public enum RmlGlyphBitmapFormat { Rgba8, Alpha8 }

    public readonly record struct RmlFontEffectInfo(RmlColourB Colour, RmlFontEffectLayer Layer, nuint Fingerprint, bool HasUniqueTexture);

    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct RmlGlyphEffectMetrics(int X, int Y, int Width, int Height);

    /// <summary>One glyph with a tightly packed alpha or RGBA bitmap.</summary>
    public readonly ref struct RmlGlyphBitmap
    {
        public ReadOnlySpan<byte> Pixels { get; }
        public int Width { get; }
        public int Height { get; }
        public RmlGlyphBitmapFormat Format { get; }
        public int BearingX { get; }
        public int BearingY { get; }
        public int Advance { get; }

        public RmlGlyphBitmap(ReadOnlySpan<byte> pixels, int width, int height, RmlGlyphBitmapFormat format,
            int bearingX = 0, int bearingY = 0, int advance = 0)
        {
            Pixels = pixels;
            Width = width;
            Height = height;
            Format = format;
            BearingX = bearingX;
            BearingY = bearingY;
            Advance = advance;
        }

        internal unsafe RmlNativeGlyphBitmap ToNative(byte* pixels) => new()
        {
            Bitmap = pixels, Length = (nuint)Pixels.Length, Width = Width, Height = Height,
            BearingX = BearingX, BearingY = BearingY, Advance = Advance, Format = Format
        };
    }

    /// <summary>A borrowed effect, valid during the font engine's PrepareEffects callback.</summary>
    public readonly ref struct RmlFontEffect
    {
        private readonly IntPtr _handle;
        internal RmlFontEffect(IntPtr handle) => _handle = handle;

        public RmlFontEffectInfo GetInfo()
        {
            if (!RmlUiNative.RmlUi_FontEffect_GetInfo(_handle, out uint rgba, out var layer, out nuint fingerprint, out bool unique))
                throw new InvalidOperationException("The RmlUi font effect is unavailable.");
            return new RmlFontEffectInfo(new RmlColourB((byte)rgba, (byte)(rgba >> 8), (byte)(rgba >> 16), (byte)(rgba >> 24)),
                layer, fingerprint, unique);
        }

        public unsafe bool TryGetGlyphMetrics(RmlGlyphBitmap glyph, out RmlGlyphEffectMetrics metrics)
        {
            fixed (byte* pixels = glyph.Pixels)
                return RmlUiNative.RmlUi_FontEffect_GetGlyphMetrics(_handle, glyph.ToNative(pixels), out metrics);
        }

        /// <summary>Writes premultiplied RGBA pixels for an effect with a unique texture. The destination stride is measured in bytes.</summary>
        public unsafe bool TryGenerateGlyphTexture(RmlGlyphBitmap glyph, Span<byte> destination, int stride, out RmlGlyphEffectMetrics metrics)
        {
            fixed (byte* pixels = glyph.Pixels)
            fixed (byte* output = destination)
                return RmlUiNative.RmlUi_FontEffect_GenerateGlyphTexture(_handle, glyph.ToNative(pixels), output,
                    (nuint)destination.Length, stride, out metrics);
        }
    }
}
