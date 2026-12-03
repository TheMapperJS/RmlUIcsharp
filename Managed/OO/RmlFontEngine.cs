using System;
using System.Numerics;
using System.Text;

namespace RmlUiSharp
{
    public enum RmlFontStyle { Normal, Italic }
    public enum RmlTextDirection { Auto, LeftToRight, RightToLeft }
    public enum RmlFontKerning { Auto, Normal, None }

    public readonly record struct RmlFontFaceOptions(int FaceIndex, string? Family, RmlFontStyle Style, int Weight, bool IsFallback);

    public readonly record struct RmlFontMetrics(int Size, float Ascent, float Descent, float LineSpacing,
        float XHeight, float UnderlinePosition, float UnderlineThickness, bool HasEllipsis);

    public readonly record struct RmlTextShaping(string Language, RmlTextDirection Direction, RmlFontKerning Kerning, float LetterSpacing);

    public readonly ref struct RmlFontEffects
    {
        private readonly IntPtr _effects;
        public int Count { get; }

        internal RmlFontEffects(IntPtr effects, int count) { _effects = effects; Count = count; }

        public RmlFontEffect GetEffect(int index) => new(this[index]);

        /// <summary>Gets a borrowed native effect pointer, valid only during PrepareEffects.</summary>
        public IntPtr this[int index] => (uint)index < (uint)Count
            ? RmlUiNative.RmlUi_GetFontEffect(_effects, index)
            : throw new ArgumentOutOfRangeException(nameof(index));
    }

    public readonly ref struct RmlFontMeshWriter
    {
        private readonly IntPtr _output;
        internal RmlFontMeshWriter(IntPtr output) => _output = output;

        public bool AddMesh(ReadOnlySpan<RmlVertex> vertices, ReadOnlySpan<int> indices, string? texturePath = null) =>
            Add(vertices, indices, texturePath, 0, default, 0, 0);

        /// <summary>Submits premultiplied RGBA pixels. A nonzero atlas key identifies immutable pixels until font resources are released.</summary>
        public bool AddAtlasMesh(ReadOnlySpan<RmlVertex> vertices, ReadOnlySpan<int> indices, nuint atlasKey,
            ReadOnlySpan<byte> pixels, int width, int height)
        {
            if (atlasKey == 0 || width <= 0 || height <= 0 || (long)width * height > int.MaxValue / 4
                || pixels.Length != width * height * 4)
                throw new ArgumentException("Atlas meshes require a key and exactly width × height × 4 bytes.");

            return Add(vertices, indices, null, atlasKey, pixels, width, height);
        }

        private unsafe bool Add(ReadOnlySpan<RmlVertex> vertices, ReadOnlySpan<int> indices, string? texturePath,
            nuint atlasKey, ReadOnlySpan<byte> pixels, int width, int height)
        {
            fixed (RmlVertex* vertexData = vertices)
            fixed (int* indexData = indices)
            fixed (byte* pixelData = pixels)
                return RmlUiNative.RmlUi_FontMesh_Add(_output, vertexData, vertices.Length, indexData, indices.Length,
                    texturePath, atlasKey, pixelData, width, height);
        }
    }

    /// <summary>A managed implementation of RmlUi's global font engine.</summary>
    public abstract class RmlFontEngine
    {
        private enum Operation { Initialize, Shutdown, LoadFile, LoadMemory, FindFace, Effects, Metrics, Measure, Generate, Version, Release }
        private static RmlUiNative.FontEngineCallback? _registeredCallback;

        public virtual void Initialize() { }
        public virtual void Shutdown() { }
        public virtual void ReleaseResources() { }
        public virtual bool LoadFace(string path, RmlFontFaceOptions options) => false;
        public virtual bool LoadFace(ReadOnlySpan<byte> bytes, RmlFontFaceOptions options) => false;
        public abstract nuint FindFace(string family, RmlFontStyle style, int weight, int size);
        public virtual nuint PrepareEffects(nuint face, RmlFontEffects effects) => 0;
        public abstract RmlFontMetrics GetMetrics(nuint face);
        public abstract int Measure(nuint face, string text, RmlTextShaping shaping, uint priorCharacter);
        public abstract int Generate(nuint face, nuint effects, string text, Vector2 position,
            RmlColourB premultipliedColour, float opacity, RmlTextShaping shaping, RmlFontMeshWriter output);
        public virtual int GetVersion(nuint face) => 0;

        internal static void SetEngine(RmlFontEngine? engine)
        {
            RmlUiNative.FontEngineCallback? callback = engine == null ? null : engine.Dispatch;
            if (!RmlUiNative.RmlUi_SetFontEngineCallback(callback))
                throw new InvalidOperationException("Set the font engine before initializing RmlUi or after shutdown.");
            _registeredCallback = callback;
        }

        private unsafe nuint Dispatch(in RmlFontRequest request)
        {
            try
            {
                switch ((Operation)request.Operation)
                {
                    case Operation.Initialize: Initialize(); break;
                    case Operation.Shutdown: Shutdown(); break;
                    case Operation.Release: ReleaseResources(); break;
                    case Operation.LoadFile:
                        return LoadFace(RmlUiNative.PtrToString(request.Path) ?? string.Empty, GetOptions(request)) ? 1u : 0u;
                    case Operation.LoadMemory:
                        return LoadFace(new ReadOnlySpan<byte>(request.Bytes, checked((int)request.Length)), GetOptions(request)) ? 1u : 0u;
                    case Operation.FindFace:
                        return FindFace(RmlUiNative.PtrToString(request.Family) ?? string.Empty,
                            (RmlFontStyle)request.Style, request.Weight, request.Size);
                    case Operation.Effects:
                        return PrepareEffects(request.Face, new RmlFontEffects(request.FontEffects, request.EffectCount));
                    case Operation.Metrics:
                        var metrics = GetMetrics(request.Face);
                        *(RmlNativeFontMetrics*)request.Output = new RmlNativeFontMetrics
                        {
                            Size = metrics.Size, Ascent = metrics.Ascent, Descent = metrics.Descent, LineSpacing = metrics.LineSpacing,
                            XHeight = metrics.XHeight, UnderlinePosition = metrics.UnderlinePosition,
                            UnderlineThickness = metrics.UnderlineThickness, HasEllipsis = metrics.HasEllipsis ? 1 : 0
                        };
                        break;
                    case Operation.Measure:
                        return unchecked((nuint)Measure(request.Face, GetText(request), GetShaping(request), request.PriorCharacter));
                    case Operation.Generate:
                        var color = new RmlColourB((byte)request.Rgba, (byte)(request.Rgba >> 8), (byte)(request.Rgba >> 16), (byte)(request.Rgba >> 24));
                        return unchecked((nuint)Generate(request.Face, request.Effects, GetText(request), new Vector2(request.X, request.Y),
                            color, request.Opacity, GetShaping(request), new RmlFontMeshWriter(request.Output)));
                    case Operation.Version: return unchecked((nuint)GetVersion(request.Face));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("RmlUi font engine callback failed: {0}", ex);
            }

            return 0;
        }

        private static RmlFontFaceOptions GetOptions(in RmlFontRequest request) => new(request.FaceIndex,
            RmlUiNative.PtrToString(request.Family), (RmlFontStyle)request.Style, request.Weight, request.Fallback != 0);

        private static RmlTextShaping GetShaping(in RmlFontRequest request) => new(RmlUiNative.PtrToString(request.Language) ?? string.Empty,
            (RmlTextDirection)request.Direction, (RmlFontKerning)request.Kerning, request.LetterSpacing);

        private static unsafe string GetText(in RmlFontRequest request) =>
            Encoding.UTF8.GetString(new ReadOnlySpan<byte>(request.Bytes, checked((int)request.Length)));
    }
}
