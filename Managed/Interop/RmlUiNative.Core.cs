using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Initialise();

        [LibraryImport(DllName)] public static partial void RmlUi_Shutdown();

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_GetVersion();

        [LibraryImport(DllName)]
        public static partial void RmlUi_ReleaseTextures();

        [LibraryImport(DllName)]
        public static partial void RmlUi_ReleaseCompiledGeometry();

        [LibraryImport(DllName)]
        public static partial void RmlUi_ReleaseFontResources();

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Log_Message(int logType, string message);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Log_ParseError(string filename, int lineNumber, string message);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_LoadFontFace(string filePath);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_LoadFontFaceWithOptions(string path, [MarshalAs(UnmanagedType.I1)] bool fallback,
            int weight, int faceIndex);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_LoadFontFaceFromMemoryWithOptions(IntPtr data, int size, string family,
            [MarshalAs(UnmanagedType.I1)] bool italic, int weight, [MarshalAs(UnmanagedType.I1)] bool fallback, int faceIndex);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_LoadFontFaceWithFamily(string path, string family, [MarshalAs(UnmanagedType.I1)] bool italic,
            int weight, [MarshalAs(UnmanagedType.I1)] bool fallback, int faceIndex);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_LoadFontFaceFromMemory(IntPtr data, int dataSize, string family, [MarshalAs(UnmanagedType.I1)] bool isFallback);

        // ─────────────────────────────────────────────────────────────────────
        // Debugger
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Debugger_Initialise(IntPtr context);

        [LibraryImport(DllName)] public static partial void RmlUi_Debugger_Shutdown();

        [LibraryImport(DllName)] public static partial void RmlUi_Debugger_SetContext(IntPtr context);
        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Debugger_TrySetContext(IntPtr context);
        [LibraryImport(DllName)] public static partial void RmlUi_Debugger_SetVisible([MarshalAs(UnmanagedType.I1)] bool visible);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Debugger_IsVisible();

        // ─────────────────────────────────────────────────────────────────────
        // Plugins
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] public static partial void RmlUi_Lottie_Initialise();
        [LibraryImport(DllName)] public static partial void RmlUi_SVG_Initialise();
        [LibraryImport(DllName)] public static partial void RmlUi_Lua_Initialise();
    }
}
