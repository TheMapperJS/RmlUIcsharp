using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct RmlTouch
    {
        public readonly nuint Id;
        public readonly float X;
        public readonly float Y;

        public RmlTouch(nuint id, float x, float y)
        {
            Id = id;
            X = x;
            Y = y;
        }
    }

    public static unsafe partial class RmlUiNative
    {
        // ─────────────────────────────────────────────────────────────────────
        // Context – Lifecycle & Dimensions
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_CreateContext(string name, int width, int height);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void TextInputCallback(IntPtr input, int notification);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_SetTextInputHandler(TextInputCallback? callback);

        [LibraryImport(DllName)]
        public static partial IntPtr RmlUi_GetTextInputHandler();

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_GetContextByName(string name);

        [LibraryImport(DllName)]
        public static partial IntPtr RmlUi_GetContextByIndex(int index);

        [LibraryImport(DllName)]
        public static partial int RmlUi_GetNumContexts();

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial ushort RmlUi_RegisterEventType(string type, [MarshalAs(UnmanagedType.I1)] bool interruptible,
            [MarshalAs(UnmanagedType.I1)] bool bubbles, RmlDefaultActionPhase defaultActionPhase);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void TextureSourceCallback(IntPtr source);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void PluginCallback(RmlPluginNotification notification, IntPtr subject, IntPtr detail);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr RmlUi_RegisterPlugin(RmlPluginEventClasses eventClasses, PluginCallback callback);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_UnregisterPlugin(IntPtr plugin);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void RmlUi_GetTextureSourceList(TextureSourceCallback callback);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_ReleaseTexture(string source);

        [LibraryImport(DllName)]
        public static partial void RmlUi_ReleaseRenderManagers();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr RmlUi_CreateContextWithTextInput([MarshalAs(UnmanagedType.LPUTF8Str)] string name,
            int width, int height, TextInputCallback callback);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_TextInputContext_GetBoundingBox(IntPtr input, out float x, out float y, out float width, out float height);

        [LibraryImport(DllName)]
        public static partial void RmlUi_TextInputContext_GetSelectionRange(IntPtr input, out int start, out int end);

        [LibraryImport(DllName)]
        public static partial void RmlUi_TextInputContext_SetSelectionRange(IntPtr input, int start, int end);

        [LibraryImport(DllName)]
        public static partial void RmlUi_TextInputContext_SetCursorPosition(IntPtr input, int position);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_TextInputContext_SetText(IntPtr input, string text, int start, int end);

        [LibraryImport(DllName)]
        public static partial void RmlUi_TextInputContext_SetCompositionRange(IntPtr input, int start, int end);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_TextInputContext_CommitComposition(IntPtr input, string text);

        [LibraryImport(DllName)] public static partial void RmlUi_DestroyContext(IntPtr context);

        [LibraryImport(DllName)] public static partial void RmlUi_Context_SetDimensions(IntPtr context, int width, int height);

        [LibraryImport(DllName)] public static partial void RmlUi_Context_GetDimensions(IntPtr context, out int width, out int height);

        [LibraryImport(DllName)] public static partial void  RmlUi_Context_SetDensityIndependentPixelRatio(IntPtr context, float dpRatio);

        [LibraryImport(DllName)] public static partial float RmlUi_Context_GetDensityIndependentPixelRatio(IntPtr context);

        [LibraryImport(DllName)] public static partial void RmlUi_Context_Update(IntPtr context);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Context_GetName(IntPtr context);

        [LibraryImport(DllName)]
        public static partial void RmlUi_Context_PullDocumentToFront(IntPtr context, IntPtr doc);

        [LibraryImport(DllName)]
        public static partial void RmlUi_Context_PushDocumentToBack(IntPtr context, IntPtr doc);

        [LibraryImport(DllName)]
        public static partial IntPtr RmlUi_Context_GetRenderManager(IntPtr context);

        [LibraryImport(DllName)]
        public static partial IntPtr RmlUi_Context_GetTextInputHandler(IntPtr context);

        [LibraryImport(DllName)]
        public static partial void RmlUi_Context_SetInstancer(IntPtr context, IntPtr instancer);

        [LibraryImport(DllName)] public static partial void RmlUi_Context_Render(IntPtr context);

        // ─────────────────────────────────────────────────────────────────────
        // Context – Document Management
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Context_CreateDocument(IntPtr context, string instancerName);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Context_LoadDocument(IntPtr context, string documentPath);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Context_LoadDocumentFromMemory(IntPtr context, string rml, string? sourceUrl);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Context_GetDocument(IntPtr context, string id);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Context_GetDocumentByIndex(IntPtr context, int index);

        [LibraryImport(DllName)] public static partial int    RmlUi_Context_GetNumDocuments(IntPtr context);
        [LibraryImport(DllName)] public static partial void   RmlUi_Context_UnloadDocument(IntPtr context, IntPtr document);
        [LibraryImport(DllName)] public static partial void   RmlUi_Context_UnloadAllDocuments(IntPtr context);
        [LibraryImport(DllName)] public static partial void   RmlUi_Context_UnfocusDocument(IntPtr context, IntPtr document);

        // ─────────────────────────────────────────────────────────────────────
        // Context – Focus / Hover / Root
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Context_GetHoverElement(IntPtr context);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Context_GetFocusElement(IntPtr context);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Context_GetRootElement(IntPtr context);

        // ─────────────────────────────────────────────────────────────────────
        // Context – Input
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Context_ProcessMouseMove(IntPtr context, int x, int y, int keyModifierState);
        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Context_ProcessMouseButtonDown(IntPtr context, int buttonIndex, int keyModifierState);
        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Context_ProcessMouseButtonUp(IntPtr context, int buttonIndex, int keyModifierState);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Context_ProcessMouseLeave(IntPtr context);

        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Context_ProcessMouseWheel(IntPtr context, float wheelDelta, int keyModifierState);
        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Context_ProcessKeyDown(IntPtr context, int keyIdentifier, int keyModifierState);
        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Context_ProcessKeyUp(IntPtr context, int keyIdentifier, int keyModifierState);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Context_ProcessTextInput(IntPtr context, string text);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Context_ProcessTouchMove(IntPtr context, int touchId, float x, float y, int keyModifierState);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Context_ProcessTouchStart(IntPtr context, int touchId, float x, float y, int keyModifierState);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Context_ProcessTouchEnd(IntPtr context, int touchId, float x, float y, int keyModifierState);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Context_ProcessTouchCancel(IntPtr context);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static unsafe partial bool RmlUi_Context_ProcessTouchMoveBatch(IntPtr context, RmlTouch* touches, int count, int modifiers);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static unsafe partial bool RmlUi_Context_ProcessTouchStartBatch(IntPtr context, RmlTouch* touches, int count, int modifiers);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static unsafe partial bool RmlUi_Context_ProcessTouchEndBatch(IntPtr context, RmlTouch* touches, int count, int modifiers);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static unsafe partial bool RmlUi_Context_ProcessTouchCancelBatch(IntPtr context, RmlTouch* touches, int count);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Context_IsMouseInteracting(IntPtr context);

        [LibraryImport(DllName)] public static partial void RmlUi_Context_EnableMouseCursor(IntPtr context, [MarshalAs(UnmanagedType.I1)] bool enable);

        // ─────────────────────────────────────────────────────────────────────
        // Context – Themes
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Context_ActivateTheme(IntPtr context, string themeName, [MarshalAs(UnmanagedType.I1)] bool activate);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Context_IsThemeActive(IntPtr context, string themeName);

        // ─────────────────────────────────────────────────────────────────────
        // Context – Element at point
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Context_GetElementAtPoint(IntPtr context, float x, float y);

        // ─────────────────────────────────────────────────────────────────────
        // Context – Update Timing & Configuration
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] public static partial void   RmlUi_Context_RequestNextUpdate(IntPtr context, double delay);
        [LibraryImport(DllName)] public static partial double RmlUi_Context_GetNextUpdateDelay(IntPtr context);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Context_SetDocumentsBaseTag(IntPtr context, string tag);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Context_GetDocumentsBaseTag(IntPtr context);

        [LibraryImport(DllName)]
        public static partial void RmlUi_Context_SetDefaultScrollBehavior(IntPtr context, int scrollBehavior, float speedFactor);

        [LibraryImport(DllName)] public static partial int RmlUi_Context_GetNumDataModels(IntPtr context);

        [LibraryImport(DllName)] public static unsafe partial void RmlUi_Context_GetDataModels(IntPtr context, IntPtr* out_names, IntPtr* out_constructors, int maxCount);
    }
}
