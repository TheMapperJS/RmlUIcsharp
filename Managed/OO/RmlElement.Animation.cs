using System;

namespace RmlUiSharp
{
    public enum RmlTweenDirection
    {
        In = 1,
        Out = 2,
        InOut = 3
    }

    /// <summary>A reusable managed easing callback. RmlUi keeps it alive while its elements can use it.</summary>
    public sealed class RmlCustomTween
    {
        internal RmlUiNative.TweenCallback Callback { get; }
        public RmlTweenDirection Direction { get; }

        public RmlCustomTween(Func<float, float> evaluate, RmlTweenDirection direction = RmlTweenDirection.In)
        {
            ArgumentNullException.ThrowIfNull(evaluate);
            if (direction is < RmlTweenDirection.In or > RmlTweenDirection.InOut)
                throw new ArgumentOutOfRangeException(nameof(direction));
            Direction = direction;
            Callback = progress =>
            {
                try
                {
                    float value = evaluate(progress);
                    return float.IsFinite(value) ? value : progress;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("RmlUi tween callback failed: {0}", ex);
                    return progress;
                }
            };
        }
    }

    public partial class RmlElement
    {
        public bool Animate(RmlProperty target, float duration, RmlCustomTween tween,
            int iterations = 1, bool alternateDirection = true, float delay = 0, RmlProperty? start = null)
        {
            ArgumentNullException.ThrowIfNull(target);
            ArgumentNullException.ThrowIfNull(tween);
            var handle = ValidatedHandle;
            if (!RmlUiNative.RmlUi_Element_AnimatePropertyWithCustomTween(handle, target.Handle, duration,
                    tween.Callback, tween.Direction, iterations, alternateDirection, delay, start?.Handle ?? RmlPropertyHandle.None))
                return false;

            ParentContext.KeepTweenAlive(handle, tween);
            return true;
        }

        public bool AddAnimationKey(RmlProperty target, float duration, RmlCustomTween tween)
        {
            ArgumentNullException.ThrowIfNull(target);
            ArgumentNullException.ThrowIfNull(tween);
            var handle = ValidatedHandle;
            if (!RmlUiNative.RmlUi_Element_AddPropertyAnimationKeyWithCustomTween(handle, target.Handle, duration,
                    tween.Callback, tween.Direction))
                return false;

            ParentContext.KeepTweenAlive(handle, tween);
            return true;
        }

        public bool Animate(RmlProperty target, float duration, RmlTweenType tweenIn = RmlTweenType.None,
            RmlTweenType tweenOut = RmlTweenType.Linear, int iterations = 1, bool alternateDirection = true,
            float delay = 0, RmlProperty? start = null)
        {
            ArgumentNullException.ThrowIfNull(target);
            return RmlUiNative.RmlUi_Element_AnimateProperty(ValidatedHandle, target.Handle, duration,
                tweenIn, tweenOut, iterations, alternateDirection, delay, start?.Handle ?? RmlPropertyHandle.None);
        }

        public bool AddAnimationKey(RmlProperty target, float duration, RmlTweenType tweenIn = RmlTweenType.None,
            RmlTweenType tweenOut = RmlTweenType.Linear)
        {
            ArgumentNullException.ThrowIfNull(target);
            return RmlUiNative.RmlUi_Element_AddPropertyAnimationKey(ValidatedHandle, target.Handle, duration, tweenIn, tweenOut);
        }

        public bool Animate(string propertyName, string targetValue, float duration, RmlCustomTween tween,
            int iterations = 1, bool alternateDirection = true, float delay = 0, string? startValue = null)
        {
            ArgumentNullException.ThrowIfNull(tween);
            var handle = ValidatedHandle;
            if (!RmlUiNative.RmlUi_Element_AnimateWithCustomTween(handle, propertyName, targetValue, duration,
                    tween.Callback, tween.Direction, iterations, alternateDirection, delay, startValue))
                return false;

            ParentContext.KeepTweenAlive(handle, tween);
            return true;
        }

        public bool AddAnimationKey(string propertyName, string targetValue, float duration, RmlCustomTween tween)
        {
            ArgumentNullException.ThrowIfNull(tween);
            var handle = ValidatedHandle;
            if (!RmlUiNative.RmlUi_Element_AddAnimationKeyWithCustomTween(handle, propertyName, targetValue, duration,
                    tween.Callback, tween.Direction))
                return false;

            ParentContext.KeepTweenAlive(handle, tween);
            return true;
        }

        public bool AddAnimationKey(string propertyName, string targetValue, float duration)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_AddAnimationKey(ValidatedHandle, propertyName, targetValue, duration);
        }

        public bool AddAnimationKey(string propertyName, string targetValue, float duration,
            RmlTweenType tweenIn, RmlTweenType tweenOut)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_AddAnimationKeyWithTween(ValidatedHandle, propertyName, targetValue, duration, tweenIn, tweenOut);
        }

        public bool Animate(string propertyName, string targetValue, float duration, RmlTweenType tweenIn, RmlTweenType tweenOut,
            int iterations = 1, bool alternateDirection = true, float delay = 0, string? startValue = null)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_AnimateWithTween(ValidatedHandle, propertyName, targetValue, duration, tweenIn, tweenOut,
                iterations, alternateDirection, delay, startValue);
        }

        public bool Animate(string propertyName, string targetValue, float duration)
        {
            EnsureValid();
            return RmlUiNative.RmlUi_Element_Animate(ValidatedHandle, propertyName, targetValue, duration);
        }
    }
}
