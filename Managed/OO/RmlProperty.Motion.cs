using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;

namespace RmlUiSharp
{
    /// <summary>A parsed animation declaration. Duration and delay are in seconds.</summary>
    public readonly record struct RmlAnimationDeclaration(string Name, string Easing, float Duration,
        float Delay, int Iterations, bool Alternate, bool Paused);

    /// <summary>A parsed transition declaration. Duration and delay are in seconds.</summary>
    public readonly record struct RmlTransitionDeclaration(byte PropertyId, string Easing, float Duration,
        float Delay, float ReverseAdjustmentFactor);

    public sealed record RmlTransitionDeclarations(bool None, bool All, IReadOnlyList<RmlTransitionDeclaration> Items);

    public sealed partial class RmlProperty
    {
        /// <summary>Copies parsed animations in declaration order. Returns null for another value type.</summary>
        public IReadOnlyList<RmlAnimationDeclaration>? CopyAnimations()
        {
            var items = new List<RmlAnimationDeclaration>();
            ExceptionDispatchInfo? failure = null;
            int result = RmlUiNative.RmlUi_Property_CopyAnimations(Handle, (name, easing, duration, delay, iterations, flags) =>
            {
                if (failure != null) return;
                try
                {
                    items.Add(new RmlAnimationDeclaration(RmlUiNative.PtrToString(name) ?? string.Empty,
                        RmlUiNative.PtrToString(easing) ?? string.Empty, duration, delay, iterations, (flags & 1) != 0, (flags & 2) != 0));
                }
                catch (Exception ex)
                {
                    failure = ExceptionDispatchInfo.Capture(ex);
                }
            });
            failure?.Throw();
            if (result < 0) throw new RmlUiException("RmlUi could not copy the property's animations.");
            return result == 0 ? null : items.AsReadOnly();
        }

        /// <summary>Copies parsed transitions, including the none and all flags. Returns null for another value type.</summary>
        public RmlTransitionDeclarations? CopyTransitions()
        {
            var items = new List<RmlTransitionDeclaration>();
            ExceptionDispatchInfo? failure = null;
            int result = RmlUiNative.RmlUi_Property_CopyTransitions(Handle, out int flags, (id, easing, duration, delay, reverseAdjustment) =>
            {
                if (failure != null) return;
                try
                {
                    items.Add(new RmlTransitionDeclaration(id, RmlUiNative.PtrToString(easing) ?? string.Empty,
                        duration, delay, reverseAdjustment));
                }
                catch (Exception ex)
                {
                    failure = ExceptionDispatchInfo.Capture(ex);
                }
            });
            failure?.Throw();
            if (result < 0) throw new RmlUiException("RmlUi could not copy the property's transitions.");
            return result == 0 ? null : new RmlTransitionDeclarations((flags & 1) != 0, (flags & 2) != 0, items.AsReadOnly());
        }
    }
}
