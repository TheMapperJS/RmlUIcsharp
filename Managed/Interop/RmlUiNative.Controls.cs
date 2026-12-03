using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        // ─────────────────────────────────────────────────────────────────────
        // Form Controls
        // ─────────────────────────────────────────────────────────────────────

        // ElementFormControl

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_ElementFormControl_GetName(IntPtr element);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_ElementFormControl_SetName(IntPtr element, string name);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_ElementFormControl_IsDisabled(IntPtr element);

        [LibraryImport(DllName)]
        public static partial void RmlUi_ElementFormControl_SetDisabled(IntPtr element, [MarshalAs(UnmanagedType.I1)] bool disable);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr RmlUi_ElementFormControl_GetValue(IntPtr element);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial void RmlUi_ElementFormControl_SetValue(IntPtr element, string value);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_ElementFormControl_IsSubmitted(IntPtr element);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_ElementInput_GetValue(IntPtr element);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_ElementInput_SetValue(IntPtr element, string value);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_ElementInput_IsChecked(IntPtr element);

        [LibraryImport(DllName)]
        public static partial void RmlUi_ElementInput_SetChecked(IntPtr element, [MarshalAs(UnmanagedType.I1)] bool checkedValue);

        [LibraryImport(DllName)] public static partial void RmlUi_ElementInput_Select(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementInput_SetSelectionRange(IntPtr element, int selectionStart, int selectionEnd);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementInput_SetCompositionRange(IntPtr element, int rangeStart, int rangeEnd);

        [LibraryImport(DllName)]
        public static partial void RmlUi_ElementInput_GetSelection(IntPtr element, out int selectionStart, out int selectionEnd, out IntPtr selectedText);

        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_ElementInput_IsSubmitted(IntPtr element);

        [LibraryImport(DllName)] public static partial int RmlUi_ElementSelect_GetNumOptions(IntPtr element);
        [LibraryImport(DllName)] public static partial IntPtr RmlUi_ElementSelect_GetOption(IntPtr element, int index);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementSelect_Remove(IntPtr element, int index);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementSelect_RemoveAll(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementSelect_ShowSelectBox(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementSelect_HideSelectBox(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementSelect_CancelSelectBox(IntPtr element);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_ElementSelect_IsSelectBoxVisible(IntPtr element);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_ElementText_GetText(IntPtr element);
        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_ElementText_SetText(IntPtr element, string text);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementText_ClearLines(IntPtr element);

        [LibraryImport(DllName)] public static partial void RmlUi_ElementText_SuppressAutoLayout(IntPtr element);

        [LibraryImport(DllName)] public static partial int RmlUi_ElementSelect_GetSelection(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementSelect_SetSelection(IntPtr element, int selection);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr RmlUi_ElementSelect_GetValue(IntPtr element);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial void RmlUi_ElementSelect_SetValue(IntPtr element, string value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial int RmlUi_ElementSelect_Add(IntPtr element, string rml, string value, int before, [MarshalAs(UnmanagedType.I1)] bool selectable);
        [LibraryImport(DllName)] public static partial int RmlUi_ElementSelect_AddElement(IntPtr element, IntPtr option_element, int before);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_ElementForm_Submit(IntPtr element, string name, string submitValue);

        [LibraryImport(DllName)] public static partial void RmlUi_ElementTabSet_SetNumTabs(IntPtr element, int numTabs);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementTabSet_SetActiveTab(IntPtr element, int tabIndex);
        [LibraryImport(DllName)] public static partial int  RmlUi_ElementTabSet_GetActiveTab(IntPtr element);
        [LibraryImport(DllName)] public static partial int  RmlUi_ElementTabSet_GetNumTabs(IntPtr element);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_ElementTabSet_SetTab(IntPtr element, int tabIndex, string rml);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_ElementTabSet_SetPanel(IntPtr element, int tabIndex, string rml);

        [LibraryImport(DllName)] public static partial void RmlUi_ElementTabSet_RemoveTab(IntPtr element, int tabIndex);

        // TextArea

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_ElementTextArea_GetValue(IntPtr element);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_ElementTextArea_SetValue(IntPtr element, string value);

        [LibraryImport(DllName)] public static partial int RmlUi_ElementTextArea_GetNumColumns(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementTextArea_SetNumColumns(IntPtr element, int numColumns);

        [LibraryImport(DllName)] public static partial int RmlUi_ElementTextArea_GetNumRows(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementTextArea_SetNumRows(IntPtr element, int numRows);

        [LibraryImport(DllName)] public static partial int RmlUi_ElementTextArea_GetMaxLength(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementTextArea_SetMaxLength(IntPtr element, int maxLength);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_ElementTextArea_GetWordWrap(IntPtr element);

        [LibraryImport(DllName)]
        public static partial void RmlUi_ElementTextArea_SetWordWrap(IntPtr element, [MarshalAs(UnmanagedType.I1)] bool wordWrap);

        [LibraryImport(DllName)] public static partial void RmlUi_ElementTextArea_Select(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementTextArea_SetSelectionRange(IntPtr element, int selectionStart, int selectionEnd);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementTextArea_SetCompositionRange(IntPtr element, int rangeStart, int rangeEnd);

        [LibraryImport(DllName)]
        public static partial void RmlUi_ElementTextArea_GetSelection(IntPtr element, out int selectionStart, out int selectionEnd, out IntPtr selectedText);

        // Progress

        [LibraryImport(DllName)] public static partial float RmlUi_ElementProgress_GetValue(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementProgress_SetValue(IntPtr element, float value);

        [LibraryImport(DllName)] public static partial float RmlUi_ElementProgress_GetMax(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_ElementProgress_SetMax(IntPtr element, float maxValue);

        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_ElementProgress_GetIntrinsicDimensions(IntPtr element, out float dim_x, out float dim_y, out float ratio);

        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_ElementTextArea_GetIntrinsicDimensions(IntPtr element, out float dim_x, out float dim_y, out float ratio);

        [LibraryImport(DllName)] public static partial void RmlUi_ElementTabSet_ProcessDefaultAction(IntPtr element, IntPtr eventPtr);

        [LibraryImport(DllName)] public static partial void RmlUi_ElementText_AddLine(IntPtr element, float x, float y, [MarshalAs(UnmanagedType.LPUTF8Str)] string line);

        [LibraryImport(DllName)] public static partial int RmlUi_ElementText_GetNumLines(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_ElementText_GetLine(IntPtr element, int index, out float x, out float y, out int width);

        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_ElementText_GenerateLine(IntPtr element, out IntPtr out_line, out int line_length, out float line_width, int line_begin, float maximum_line_width, float right_spacing_width, [MarshalAs(UnmanagedType.I1)] bool trim_whitespace_prefix, [MarshalAs(UnmanagedType.I1)] bool decode_escape_characters, [MarshalAs(UnmanagedType.I1)] bool allow_empty);
    }
}
