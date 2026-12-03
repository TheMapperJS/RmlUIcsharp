using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    // ─────────────────────────────────────────────────────────────────────────
    // Vertex layout matching Rml::Vertex
    // ─────────────────────────────────────────────────────────────────────────

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct RmlVertex
    {
        public float X, Y;
        public byte R, G, B, A;
        public float U, V;
    }

    public static unsafe partial class RmlUiNative
    {
        // ─────────────────────────────────────────────────────────────────────
        // Delegates – RenderInterface callbacks
        // ─────────────────────────────────────────────────────────────────────

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr CompileGeometryDelegate(IntPtr vertices, int numVertices, IntPtr indices, int numIndices);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void RenderGeometryDelegate(IntPtr geometry, float tx, float ty, IntPtr texture);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ReleaseGeometryDelegate(IntPtr geometry);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr LoadTextureDelegate(ref int width, ref int height, [MarshalAs(UnmanagedType.LPUTF8Str)] string source);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr GenerateTextureDelegate(IntPtr source, int width, int height);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ReleaseTextureDelegate(IntPtr texture);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void EnableScissorRegionDelegate([MarshalAs(UnmanagedType.I1)] bool enable);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void SetScissorRegionDelegate(int x, int y, int width, int height);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void SetTransformDelegate(IntPtr transformMatrix);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void EnableClipMaskDelegate([MarshalAs(UnmanagedType.I1)] bool enable);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void RenderToClipMaskDelegate(int operation, IntPtr geometry, float tx, float ty);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr PushLayerDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void PopLayerDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void CompositeLayersDelegate(IntPtr source, IntPtr dest, int blendMode);

        /// <summary>The filter handle array is borrowed for the duration of this callback.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void CompositeLayersWithFiltersDelegate(IntPtr source, IntPtr destination, int blendMode, IntPtr filters, int count);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr SaveLayerDelegate();

        /// <summary>Copy parameters with RmlCore.CopyRenderParameters before returning from this callback.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr CompileRenderEffectDelegate([MarshalAs(UnmanagedType.LPUTF8Str)] string name, IntPtr parameters);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ReleaseRenderEffectDelegate(IntPtr effect);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void RenderShaderDelegate(IntPtr shader, IntPtr geometry, float x, float y, IntPtr texture);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void RenderParameterCallback(IntPtr name, IntPtr value);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void RenderColorStopCallback(float position, uint unit, byte red, byte green, byte blue, byte alpha);

        [StructLayout(LayoutKind.Sequential)]
        public struct AdvancedRenderCallbacks
        {
            public CompositeLayersWithFiltersDelegate compositeLayers;
            public SaveLayerDelegate saveLayerAsTexture;
            public SaveLayerDelegate saveLayerAsMaskImage;
            public CompileRenderEffectDelegate compileFilter;
            public ReleaseRenderEffectDelegate releaseFilter;
            public CompileRenderEffectDelegate compileShader;
            public RenderShaderDelegate renderShader;
            public ReleaseRenderEffectDelegate releaseShader;
        }

        private static AdvancedRenderCallbacks _registeredAdvancedRenderCallbacks;

        [DllImport(DllName, EntryPoint = "RmlUi_SetAdvancedRenderCallbacks", CallingConvention = CallingConvention.Cdecl)]
        private static extern void RmlUi_SetAdvancedRenderCallbacksNative(in AdvancedRenderCallbacks callbacks);

        public static void RmlUi_SetAdvancedRenderCallbacks(AdvancedRenderCallbacks callbacks)
        {
            RmlUi_SetAdvancedRenderCallbacksNative(in callbacks);
            _registeredAdvancedRenderCallbacks = callbacks;
        }

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void RmlUi_RenderEffect_EnumerateParameters(IntPtr parameters, RenderParameterCallback callback);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void RmlUi_RenderEffect_EnumerateColorStops(IntPtr variant, RenderColorStopCallback callback);

        [StructLayout(LayoutKind.Sequential)]
        public struct RenderCallbacks
        {
            public CompileGeometryDelegate    compileGeometry;
            public RenderGeometryDelegate     renderGeometry;
            public ReleaseGeometryDelegate    releaseGeometry;
            public LoadTextureDelegate        loadTexture;
            public GenerateTextureDelegate    generateTexture;
            public ReleaseTextureDelegate     releaseTexture;
            public EnableScissorRegionDelegate enableScissor;
            public SetScissorRegionDelegate   setScissor;
            public SetTransformDelegate       setTransform;
            public EnableClipMaskDelegate     enableClipMask;
            public RenderToClipMaskDelegate   renderToClipMask;
            public PushLayerDelegate          pushLayer;
            public PopLayerDelegate           popLayer;
            public CompositeLayersDelegate    compositeLayers;
        }

        [DllImport(DllName, EntryPoint = "RmlUi_SetRenderCallbacks")]
        private static extern void RmlUi_SetRenderCallbacksNative(RenderCallbacks callbacks);

        private static RenderCallbacks _registeredRenderCallbacks;

        public static void RmlUi_SetRenderCallbacks(RenderCallbacks callbacks)
        {
            RmlUi_SetRenderCallbacksNative(callbacks);
            _registeredRenderCallbacks = callbacks;
        }
    }
}
