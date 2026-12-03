using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace RmlUiSharp
{
    public enum RmlTransformPrimitiveType
    {
        Matrix2D, Matrix3D, TranslateX, TranslateY, TranslateZ, Translate2D, Translate3D,
        ScaleX, ScaleY, ScaleZ, Scale2D, Scale3D, RotateX, RotateY, RotateZ, Rotate2D,
        Rotate3D, SkewX, SkewY, Skew2D, Perspective, DecomposedMatrix4
    }

    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct RmlTransformParameter(float Number, uint Unit);

    /// <summary>
    /// A parsed transform primitive in native parameter order. Decomposed matrices list perspective,
    /// quaternion, translation, scale, and skew components in that order.
    /// </summary>
    public sealed record RmlTransformPrimitive(RmlTransformPrimitiveType Type, IReadOnlyList<RmlTransformParameter> Parameters);

    public sealed partial class RmlProperty
    {
        /// <summary>Copies parsed transform primitives. Returns null for other value types.</summary>
        public unsafe IReadOnlyList<RmlTransformPrimitive>? CopyTransform()
        {
            var primitives = new List<RmlTransformPrimitive>();
            ExceptionDispatchInfo? failure = null;
            int result = RmlUiNative.RmlUi_Property_CopyTransform(Handle, (type, parameters, count) =>
            {
                if (failure != null) return;
                try
                {
                    var values = new ReadOnlySpan<RmlTransformParameter>((void*)parameters, count).ToArray();
                    primitives.Add(new RmlTransformPrimitive(type, Array.AsReadOnly(values)));
                }
                catch (Exception ex)
                {
                    failure = ExceptionDispatchInfo.Capture(ex);
                }
            });
            failure?.Throw();
            if (result < 0) throw new RmlUiException("RmlUi could not copy the property's transform.");
            return result == 0 ? null : primitives.AsReadOnly();
        }
    }
}
