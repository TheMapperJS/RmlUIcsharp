using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        // ─────────────────────────────────────────────────────────────────────
        // Delegates – Element enumeration callback
        // ─────────────────────────────────────────────────────────────────────

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ElementEnumCallback(IntPtr element, IntPtr userData);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void AttributeEnumCallback(IntPtr namePtr, IntPtr valPtr, IntPtr userData);

        // ─────────────────────────────────────────────────────────────────────
        // Element – Id & Tag
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Element_GetId(IntPtr element);
        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_SetId(IntPtr element, string id);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Element_GetTagName(IntPtr element);

        // ─────────────────────────────────────────────────────────────────────
        // Element – Classes & Pseudo-classes
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_SetClass(IntPtr element, string className, [MarshalAs(UnmanagedType.I1)] bool activate);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_IsClassSet(IntPtr element, string className);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_SetClassNames(IntPtr element, string classNames);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Element_GetClassNames(IntPtr element);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_SetPseudoClass(IntPtr element, string pseudoClass, [MarshalAs(UnmanagedType.I1)] bool activate);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_IsPseudoClassSet(IntPtr element, string pseudoClass);

        [LibraryImport(DllName)]
        public static partial void RmlUi_Element_GetActivePseudoClasses(IntPtr element, ElementEnumCallback cb, IntPtr userData);

        // ─────────────────────────────────────────────────────────────────────
        // Element – Attributes
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_SetAttribute(IntPtr element, string name, string value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Element_GetAttribute(IntPtr element, string name);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_HasAttribute(IntPtr element, string name);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_RemoveAttribute(IntPtr element, string name);

        [LibraryImport(DllName)]
        public static partial int RmlUi_Element_GetNumAttributes(IntPtr element);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_GetAttributeAtIndex(IntPtr element, int index, out IntPtr outName, out IntPtr outValue);

        [LibraryImport(DllName)]
        public static partial void RmlUi_Element_GetAttributes(IntPtr element, AttributeEnumCallback cb, IntPtr userData);

        // ─────────────────────────────────────────────────────────────────────
        // Element – CSS Properties
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_SetProperty(IntPtr element, string name, string value);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Element_GetProperty(IntPtr element, string name);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_RemoveProperty(IntPtr element, string name);

        // ─────────────────────────────────────────────────────────────────────
        // Element – Inner RML
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_SetInnerRML(IntPtr element, string rml);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Element_GetInnerRML(IntPtr element);

        // ─────────────────────────────────────────────────────────────────────
        // Element – Focus / Click / Visibility
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_Focus(IntPtr element);

        [LibraryImport(DllName)] public static partial void RmlUi_Element_Blur(IntPtr element);
        [LibraryImport(DllName)] public static partial void RmlUi_Element_Click(IntPtr element);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_IsVisible(IntPtr element, [MarshalAs(UnmanagedType.I1)] bool includeAncestors);

        // ─────────────────────────────────────────────────────────────────────
        // Element – DOM Traversal
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetParentNode(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetOwnerDocument(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetFirstChild(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetLastChild(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetNextSibling(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetPreviousSibling(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetChild(IntPtr element, int index);

        [LibraryImport(DllName)] public static partial int    RmlUi_Element_GetNumChildren(IntPtr element, [MarshalAs(UnmanagedType.I1)] bool includeNonDom);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_HasChildNodes(IntPtr element);

        // ─────────────────────────────────────────────────────────────────────
        // Element – DOM Queries
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Element_QuerySelector(IntPtr element, string selector);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial void RmlUi_Element_QuerySelectorAll(IntPtr element, string selector, ElementEnumCallback cb, IntPtr userData);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_Matches(IntPtr element, string selector);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_Contains(IntPtr element, IntPtr other);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial void RmlUi_Element_GetElementsByTagName(IntPtr element, string tag, ElementEnumCallback cb, IntPtr userData);
        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial void RmlUi_Element_GetElementsByClassName(IntPtr element, string className, ElementEnumCallback cb, IntPtr userData);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Element_GetElementById(IntPtr element, string id);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Element_Closest(IntPtr element, string selectors);

        // ─────────────────────────────────────────────────────────────────────
        // Element – DOM Mutation
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_AppendChild(IntPtr parent, IntPtr child);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_InsertBefore(IntPtr parent, IntPtr child, IntPtr adjacent);
        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_ReplaceChild(IntPtr parent, IntPtr insertedChild, IntPtr replacedChild);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_RemoveChild(IntPtr parent, IntPtr child);

        // ─────────────────────────────────────────────────────────────────────
        // Element – Layout: Offset Box
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetOffsetLeft(IntPtr element);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetOffsetTop(IntPtr element);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetOffsetWidth(IntPtr element);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetOffsetHeight(IntPtr element);

        [LibraryImport(DllName)]
        public static partial IntPtr RmlUi_Element_Clone(IntPtr element);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Element_GetAddress(IntPtr element, [MarshalAs(UnmanagedType.I1)] bool includePseudoClasses, [MarshalAs(UnmanagedType.I1)] bool includeParents);

        [LibraryImport(DllName)]
        public static partial float RmlUi_Element_GetBaseline(IntPtr element);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetLineHeight(IntPtr element);

        [LibraryImport(DllName)]
        public static partial float RmlUi_Element_GetZIndex(IntPtr element);

        [LibraryImport(DllName)]
        public static partial void RmlUi_Element_SetOffset(IntPtr element, float x, float y, IntPtr offsetParent, [MarshalAs(UnmanagedType.I1)] bool offsetFixed);

        // ─────────────────────────────────────────────────────────────────────
        // Element – Layout: Absolute Position
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetAbsoluteLeft(IntPtr element);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetAbsoluteTop(IntPtr element);

        // ─────────────────────────────────────────────────────────────────────
        // Element – Layout: Client Box
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetClientLeft(IntPtr element);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetClientTop(IntPtr element);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetClientWidth(IntPtr element);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetClientHeight(IntPtr element);

        // ─────────────────────────────────────────────────────────────────────
        // Element – Scroll
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetScrollLeft(IntPtr element);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetScrollTop(IntPtr element);
        [LibraryImport(DllName)] public static partial void  RmlUi_Element_SetScrollLeft(IntPtr element, float value);
        [LibraryImport(DllName)] public static partial void  RmlUi_Element_SetScrollTop(IntPtr element, float value);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetScrollWidth(IntPtr element);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_GetScrollHeight(IntPtr element);
        [LibraryImport(DllName)] public static partial void  RmlUi_Element_ScrollIntoView(IntPtr element, [MarshalAs(UnmanagedType.I1)] bool alignWithTop);
        [LibraryImport(DllName)] public static partial void  RmlUi_Element_ScrollTo(IntPtr element, float x, float y, int behavior);

        // ─────────────────────────────────────────────────────────────────────
        // Element – Events
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_AddEventListener(IntPtr element, string eventName, EventListenerCallback callback);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_AddEventListenerCapture(IntPtr element, string eventName, EventListenerCallback callback);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial void RmlUi_Element_RemoveEventListener(IntPtr element, string eventName, EventListenerCallback callback, [MarshalAs(UnmanagedType.I1)] bool inCapturePhase);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_DispatchEvent(IntPtr element, string eventType);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetStyleSheet(IntPtr element);

        [LibraryImport(DllName)] public static partial void RmlUi_Element_GetRelativeOffset(IntPtr element, out float offset_x, out float offset_y);

        [LibraryImport(DllName)] public static partial void RmlUi_Element_GetAbsoluteOffset(IntPtr element, out float offset_x, out float offset_y);

        [LibraryImport(DllName)] public static partial void RmlUi_Element_SetClipArea(IntPtr element, int clipArea);

        [LibraryImport(DllName)] public static partial int RmlUi_Element_GetClipArea(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetFocusLeafNode(IntPtr element);

        [LibraryImport(DllName)] public static partial void RmlUi_Element_SetScrollableOverflowRectangle(IntPtr element, float x, float y, [MarshalAs(UnmanagedType.I1)] bool clampScrollOffset);

        [LibraryImport(DllName)] public static partial int RmlUi_Element_GetNumBoxes(IntPtr element);

        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Element_GetIntrinsicDimensions(IntPtr element, out float outWidth, out float outHeight, out float outRatio);

        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Element_IsReplaced(IntPtr element);

        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Element_IsPointWithinElement(IntPtr element, float x, float y);

        [LibraryImport(DllName)] public static partial ulong RmlUi_Element_GetFontFaceHandle(IntPtr element);

        [LibraryImport(DllName)] public static partial void RmlUi_Element_GetContainingBlock(IntPtr element, out float outWidth, out float outHeight);

        [LibraryImport(DllName)] public static partial int RmlUi_Element_GetPosition(IntPtr element);

        [LibraryImport(DllName)] public static partial int RmlUi_Element_GetFloat(IntPtr element);

        [LibraryImport(DllName)] public static partial int RmlUi_Element_GetDisplay(IntPtr element);

        [LibraryImport(DllName)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Element_Project(IntPtr element, ref float ioX, ref float ioY);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] [return: MarshalAs(UnmanagedType.I1)] public static partial bool RmlUi_Element_ArePseudoClassesSet(IntPtr element, string pseudoClasses);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetContext(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetRenderManager(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetOffsetParent(IntPtr element);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr RmlUi_Element_GetEventDispatcherSummary(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetClosestScrollableContainer(IntPtr element, float scrollX, float scrollY);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetDataModel(IntPtr element);

        [LibraryImport(DllName)] public static partial void RmlUi_Element_ProcessDefaultAction(IntPtr element, IntPtr eventPtr);

        [LibraryImport(DllName)] public static partial void RmlUi_Element_SetBox(IntPtr element, IntPtr box);

        [LibraryImport(DllName)] public static partial void RmlUi_Element_AddBox(IntPtr element, IntPtr box, float offset_x, float offset_y);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetBox(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetBoxByIndex(IntPtr element, int index, out float offset_x, out float offset_y);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetRenderBox(IntPtr element, int fill_area, int index);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr RmlUi_Element_GetLocalProperty(IntPtr element, string name);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetLocalPropertyById(IntPtr element, int id);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetLocalStyleProperties(IntPtr element);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_ResolveLength(IntPtr element, float value, int unit);

        [LibraryImport(DllName)] public static partial float RmlUi_Element_ResolveNumericValue(IntPtr element, float value, int unit, float base_value);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_IterateLocalProperties(IntPtr element, IntPtr filter_inherited_by);

        [LibraryImport(DllName)] public static partial void RmlUi_Element_SetAttributes(IntPtr element, IntPtr attributes);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetStyle(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetEventDispatcher(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetElementBackgroundBorder(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetElementScroll(IntPtr element);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetTransformState(IntPtr element);

        [LibraryImport(DllName)] public static partial void RmlUi_Element_SetInstancer(IntPtr element, IntPtr instancer);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Element_GetComputedValues(IntPtr element);

        [LibraryImport(DllName)] public static partial void RmlUi_RenderBox_Free(IntPtr renderBox);

        [LibraryImport(DllName)] public static partial void RmlUi_PropertiesIteratorView_Free(IntPtr iteratorView);
    }
}
