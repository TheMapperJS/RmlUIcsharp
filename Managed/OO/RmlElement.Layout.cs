using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace RmlUiSharp
{
    public enum RmlBoxArea { Margin, Border, Padding, Content, Auto }

    [Flags]
    public enum RmlPositionAnchor
    {
        Top = 1, Bottom = 2, Left = 4, Right = 8,
        TopLeft = Top | Left, TopRight = Top | Right,
        BottomLeft = Bottom | Left, BottomRight = Bottom | Right
    }

    /// <summary>Bounds in window coordinates.</summary>
    public readonly record struct RmlElementBounds(float Left, float Top, float Right, float Bottom)
    {
        public Vector2 Size => new(Right - Left, Bottom - Top);
    }

    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct RmlBoxEdges(float Top, float Right, float Bottom, float Left)
    {
        public Vector2 Size => new(Left + Right, Top + Bottom);
        public Vector2 TopLeft => new(Left, Top);
    }

    /// <summary>An independent copy of an element's layout box, with all lengths in pixels.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct RmlLayoutBox(float ContentWidth, float ContentHeight,
        RmlBoxEdges Margin = default, RmlBoxEdges Border = default, RmlBoxEdges Padding = default)
    {
        public Vector2 ContentSize => new(ContentWidth, ContentHeight);

        public Vector2 GetSize(RmlBoxArea area) => area switch
        {
            RmlBoxArea.Content => ContentSize,
            RmlBoxArea.Padding => ContentSize + Padding.Size,
            RmlBoxArea.Border => ContentSize + Padding.Size + Border.Size,
            RmlBoxArea.Margin => ContentSize + Padding.Size + Border.Size + Margin.Size,
            _ => throw new ArgumentOutOfRangeException(nameof(area))
        };

        /// <summary>Gets the area's origin relative to the border's top-left corner.</summary>
        public Vector2 GetPosition(RmlBoxArea area) => area switch
        {
            RmlBoxArea.Margin => -Margin.TopLeft,
            RmlBoxArea.Border => Vector2.Zero,
            RmlBoxArea.Padding => Border.TopLeft,
            RmlBoxArea.Content => Border.TopLeft + Padding.TopLeft,
            _ => throw new ArgumentOutOfRangeException(nameof(area))
        };
    }

    public partial class RmlElement
    {
        public bool TryCopyLayoutBox(int index, out RmlLayoutBox box, out Vector2 offset)
        {
            bool success = RmlUiNative.RmlUi_Element_CopyLayoutBox(ValidatedHandle, index, out box, out float x, out float y);
            offset = new Vector2(x, y);
            return success;
        }

        public void SetBox(RmlLayoutBox box) => RmlUiNative.RmlUi_Element_SetLayoutBox(ValidatedHandle, box);

        public void AddBox(RmlLayoutBox box, Vector2 offset) =>
            RmlUiNative.RmlUi_Element_AddLayoutBox(ValidatedHandle, box, offset.X, offset.Y);

        public float DensityIndependentPixelRatio =>
            RmlUiNative.RmlUi_ElementUtilities_GetDensityIndependentPixelRatio(ValidatedHandle);

        public RmlLayoutBox BuildBox(Vector2 containingBlock, bool inlineElement = false)
        {
            if (!RmlUiNative.RmlUi_ElementUtilities_BuildBox(ValidatedHandle, containingBlock.X, containingBlock.Y,
                inlineElement, out var box))
                throw new RmlUiException("RmlUi could not build the element's layout box.");
            return box;
        }

        /// <summary>Manually formats an element, such as a non-DOM child of a custom element.</summary>
        public void FormatElement(Vector2 containingBlock) =>
            RmlUiNative.RmlUi_ElementUtilities_FormatElement(ValidatedHandle, containingBlock.X, containingBlock.Y);

        /// <summary>Gets projected bounds. Auto includes the border box and ink overflow.</summary>
        public bool TryGetBoundingBox(out RmlElementBounds bounds, RmlBoxArea area = RmlBoxArea.Auto)
        {
            bool found = RmlUiNative.RmlUi_ElementUtilities_GetBoundingBox(ValidatedHandle, area,
                out float left, out float top, out float right, out float bottom);
            bounds = found ? new RmlElementBounds(left, top, right, bottom) : default;
            return found;
        }

        /// <summary>Sizes and positions the element relative to its parent. Returns false for a parentless element.</summary>
        public bool PositionElement(Vector2 offset, RmlPositionAnchor anchor) =>
            RmlUiNative.RmlUi_ElementUtilities_PositionElement(ValidatedHandle, offset.X, offset.Y, anchor);

        /// <summary>Measures text using this element's font and shaping properties.</summary>
        public int GetStringWidth(string text, Rune previousCharacter = default)
        {
            ArgumentNullException.ThrowIfNull(text);
            return RmlUiNative.RmlUi_ElementUtilities_GetStringWidth(ValidatedHandle, text,
                (nuint)Encoding.UTF8.GetByteCount(text), (uint)previousCharacter.Value);
        }

        /// <summary>Submits the element's accumulated transform to its context's renderer.</summary>
        public bool ApplyTransform() => RmlUiNative.RmlUi_ElementUtilities_ApplyTransform(ValidatedHandle);

        /// <summary>Gets the rectangular scissor region in window coordinates, when present.</summary>
        public bool TryGetClippingRegion(out System.Drawing.Rectangle region, bool forceClipSelf = false)
        {
            bool found = RmlUiNative.RmlUi_ElementUtilities_GetClippingRegion(ValidatedHandle, forceClipSelf,
                out int x, out int y, out int width, out int height);
            region = found ? new System.Drawing.Rectangle(x, y, width, height) : default;
            return found;
        }

        /// <summary>Applies the element's scissor region and clip masks to its context's renderer.</summary>
        public bool SetClippingRegion(bool forceClipSelf = false) =>
            RmlUiNative.RmlUi_ElementUtilities_SetClippingRegion(ValidatedHandle, forceClipSelf);

        /// <summary>Creates data views and controllers for binding attributes on this element.</summary>
        public bool ApplyDataViewsControllers() =>
            RmlUiNative.RmlUi_ElementUtilities_ApplyDataViewsControllers(ValidatedHandle);
    }
}
