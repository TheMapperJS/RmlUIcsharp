using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        // ─────────────────────────────────────────────────────────────────────
        // Document
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] public static partial void RmlUi_Document_Show(IntPtr document, int modalFlag, int focusFlag, int scrollFlag);
        [LibraryImport(DllName)] public static partial void RmlUi_Document_Hide(IntPtr document);
        [LibraryImport(DllName)] public static partial void RmlUi_Document_Close(IntPtr document);

        [LibraryImport(DllName)]
        public static partial IntPtr RmlUi_Document_GetContext(IntPtr document);

        [LibraryImport(DllName)]
        public static partial void RmlUi_Document_ProcessHeader(IntPtr document, IntPtr header);

        [LibraryImport(DllName)]
        public static partial IntPtr RmlUi_Document_GetStyleSheet(IntPtr document);

        [LibraryImport(DllName)]
        public static partial IntPtr RmlUi_Document_GetStyleSheetContainer(IntPtr document);

        [LibraryImport(DllName)]
        public static partial void RmlUi_Document_SetStyleSheetContainer(IntPtr document, IntPtr style_sheet);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Document_LoadInlineScript(IntPtr document, string content, string source_path, int source_line);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Document_LoadExternalScript(IntPtr document, string source_path);

        [LibraryImport(DllName)] public static partial void RmlUi_Document_PullToFront(IntPtr document);
        [LibraryImport(DllName)] public static partial void RmlUi_Document_PushToBack(IntPtr document);
        [LibraryImport(DllName)] public static partial void RmlUi_Document_UpdateDocument(IntPtr document);

        [LibraryImport(DllName)] public static partial void RmlUi_Document_ReloadStyleSheet(IntPtr document);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Document_FindNextTabElement(IntPtr document, IntPtr currentElement, [MarshalAs(UnmanagedType.I1)] bool forward, [MarshalAs(UnmanagedType.I1)] bool wrapAround);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Document_IsModal(IntPtr document);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Document_GetTitle(IntPtr document);
        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Document_SetTitle(IntPtr document, string title);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Document_GetSourceURL(IntPtr document);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Document_CreateElement(IntPtr document, string tag);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Document_CreateTextNode(IntPtr document, string text);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Document_GetElementById(IntPtr document, string id);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Document_QuerySelector(IntPtr document, string selector);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial void RmlUi_Document_QuerySelectorAll(IntPtr document, string selector, ElementEnumCallback cb, IntPtr userData);
        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial void RmlUi_Document_GetElementsByTagName(IntPtr document, string tag, ElementEnumCallback cb, IntPtr userData);
        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial void RmlUi_Document_GetElementsByClassName(IntPtr document, string className, ElementEnumCallback cb, IntPtr userData);
    }
}
