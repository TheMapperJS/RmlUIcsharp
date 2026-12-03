using System;

namespace RmlUiSharp
{
    public abstract class RmlElementFormControl : RmlElement
    {
        internal RmlElementFormControl(RmlDocument document, IntPtr handle) : base(document, handle) { }

        public virtual string Value
        {
            get => RmlUiNative.PtrToString(RmlUiNative.RmlUi_ElementFormControl_GetValue(ValidatedHandle)) ?? string.Empty;
            set => RmlUiNative.RmlUi_ElementFormControl_SetValue(ValidatedHandle, value ?? string.Empty);
        }
        public string Name
        {
            get => RmlUiNative.PtrToString(RmlUiNative.RmlUi_ElementFormControl_GetName(ValidatedHandle)) ?? string.Empty;
            set => RmlUiNative.RmlUi_ElementFormControl_SetName(ValidatedHandle, value ?? string.Empty);
        }

        public bool IsDisabled
        {
            get => RmlUiNative.RmlUi_ElementFormControl_IsDisabled(ValidatedHandle);
            set => RmlUiNative.RmlUi_ElementFormControl_SetDisabled(ValidatedHandle, value);
        }

        public virtual bool IsSubmitted => RmlUiNative.RmlUi_ElementFormControl_IsSubmitted(ValidatedHandle);
    }

    public class RmlElementInput : RmlElementFormControl
    {
        internal RmlElementInput(RmlDocument document, IntPtr handle) : base(document, handle) { }

        public override string Value
        {
            get => RmlUiNative.PtrToString(RmlUiNative.RmlUi_ElementInput_GetValue(ValidatedHandle)) ?? string.Empty;
            set => RmlUiNative.RmlUi_ElementInput_SetValue(ValidatedHandle, value ?? string.Empty);
        }

        public override bool IsSubmitted => RmlUiNative.RmlUi_ElementInput_IsSubmitted(ValidatedHandle);
        public bool IsChecked
        {
            get => RmlUiNative.RmlUi_ElementInput_IsChecked(ValidatedHandle);
            set => RmlUiNative.RmlUi_ElementInput_SetChecked(ValidatedHandle, value);
        }

        public void Select() => RmlUiNative.RmlUi_ElementInput_Select(ValidatedHandle);

        public void SetSelectionRange(int selectionStart, int selectionEnd) =>
            RmlUiNative.RmlUi_ElementInput_SetSelectionRange(ValidatedHandle, selectionStart, selectionEnd);
        public void SetCompositionRange(int rangeStart, int rangeEnd) =>
            RmlUiNative.RmlUi_ElementInput_SetCompositionRange(ValidatedHandle, rangeStart, rangeEnd);

        public void GetSelection(out int selectionStart, out int selectionEnd, out string selectedText)
        {
            RmlUiNative.RmlUi_ElementInput_GetSelection(ValidatedHandle, out selectionStart, out selectionEnd, out IntPtr selectedTextPtr);
            selectedText = RmlUiNative.PtrToString(selectedTextPtr) ?? string.Empty;
        }
    }

    public class RmlElementSelect : RmlElementFormControl
    {
        internal RmlElementSelect(RmlDocument document, IntPtr handle) : base(document, handle) { }

        public override string Value
        {
            get => RmlUiNative.PtrToString(RmlUiNative.RmlUi_ElementSelect_GetValue(ValidatedHandle)) ?? string.Empty;
            set => RmlUiNative.RmlUi_ElementSelect_SetValue(ValidatedHandle, value ?? string.Empty);
        }
        public int Selection
        {
            get => RmlUiNative.RmlUi_ElementSelect_GetSelection(ValidatedHandle);
            set => RmlUiNative.RmlUi_ElementSelect_SetSelection(ValidatedHandle, value);
        }

        public int Add(string rml, string value, int before = -1, bool selectable = true)
        {
            return RmlUiNative.RmlUi_ElementSelect_Add(ValidatedHandle, rml ?? string.Empty, value ?? string.Empty, before, selectable);
        }

        public int AddElement(RmlElement element, int before = -1)
        {
            return RmlUiNative.RmlUi_ElementSelect_AddElement(ValidatedHandle, element.Handle, before);
        }


        public int NumOptions => RmlUiNative.RmlUi_ElementSelect_GetNumOptions(ValidatedHandle);

        public RmlElement? GetOption(int index)
        {
            IntPtr optHandle = RmlUiNative.RmlUi_ElementSelect_GetOption(ValidatedHandle, index);
            return RequireDocument().Wrap(optHandle);
        }

        public void Remove(int index)
        {
            IntPtr optHandle = RmlUiNative.RmlUi_ElementSelect_GetOption(ValidatedHandle, index);
            if (optHandle != IntPtr.Zero)
            {
                RequireDocument().Registry.InvalidateDescendantsOf(optHandle);
                if (RequireDocument().Registry.TryGetByHandle(optHandle, out var optElement) && optElement != null)
                {
                    RequireDocument().Registry.Unregister(optElement);
                    optElement.Invalidate();
                }
            }
            RmlUiNative.RmlUi_ElementSelect_Remove(ValidatedHandle, index);
        }

        public void RemoveAll()
        {
            RequireDocument().Registry.InvalidateDescendantsOf(ValidatedHandle);
            RmlUiNative.RmlUi_ElementSelect_RemoveAll(ValidatedHandle);
        }

        public void ShowSelectBox() => RmlUiNative.RmlUi_ElementSelect_ShowSelectBox(ValidatedHandle);

        public void HideSelectBox() => RmlUiNative.RmlUi_ElementSelect_HideSelectBox(ValidatedHandle);
        public void CancelSelectBox() => RmlUiNative.RmlUi_ElementSelect_CancelSelectBox(ValidatedHandle);

        public bool IsSelectBoxVisible => RmlUiNative.RmlUi_ElementSelect_IsSelectBoxVisible(ValidatedHandle);
    }

    public class RmlElementTabSet : RmlElement
    {
        internal RmlElementTabSet(RmlDocument document, IntPtr handle) : base(document, handle) { }

        public int ActiveTab
        {
            get => RmlUiNative.RmlUi_ElementTabSet_GetActiveTab(ValidatedHandle);
            set => RmlUiNative.RmlUi_ElementTabSet_SetActiveTab(ValidatedHandle, value);
        }

        public int NumTabs => RmlUiNative.RmlUi_ElementTabSet_GetNumTabs(ValidatedHandle);

        public void SetNumTabs(int numTabs) => RmlUiNative.RmlUi_ElementTabSet_SetNumTabs(ValidatedHandle, numTabs);

        public void SetTab(int tabIndex, string rml) =>
            RmlUiNative.RmlUi_ElementTabSet_SetTab(ValidatedHandle, tabIndex, rml ?? string.Empty);

        public void SetPanel(int tabIndex, string rml) =>
            RmlUiNative.RmlUi_ElementTabSet_SetPanel(ValidatedHandle, tabIndex, rml ?? string.Empty);

        public void RemoveTab(int tabIndex)
        {
            RequireDocument().Registry.InvalidateDescendantsOf(ValidatedHandle);
            RmlUiNative.RmlUi_ElementTabSet_RemoveTab(ValidatedHandle, tabIndex);
        }

        public override void ProcessDefaultAction(RmlEvent @event)
        {
            RmlUiNative.RmlUi_ElementTabSet_ProcessDefaultAction(ValidatedHandle, @event.Handle);
        }
    }

    public class RmlElementForm : RmlElement
    {
        internal RmlElementForm(RmlDocument document, IntPtr handle) : base(document, handle) { }

        public void Submit(string name = "", string submitValue = "")
        {
            RmlUiNative.RmlUi_ElementForm_Submit(ValidatedHandle, name ?? string.Empty, submitValue ?? string.Empty);
        }
    }

    public class RmlElementTextArea : RmlElementFormControl
    {
        internal RmlElementTextArea(RmlDocument document, IntPtr handle) : base(document, handle) { }

        public override string Value
        {
            get => RmlUiNative.PtrToString(RmlUiNative.RmlUi_ElementTextArea_GetValue(ValidatedHandle)) ?? string.Empty;
            set => RmlUiNative.RmlUi_ElementTextArea_SetValue(ValidatedHandle, value ?? string.Empty);
        }

        public int NumColumns
        {
            get => RmlUiNative.RmlUi_ElementTextArea_GetNumColumns(ValidatedHandle);
            set => RmlUiNative.RmlUi_ElementTextArea_SetNumColumns(ValidatedHandle, value);
        }

        public int NumRows
        {
            get => RmlUiNative.RmlUi_ElementTextArea_GetNumRows(ValidatedHandle);
            set => RmlUiNative.RmlUi_ElementTextArea_SetNumRows(ValidatedHandle, value);
        }

        public int MaxLength
        {
            get => RmlUiNative.RmlUi_ElementTextArea_GetMaxLength(ValidatedHandle);
            set => RmlUiNative.RmlUi_ElementTextArea_SetMaxLength(ValidatedHandle, value);
        }

        public bool WordWrap
        {
            get => RmlUiNative.RmlUi_ElementTextArea_GetWordWrap(ValidatedHandle);
            set => RmlUiNative.RmlUi_ElementTextArea_SetWordWrap(ValidatedHandle, value);
        }

        public void Select() => RmlUiNative.RmlUi_ElementTextArea_Select(ValidatedHandle);

        public void SetSelectionRange(int selectionStart, int selectionEnd) =>
            RmlUiNative.RmlUi_ElementTextArea_SetSelectionRange(ValidatedHandle, selectionStart, selectionEnd);
        public void SetCompositionRange(int rangeStart, int rangeEnd) =>
            RmlUiNative.RmlUi_ElementTextArea_SetCompositionRange(ValidatedHandle, rangeStart, rangeEnd);

        public void GetSelection(out int selectionStart, out int selectionEnd, out string selectedText)
        {
            RmlUiNative.RmlUi_ElementTextArea_GetSelection(ValidatedHandle, out selectionStart, out selectionEnd, out IntPtr selectedTextPtr);
            selectedText = RmlUiNative.PtrToString(selectedTextPtr) ?? string.Empty;
        }

        public override bool GetIntrinsicDimensions(out float dim_x, out float dim_y, out float ratio)
        {
            return RmlUiNative.RmlUi_ElementTextArea_GetIntrinsicDimensions(ValidatedHandle, out dim_x, out dim_y, out ratio);
        }
    }

    public class RmlElementProgress : RmlElement
    {
        internal RmlElementProgress(RmlDocument document, IntPtr handle) : base(document, handle) { }

        public float Value
        {
            get => RmlUiNative.RmlUi_ElementProgress_GetValue(ValidatedHandle);
            set => RmlUiNative.RmlUi_ElementProgress_SetValue(ValidatedHandle, value);
        }

        public float Max
        {
            get => RmlUiNative.RmlUi_ElementProgress_GetMax(ValidatedHandle);
            set => RmlUiNative.RmlUi_ElementProgress_SetMax(ValidatedHandle, value);
        }

        public override bool GetIntrinsicDimensions(out float dim_x, out float dim_y, out float ratio)
        {
            return RmlUiNative.RmlUi_ElementProgress_GetIntrinsicDimensions(ValidatedHandle, out dim_x, out dim_y, out ratio);
        }
    }

    public class RmlElementText : RmlElement
    {
        internal RmlElementText(RmlDocument document, IntPtr handle) : base(document, handle) { }

        public void ClearLines() { RmlUiNative.RmlUi_ElementText_ClearLines(ValidatedHandle); }
        public void SuppressAutoLayout() { RmlUiNative.RmlUi_ElementText_SuppressAutoLayout(ValidatedHandle); }
        public string Text
        {
            get => RmlUiNative.PtrToString(RmlUiNative.RmlUi_ElementText_GetText(ValidatedHandle)) ?? string.Empty;
            set => RmlUiNative.RmlUi_ElementText_SetText(ValidatedHandle, value ?? string.Empty);
        }
        public void AddLine(float x, float y, string line) => RmlUiNative.RmlUi_ElementText_AddLine(ValidatedHandle, x, y, line);

        /// <summary>Copies the currently generated lines, including their pixel positions and widths.</summary>
        public (string Text, System.Numerics.Vector2 Position, int Width)[] GetLines()
        {
            EnsureValid();
            var lines = new (string, System.Numerics.Vector2, int)[RmlUiNative.RmlUi_ElementText_GetNumLines(ValidatedHandle)];
            for (int i = 0; i < lines.Length; i++)
            {
                IntPtr text = RmlUiNative.RmlUi_ElementText_GetLine(ValidatedHandle, i, out float x, out float y, out int width);
                lines[i] = (RmlUiNative.PtrToString(text) ?? string.Empty, new System.Numerics.Vector2(x, y), width);
            }

            return lines;
        }

        public bool GenerateLine(out string? line, out int lineLength, out float lineWidth, int lineBegin, float maximumLineWidth, float rightSpacingWidth, bool trimWhitespacePrefix, bool decodeEscapeCharacters, bool allowEmpty) {
            bool res = RmlUiNative.RmlUi_ElementText_GenerateLine(ValidatedHandle, out IntPtr ptr, out lineLength, out lineWidth, lineBegin, maximumLineWidth, rightSpacingWidth, trimWhitespacePrefix, decodeEscapeCharacters, allowEmpty);
            line = ptr != IntPtr.Zero ? System.Runtime.InteropServices.Marshal.PtrToStringUTF8(ptr) : null;
            return res;
        }

    }

    public class RmlElementLottie : RmlElement
    {
        internal RmlElementLottie(RmlDocument document, IntPtr handle) : base(document, handle) { }

        public static void Initialise() => RmlUiNative.RmlUi_Lottie_Initialise();
    }

    public class RmlElementSVG : RmlElement
    {
        internal RmlElementSVG(RmlDocument document, IntPtr handle) : base(document, handle) { }

        public static void Initialise() => RmlUiNative.RmlUi_SVG_Initialise();
    }
}
