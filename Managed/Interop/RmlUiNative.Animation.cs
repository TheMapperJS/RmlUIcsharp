using System;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public enum RmlTweenType
    {
        None = 0,
        Back = 1,
        Bounce = 2,
        Circular = 3,
        Cubic = 4,
        Elastic = 5,
        Exponential = 6,
        Linear = 7,
        Quadratic = 8,
        Quartic = 9,
        Quintic = 10,
        Sine = 11
    }

    public static unsafe partial class RmlUiNative
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate float TweenCallback(float progress);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_Element_AnimatePropertyWithCustomTween(IntPtr element, RmlPropertyHandle target,
            float duration, TweenCallback callback, RmlTweenDirection direction, int iterations,
            [MarshalAs(UnmanagedType.I1)] bool alternateDirection, float delay, RmlPropertyHandle start);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_Element_AddPropertyAnimationKeyWithCustomTween(IntPtr element, RmlPropertyHandle target,
            float duration, TweenCallback callback, RmlTweenDirection direction);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_Element_AnimateWithCustomTween(IntPtr element,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string propertyName, [MarshalAs(UnmanagedType.LPUTF8Str)] string targetValue,
            float duration, TweenCallback callback, RmlTweenDirection direction, int iterations,
            [MarshalAs(UnmanagedType.I1)] bool alternateDirection, float delay, [MarshalAs(UnmanagedType.LPUTF8Str)] string? startValue);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool RmlUi_Element_AddAnimationKeyWithCustomTween(IntPtr element,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string propertyName, [MarshalAs(UnmanagedType.LPUTF8Str)] string targetValue,
            float duration, TweenCallback callback, RmlTweenDirection direction);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_Animate(IntPtr element, string propertyName, string targetValue, float duration);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_AnimateWithTween(IntPtr element, string propertyName, string targetValue,
            float duration, RmlTweenType tweenIn, RmlTweenType tweenOut, int iterations,
            [MarshalAs(UnmanagedType.I1)] bool alternateDirection, float delay, string? startValue);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_AddAnimationKeyWithTween(IntPtr element, string propertyName, string targetValue,
            float duration, RmlTweenType tweenIn, RmlTweenType tweenOut);

        [LibraryImport(DllName, StringMarshalling = StringMarshalling.Utf8)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static partial bool RmlUi_Element_AddAnimationKey(IntPtr element, string propertyName, string targetValue, float duration);
    }
}
