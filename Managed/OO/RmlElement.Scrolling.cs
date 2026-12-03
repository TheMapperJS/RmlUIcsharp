using System;
using System.Numerics;

namespace RmlUiSharp
{
    public enum RmlScrollAlignment { Start, Center, End, Nearest, Adaptive }
    public enum RmlScrollBehavior { Auto, Smooth, Instant }
    public enum RmlScrollParentage { All, Closest }

    public partial class RmlElement
    {
        public void ScrollIntoView(RmlScrollAlignment vertical, RmlScrollAlignment horizontal = RmlScrollAlignment.Nearest,
            RmlScrollBehavior behavior = RmlScrollBehavior.Instant, RmlScrollParentage parentage = RmlScrollParentage.All)
        {
            if (vertical is < RmlScrollAlignment.Start or > RmlScrollAlignment.Adaptive)
                throw new ArgumentOutOfRangeException(nameof(vertical));
            if (horizontal is < RmlScrollAlignment.Start or > RmlScrollAlignment.Adaptive)
                throw new ArgumentOutOfRangeException(nameof(horizontal));
            if (behavior is < RmlScrollBehavior.Auto or > RmlScrollBehavior.Instant)
                throw new ArgumentOutOfRangeException(nameof(behavior));
            if (parentage is < RmlScrollParentage.All or > RmlScrollParentage.Closest)
                throw new ArgumentOutOfRangeException(nameof(parentage));
            RmlUiNative.RmlUi_Element_ScrollIntoViewWithOptions(ValidatedHandle, vertical, horizontal, behavior, parentage);
        }

        public void ScrollTo(Vector2 offset, RmlScrollBehavior behavior = RmlScrollBehavior.Instant)
        {
            if (behavior is < RmlScrollBehavior.Auto or > RmlScrollBehavior.Instant)
                throw new ArgumentOutOfRangeException(nameof(behavior));
            ScrollTo(offset.X, offset.Y, (int)behavior);
        }
    }
}
