using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Raylib_cs;

namespace RmlUiSharp.Samples.RaylibSample
{
    /// <summary>
    /// Bridges RmlUi's flat RenderCallbacks (RmlUiNative.RenderCallbacks) to raylib-cs,
    /// drawing compiled geometry via raylib's low-level immediate-mode API (Rlgl).
    ///
    /// Scope note (PoC): 2D transforms, clip masks, and layered compositing are stubbed
    /// out below (RmlUi requests them via SetTransform/EnableClipMask/PushLayer, but this
    /// sample ignores them) since most RML UIs don't need them. Fill these in if your UI
    /// uses CSS transforms, masking, or blend-mode layers.
    /// </summary>
    public unsafe class RaylibRenderInterface
    {
        // rlgl.h draw-mode constant; raylib-cs versions expose this differently
        // (an int constant vs. an enum) so it's inlined here rather than referenced.
        private const int RL_TRIANGLES = 0x0004;

        private sealed class CompiledGeometry
        {
            public RmlVertex[] Vertices = Array.Empty<RmlVertex>();
            public int[] Indices = Array.Empty<int>();
        }

        private readonly Dictionary<IntPtr, CompiledGeometry> _geometries = new();
        private readonly Dictionary<IntPtr, Texture2D> _textures = new();
        private IntPtr _nextGeometryHandle = new(1);
        private IntPtr _nextTextureHandle = new(1);
        private bool _scissorEnabled;

        // Root delegates in fields to prevent them from being garbage collected
        private readonly RmlUiNative.CompileGeometryDelegate _compileGeometryDelegate;
        private readonly RmlUiNative.RenderGeometryDelegate _renderGeometryDelegate;
        private readonly RmlUiNative.ReleaseGeometryDelegate _releaseGeometryDelegate;
        private readonly RmlUiNative.LoadTextureDelegate _loadTextureDelegate;
        private readonly RmlUiNative.GenerateTextureDelegate _generateTextureDelegate;
        private readonly RmlUiNative.ReleaseTextureDelegate _releaseTextureDelegate;
        private readonly RmlUiNative.EnableScissorRegionDelegate _enableScissorRegionDelegate;
        private readonly RmlUiNative.SetScissorRegionDelegate _setScissorRegionDelegate;
        private readonly RmlUiNative.SetTransformDelegate _setTransformDelegate;
        private readonly RmlUiNative.EnableClipMaskDelegate _enableClipMaskDelegate;
        private readonly RmlUiNative.RenderToClipMaskDelegate _renderToClipMaskDelegate;
        private readonly RmlUiNative.PushLayerDelegate _pushLayerDelegate;
        private readonly RmlUiNative.PopLayerDelegate _popLayerDelegate;
        private readonly RmlUiNative.CompositeLayersDelegate _compositeLayersDelegate;

        public RaylibRenderInterface()
        {
            _compileGeometryDelegate = CompileGeometry;
            _renderGeometryDelegate = RenderGeometry;
            _releaseGeometryDelegate = ReleaseGeometry;
            _loadTextureDelegate = LoadTexture;
            _generateTextureDelegate = GenerateTexture;
            _releaseTextureDelegate = ReleaseTexture;
            _enableScissorRegionDelegate = EnableScissorRegion;
            _setScissorRegionDelegate = SetScissorRegion;
            _setTransformDelegate = SetTransform;
            _enableClipMaskDelegate = EnableClipMask;
            _renderToClipMaskDelegate = RenderToClipMask;
            _pushLayerDelegate = PushLayer;
            _popLayerDelegate = PopLayer;
            _compositeLayersDelegate = CompositeLayers;
        }

        public RmlUiNative.RenderCallbacks CreateCallbacks() => new()
        {
            compileGeometry = _compileGeometryDelegate,
            renderGeometry = _renderGeometryDelegate,
            releaseGeometry = _releaseGeometryDelegate,
            loadTexture = _loadTextureDelegate,
            generateTexture = _generateTextureDelegate,
            releaseTexture = _releaseTextureDelegate,
            enableScissor = _enableScissorRegionDelegate,
            setScissor = _setScissorRegionDelegate,
            setTransform = _setTransformDelegate,
            enableClipMask = _enableClipMaskDelegate,
            renderToClipMask = _renderToClipMaskDelegate,
            pushLayer = _pushLayerDelegate,
            popLayer = _popLayerDelegate,
            compositeLayers = _compositeLayersDelegate,
        };

        private IntPtr CompileGeometry(IntPtr vertices, int numVertices, IntPtr indices, int numIndices)
        {
            try
            {
                var verts = new RmlVertex[numVertices];
                if (numVertices > 0)
                {
                    new ReadOnlySpan<RmlVertex>((void*)vertices, numVertices).CopyTo(verts);
                }

                var idx = new int[numIndices];
                if (numIndices > 0)
                {
                    new ReadOnlySpan<int>((void*)indices, numIndices).CopyTo(idx);
                }

                var handle = _nextGeometryHandle;
                _nextGeometryHandle += 1;
                _geometries[handle] = new CompiledGeometry { Vertices = verts, Indices = idx };
                return handle;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RaylibRenderInterface] Exception in CompileGeometry: {ex.Message}");
                return IntPtr.Zero;
            }
        }

        private void RenderGeometry(IntPtr geometry, float tx, float ty, IntPtr texture)
        {
            try
            {
                if (!_geometries.TryGetValue(geometry, out var g)) return;

                Texture2D tex = default;
                bool hasTexture = texture != IntPtr.Zero && _textures.TryGetValue(texture, out tex);
                // rlgl can start a new draw when either the mode or the texture changes.
                // Start from an empty batch so both apply to the same triangle draw.
                Rlgl.DrawRenderBatchActive();
                Rlgl.Begin(RL_TRIANGLES);
                Rlgl.SetTexture(hasTexture ? tex.Id : Rlgl.GetTextureIdDefault());
                var indices = g.Indices;
                var vertices = g.Vertices;
                for (int i = 0; i < indices.Length; i++)
                {
                    var v = vertices[indices[i]];
                    Rlgl.Color4ub(v.R, v.G, v.B, v.A);
                    if (hasTexture) Rlgl.TexCoord2f(v.U, v.V);
                    Rlgl.Vertex2f(v.X + tx, v.Y + ty);
                }
                Rlgl.End();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RaylibRenderInterface] Exception in RenderGeometry: {ex.Message}");
            }
        }

        private void ReleaseGeometry(IntPtr geometry)
        {
            try { _geometries.Remove(geometry); }
            catch (Exception ex) { Console.WriteLine($"[RaylibRenderInterface] Exception in ReleaseGeometry: {ex.Message}"); }
        }

        private IntPtr LoadTexture(ref int width, ref int height, string source)
        {
            try
            {
                var image = Raylib.LoadImage(source);
                if (image.Data == null) return IntPtr.Zero;

                Texture2D tex;
                try
                {
                    Raylib.ImageAlphaPremultiply(ref image);
                    tex = Raylib.LoadTextureFromImage(image);
                }
                finally
                {
                    Raylib.UnloadImage(image);
                }

                if (tex.Id == 0) return IntPtr.Zero;
                width = tex.Width;
                height = tex.Height;

                var handle = _nextTextureHandle;
                _nextTextureHandle += 1;
                _textures[handle] = tex;
                return handle;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RaylibRenderInterface] Exception in LoadTexture ({source}): {ex.Message}");
                return IntPtr.Zero;
            }
        }

        private IntPtr GenerateTexture(IntPtr source, int width, int height)
        {
            try
            {
                var image = new Image
                {
                    Data = (void*)source,
                    Width = width,
                    Height = height,
                    Mipmaps = 1,
                    Format = PixelFormat.UncompressedR8G8B8A8,
                };

                var tex = Raylib.LoadTextureFromImage(image);

                var handle = _nextTextureHandle;
                _nextTextureHandle += 1;
                _textures[handle] = tex;
                return handle;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RaylibRenderInterface] Exception in GenerateTexture: {ex.Message}");
                return IntPtr.Zero;
            }
        }

        private void ReleaseTexture(IntPtr texture)
        {
            try
            {
                if (_textures.Remove(texture, out var tex))
                    Raylib.UnloadTexture(tex);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RaylibRenderInterface] Exception in ReleaseTexture: {ex.Message}");
            }
        }

        private void EnableScissorRegion(bool enable)
        {
            try
            {
                _scissorEnabled = enable;
                if (!enable) Raylib.EndScissorMode();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RaylibRenderInterface] Exception in EnableScissorRegion: {ex.Message}");
            }
        }

        private void SetScissorRegion(int x, int y, int width, int height)
        {
            try
            {
                if (_scissorEnabled) Raylib.BeginScissorMode(x, y, width, height);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RaylibRenderInterface] Exception in SetScissorRegion: {ex.Message}");
            }
        }

        private void SetTransform(IntPtr transformMatrix) { }
        private void EnableClipMask(bool enable) { }
        private void RenderToClipMask(int operation, IntPtr geometry, float tx, float ty) { }
        private IntPtr PushLayer() => IntPtr.Zero;
        private void PopLayer() { }
        private void CompositeLayers(IntPtr source, IntPtr dest, int blendMode) { }

        /// <summary>Releases every raylib texture still tracked. Call on shutdown.</summary>
        public void UnloadAll()
        {
            foreach (var tex in _textures.Values)
                Raylib.UnloadTexture(tex);
            _textures.Clear();
            _geometries.Clear();
        }
    }
}
