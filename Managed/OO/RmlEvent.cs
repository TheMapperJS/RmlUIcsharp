using System;
using System.Collections.Generic;

namespace RmlUiSharp
{
    /// <summary>
    /// Represents an event passed from native RmlUi, enabling inspection of parameters
    /// and control over event propagation/default action.
    /// </summary>
    public class RmlEvent
    {
        internal IntPtr Handle { get; private set; }

        public ushort Id => Handle == IntPtr.Zero ? (ushort)0 : RmlUiNative.RmlUi_Event_GetId(Handle);

        /// <summary>Copies supported parameter values for use after the native event callback returns.</summary>
        public IReadOnlyDictionary<string, object?> CopyParameters() => RmlVariantValue.CopyDictionary(Parameters);

        public string Type => Handle == IntPtr.Zero ? string.Empty : RmlUiNative.PtrToString(RmlUiNative.RmlUi_Event_GetType(Handle)) ?? string.Empty;
        public int Phase { get => Handle == IntPtr.Zero ? 0 : RmlUiNative.RmlUi_Event_GetPhase(Handle); set { if (Handle != IntPtr.Zero) RmlUiNative.RmlUi_Event_SetPhase(Handle, value); } }
        public void SetCurrentElement(RmlElement element) { if (Handle != IntPtr.Zero) RmlUiNative.RmlUi_Event_SetCurrentElement(Handle, element.Handle); }
        public bool IsInterruptible => Handle != IntPtr.Zero && RmlUiNative.RmlUi_Event_IsInterruptible(Handle);
        public bool IsPropagating => Handle != IntPtr.Zero && RmlUiNative.RmlUi_Event_IsPropagating(Handle);
        public bool IsImmediatePropagating => Handle != IntPtr.Zero && RmlUiNative.RmlUi_Event_IsImmediatePropagating(Handle);
        public IntPtr Parameters => Handle == IntPtr.Zero ? IntPtr.Zero : RmlUiNative.RmlUi_Event_GetParameters(Handle);

        public IntPtr CurrentElementHandle => Handle == IntPtr.Zero ? IntPtr.Zero : RmlUiNative.RmlUi_Event_GetCurrentElement(Handle);
        public IntPtr TargetElementHandle => Handle == IntPtr.Zero ? IntPtr.Zero : RmlUiNative.RmlUi_Event_GetTargetElement(Handle);

        internal RmlEvent(IntPtr handle) {
            Handle = handle;
        }

        internal void Invalidate() => Handle = IntPtr.Zero;

        public string GetParameterString(string key, string defaultValue = "")
        {
            if (Handle == IntPtr.Zero) return defaultValue;
            return RmlUiNative.PtrToString(RmlUiNative.RmlUi_Event_GetParameterString(Handle, key, defaultValue)) ?? defaultValue;
        }

        public int GetParameterInt(string key, int defaultValue = 0)
        {
            if (Handle == IntPtr.Zero) return defaultValue;
            return RmlUiNative.RmlUi_Event_GetParameterInt(Handle, key, defaultValue);
        }

        public float GetParameterFloat(string key, float defaultValue = 0f)
        {
            if (Handle == IntPtr.Zero) return defaultValue;
            return RmlUiNative.RmlUi_Event_GetParameterFloat(Handle, key, defaultValue);
        }

        public void StopPropagation()
        {
            if (Handle != IntPtr.Zero) RmlUiNative.RmlUi_Event_StopPropagation(Handle);
        }

        public void StopImmediatePropagation()
        {
            if (Handle != IntPtr.Zero) RmlUiNative.RmlUi_Event_StopImmediatePropagation(Handle);
        }

        public void PreventDefault()
        {
            if (Handle != IntPtr.Zero) RmlUiNative.RmlUi_Event_PreventDefault(Handle);
        }

        public (float X, float Y) GetUnprojectedMouseScreenPos()
        {
            if (Handle == IntPtr.Zero) return (0f, 0f);
            RmlUiNative.RmlUi_Event_GetUnprojectedMouseScreenPos(Handle, out float x, out float y);
            return (x, y);
        }
    }
}
