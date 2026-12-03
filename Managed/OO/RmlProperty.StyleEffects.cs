using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;

namespace RmlUiSharp
{
    /// <summary>An argument whose ID belongs to the effect's property specification.</summary>
    public readonly record struct RmlStyleEffectArgument(byte Id, string Value, uint Unit);

    /// <summary>A parsed decorator or filter. PaintArea is null for filters.</summary>
    public sealed record RmlStyleEffect(string Type, RmlBoxArea? PaintArea, IReadOnlyList<RmlStyleEffectArgument> Arguments);

    public sealed partial class RmlProperty
    {
        /// <summary>Copies parsed decorator or filter declarations. Returns null for other property value types.</summary>
        public IReadOnlyList<RmlStyleEffect>? CopyStyleEffects()
        {
            var effects = new List<RmlStyleEffect>();
            List<RmlStyleEffectArgument>? arguments = null;
            ExceptionDispatchInfo? failure = null;
            int result = RmlUiNative.RmlUi_Property_CopyStyleEffects(Handle,
                (type, paintArea) =>
                {
                    if (failure != null) return;
                    try
                    {
                        arguments = new List<RmlStyleEffectArgument>();
                        effects.Add(new RmlStyleEffect(RmlUiNative.PtrToString(type) ?? string.Empty,
                            paintArea < 0 ? null : (RmlBoxArea)paintArea, arguments.AsReadOnly()));
                    }
                    catch (Exception ex)
                    {
                        failure = ExceptionDispatchInfo.Capture(ex);
                    }
                },
                (id, value, unit) =>
                {
                    if (failure != null) return;
                    try
                    {
                        arguments!.Add(new RmlStyleEffectArgument(id, RmlUiNative.PtrToString(value) ?? string.Empty, unit));
                    }
                    catch (Exception ex)
                    {
                        failure = ExceptionDispatchInfo.Capture(ex);
                    }
                });
            failure?.Throw();
            if (result < 0) throw new RmlUiException("RmlUi could not copy the property's style effects.");
            return result == 0 ? null : effects.AsReadOnly();
        }
    }
}
