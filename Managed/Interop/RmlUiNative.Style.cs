using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public static unsafe partial class RmlUiNative
    {
        [StructLayout(LayoutKind.Sequential)]
        internal readonly record struct BoxShadowData(RmlShadowLength OffsetX, RmlShadowLength OffsetY,
            RmlShadowLength BlurRadius, RmlShadowLength SpreadDistance, RmlColourB Color, int Inset);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void BoxShadowCallback(in BoxShadowData shadow);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int RmlUi_Property_CopyBoxShadows(RmlPropertyHandle property, BoxShadowCallback callback);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void AnimationSnapshotCallback(IntPtr name, IntPtr easing, float duration, float delay, int iterations, int flags);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void TransitionSnapshotCallback(byte id, IntPtr easing, float duration, float delay, float reverseAdjustment);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int RmlUi_Property_CopyAnimations(RmlPropertyHandle property, AnimationSnapshotCallback callback);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int RmlUi_Property_CopyTransitions(RmlPropertyHandle property, out int flags, TransitionSnapshotCallback callback);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void TransformSnapshotCallback(RmlTransformPrimitiveType type, IntPtr parameters, int count);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int RmlUi_Property_CopyTransform(RmlPropertyHandle property, TransformSnapshotCallback callback);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void StyleEffectCallback(IntPtr type, int paintArea);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void StyleEffectArgumentCallback(byte id, IntPtr value, uint unit);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int RmlUi_Property_CopyStyleEffects(RmlPropertyHandle property, StyleEffectCallback effect,
            StyleEffectArgumentCallback argument);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal delegate bool ParsedPropertyCallback(IntPtr property, byte propertyId);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_Property_ParseDeclaration([MarshalAs(UnmanagedType.LPUTF8Str)] string name,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string value, ParsedPropertyCallback callback);

        [LibraryImport(DllName)]
        internal static partial IntPtr RmlUi_Property_GetName(RmlPropertyHandle property);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        internal static partial IntPtr RmlUi_Property_Parse(string name, string value, out byte propertyId);

        [LibraryImport(DllName)]
        internal static partial void RmlUi_Property_Destroy(IntPtr property);

        [LibraryImport(DllName)]
        internal static partial IntPtr RmlUi_Property_ToString(RmlPropertyHandle property);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_Property_GetNumericValue(RmlPropertyHandle property, out float number, out int unit);

        [LibraryImport(DllName)]
        internal static partial IntPtr RmlUi_Element_CopyProperty(IntPtr element, byte propertyId, [MarshalAs(UnmanagedType.I1)] bool local);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_Element_SetParsedProperty(IntPtr element, RmlPropertyHandle property);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_Element_AnimateProperty(IntPtr element, RmlPropertyHandle target, float duration,
            RmlTweenType tweenIn, RmlTweenType tweenOut, int iterations, [MarshalAs(UnmanagedType.I1)] bool alternateDirection,
            float delay, RmlPropertyHandle start);

        [LibraryImport(DllName)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static partial bool RmlUi_Element_AddPropertyAnimationKey(IntPtr element, RmlPropertyHandle target,
            float duration, RmlTweenType tweenIn, RmlTweenType tweenOut);
    }
}
