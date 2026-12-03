using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct RmlShadowLength(float Number, uint Unit);

    public readonly record struct RmlBoxShadow(RmlShadowLength OffsetX, RmlShadowLength OffsetY,
        RmlShadowLength BlurRadius, RmlShadowLength SpreadDistance, RmlColourB PremultipliedColor, bool Inset);

    public sealed partial class RmlProperty
    {
        /// <summary>Copies shadow layers in declaration order. Returns null for another property value type.</summary>
        public IReadOnlyList<RmlBoxShadow>? CopyBoxShadows()
        {
            var shadows = new List<RmlBoxShadow>();
            ExceptionDispatchInfo? failure = null;
            int result = RmlUiNative.RmlUi_Property_CopyBoxShadows(Handle, (in RmlUiNative.BoxShadowData shadow) =>
            {
                if (failure != null) return;
                try
                {
                    shadows.Add(new RmlBoxShadow(shadow.OffsetX, shadow.OffsetY, shadow.BlurRadius,
                        shadow.SpreadDistance, shadow.Color, shadow.Inset != 0));
                }
                catch (Exception ex)
                {
                    failure = ExceptionDispatchInfo.Capture(ex);
                }
            });
            failure?.Throw();
            if (result < 0) throw new RmlUiException("RmlUi could not copy the property’s box shadows.");
            return result == 0 ? null : shadows.AsReadOnly();
        }
    }
}
