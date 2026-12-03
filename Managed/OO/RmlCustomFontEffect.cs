using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    /// <summary>A custom RCSS font-effect instance created by a registered managed factory.</summary>
    public abstract class RmlCustomFontEffect
    {
        private static readonly List<RmlUiNative.FontEffectCreate> Factories = new();
        private static readonly RmlUiNative.FontEffectRelease ReleaseCallback = ReleaseInstance;
        private static readonly RmlUiNative.FontEffectMeasure MeasureCallback = Measure;
        private static readonly RmlUiNative.FontEffectGenerate GenerateCallback;

        static unsafe RmlCustomFontEffect()
        {
            GenerateCallback = Generate;
        }

        public abstract RmlColourB Colour { get; }
        public virtual RmlFontEffectLayer Layer => RmlFontEffectLayer.Back;
        public virtual bool HasUniqueTexture => false;

        public virtual bool GetGlyphMetrics(RmlGlyphBitmap glyph, ref RmlGlyphEffectMetrics metrics) => true;

        /// <summary>Writes premultiplied RGBA pixels for a unique effect texture. Stride is measured in bytes.</summary>
        public virtual void GenerateGlyphTexture(RmlGlyphBitmap glyph, Span<byte> destination, int width, int height, int stride) { }

        /// <summary>Called once when native RmlUi releases this instance.</summary>
        public virtual void Release() { }

        /// <summary>Registers a factory that receives one parsed RCSS argument. Quote arguments containing spaces.</summary>
        public static bool Register(string name, Func<string, string, RmlCustomFontEffect?> factory)
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
            ArgumentNullException.ThrowIfNull(factory);
            RmlUiNative.FontEffectCreate create = (IntPtr effectName, IntPtr arguments, out uint rgba, out int layer, out int unique) =>
            {
                rgba = 0;
                layer = 0;
                unique = 0;
                try
                {
                    var instance = factory(RmlUiNative.PtrToString(effectName) ?? string.Empty,
                        RmlUiNative.PtrToString(arguments) ?? string.Empty);
                    if (instance == null) return IntPtr.Zero;

                    var colour = instance.Colour;
                    rgba = (uint)colour.Red | ((uint)colour.Green << 8) | ((uint)colour.Blue << 16) | ((uint)colour.Alpha << 24);
                    layer = (int)instance.Layer;
                    unique = instance.HasUniqueTexture ? 1 : 0;
                    return GCHandle.ToIntPtr(GCHandle.Alloc(instance));
                }
                catch (Exception ex)
                {
                    TraceFailure(ex);
                    return IntPtr.Zero;
                }
            };

            Factories.EnsureCapacity(Factories.Count + 1);
            if (!RmlUiNative.RmlUi_RegisterFontEffect(name, create, ReleaseCallback, MeasureCallback, GenerateCallback))
                return false;

            Factories.Add(create);
            return true;
        }

        internal static void ClearRegistrations() => Factories.Clear();

        private static void ReleaseInstance(IntPtr handle)
        {
            var instance = GCHandle.FromIntPtr(handle);
            try
            {
                if (instance.Target is RmlCustomFontEffect effect) effect.Release();
            }
            catch (Exception ex)
            {
                TraceFailure(ex);
            }
            finally
            {
                instance.Free();
            }
        }

        private static bool Measure(IntPtr handle, in RmlNativeGlyphBitmap glyph, ref RmlGlyphEffectMetrics metrics)
        {
            try
            {
                return GCHandle.FromIntPtr(handle).Target is RmlCustomFontEffect effect
                    && effect.GetGlyphMetrics(ReadGlyph(glyph), ref metrics);
            }
            catch (Exception ex)
            {
                TraceFailure(ex);
                return false;
            }
        }

        private static unsafe void Generate(IntPtr handle, in RmlNativeGlyphBitmap glyph, byte* destination,
            int width, int height, int stride)
        {
            try
            {
                if (destination == null || width <= 0 || height <= 0 || stride <= 0 || width > stride / 4) return;
                int length = checked((height - 1) * stride + width * 4);
                if (GCHandle.FromIntPtr(handle).Target is RmlCustomFontEffect effect)
                    effect.GenerateGlyphTexture(ReadGlyph(glyph), new Span<byte>(destination, length), width, height, stride);
            }
            catch (Exception ex)
            {
                TraceFailure(ex);
            }
        }

        private static unsafe RmlGlyphBitmap ReadGlyph(in RmlNativeGlyphBitmap glyph) => new(
            new ReadOnlySpan<byte>(glyph.Bitmap, checked((int)glyph.Length)), glyph.Width, glyph.Height,
            glyph.Format, glyph.BearingX, glyph.BearingY, glyph.Advance);

        private static void TraceFailure(Exception ex) =>
            System.Diagnostics.Trace.TraceError("RmlUi custom font effect callback failed: {0}", ex);
    }
}
