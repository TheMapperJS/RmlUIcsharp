using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        [LibraryImport(DllName)]
        internal static partial IntPtr RmlUi_EventParameters_Create();

        [LibraryImport(DllName)]
        internal static partial void RmlUi_EventParameters_Destroy(IntPtr parameters);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_EventParameters_Set(RmlEventParametersHandle parameters, string name, in RmlVariantValue value);

        [LibraryImport(DllName)]
        internal static partial ushort RmlUi_Event_GetId(IntPtr eventPtr);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_Element_DispatchEventById(IntPtr element, ushort eventId, RmlEventParametersHandle parameters);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_Element_DispatchEventWithParameters(IntPtr element, string type, RmlEventParametersHandle parameters);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_Element_DispatchEventWithOptions(IntPtr element, string type,
            RmlEventParametersHandle parameters, [MarshalAs(UnmanagedType.I1)] bool interruptible, [MarshalAs(UnmanagedType.I1)] bool bubbles);

        // ─────────────────────────────────────────────────────────────────────
        // Delegates – Event listener callback
        // ─────────────────────────────────────────────────────────────────────

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void EventListenerCallback(
            IntPtr eventPtr,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string eventType,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string elementId,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string targetId);

        // ─────────────────────────────────────────────────────────────────────
        // Event Inspection & Propagation
        // ─────────────────────────────────────────────────────────────────────

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Event_GetType(IntPtr eventPtr);

        [LibraryImport(DllName)] public static partial int RmlUi_Event_GetPhase(IntPtr eventPtr);
        [LibraryImport(DllName)]
        public static partial void RmlUi_Event_SetPhase(IntPtr event_ptr, int phase);

        [LibraryImport(DllName)]
        public static partial void RmlUi_Event_SetCurrentElement(IntPtr event_ptr, IntPtr element);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Event_IsInterruptible(IntPtr event_ptr);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Event_IsPropagating(IntPtr event_ptr);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Event_IsImmediatePropagating(IntPtr event_ptr);

        [LibraryImport(DllName)]
        public static partial IntPtr RmlUi_Event_GetParameters(IntPtr event_ptr);

        [LibraryImport(DllName)] public static partial void RmlUi_Event_GetUnprojectedMouseScreenPos(IntPtr eventPtr, out float outX, out float outY);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Event_GetTargetElement(IntPtr eventPtr);

        [LibraryImport(DllName)] public static partial IntPtr RmlUi_Event_GetCurrentElement(IntPtr eventPtr);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr RmlUi_Event_GetParameterString(IntPtr eventPtr, string key, string defaultValue);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial int RmlUi_Event_GetParameterInt(IntPtr eventPtr, string key, int defaultValue);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        public static partial float RmlUi_Event_GetParameterFloat(IntPtr eventPtr, string key, float defaultValue);

        [LibraryImport(DllName)] public static partial void RmlUi_Event_StopPropagation(IntPtr eventPtr);
        [LibraryImport(DllName)] public static partial void RmlUi_Event_StopImmediatePropagation(IntPtr eventPtr);
        [LibraryImport(DllName)] public static partial void RmlUi_Event_PreventDefault(IntPtr eventPtr);
    }
}
