#include "RmlUiWrapper.h"
#include "InteropExceptions.h"

#include <RmlUi/Core/Box.h>
#include <RmlUi/Core/Element.h>
#include <RmlUi/Core/ElementUtilities.h>
#include <RmlUi/Core/Geometry.h>

namespace {
RmlUiBoxEdges ReadEdges(const Rml::Box& box, Rml::BoxArea area) {
    return {box.GetEdge(area, Rml::BoxEdge::Top), box.GetEdge(area, Rml::BoxEdge::Right),
        box.GetEdge(area, Rml::BoxEdge::Bottom), box.GetEdge(area, Rml::BoxEdge::Left)};
}

void WriteEdges(Rml::Box& box, Rml::BoxArea area, const RmlUiBoxEdges& edges) {
    box.SetEdge(area, Rml::BoxEdge::Top, edges.top);
    box.SetEdge(area, Rml::BoxEdge::Right, edges.right);
    box.SetEdge(area, Rml::BoxEdge::Bottom, edges.bottom);
    box.SetEdge(area, Rml::BoxEdge::Left, edges.left);
}

Rml::Box MakeBox(const RmlUiLayoutBox& source) {
    Rml::Box box(Rml::Vector2f(source.width, source.height));
    WriteEdges(box, Rml::BoxArea::Margin, source.margin);
    WriteEdges(box, Rml::BoxArea::Border, source.border);
    WriteEdges(box, Rml::BoxArea::Padding, source.padding);
    return box;
}

RmlUiLayoutBox ReadBox(const Rml::Box& source) {
    const auto size = source.GetSize();
    return {size.x, size.y, ReadEdges(source, Rml::BoxArea::Margin), ReadEdges(source, Rml::BoxArea::Border),
        ReadEdges(source, Rml::BoxArea::Padding)};
}
}

bool RmlUi_Element_CopyLayoutBox(void* element, int index, RmlUiLayoutBox* box, float* x, float* y) {
    RMLUI_TRY
    if (!element || !box || !x || !y || index < 0) return false;
    auto* target = static_cast<Rml::Element*>(element);
    if (index >= target->GetNumBoxes()) return false;
    Rml::Vector2f offset{};
    const auto& source = target->GetBox(index, offset);
    *box = ReadBox(source);
    *x = offset.x;
    *y = offset.y;
    return true;
    RMLUI_CATCH_RET(false)
}

void RmlUi_Element_SetLayoutBox(void* element, const RmlUiLayoutBox* box) {
    RMLUI_TRY
    if (element && box) static_cast<Rml::Element*>(element)->SetBox(MakeBox(*box));
    RMLUI_CATCH_VOID
}

void RmlUi_Element_AddLayoutBox(void* element, const RmlUiLayoutBox* box, float x, float y) {
    RMLUI_TRY
    if (element && box) static_cast<Rml::Element*>(element)->AddBox(MakeBox(*box), {x, y});
    RMLUI_CATCH_VOID
}

bool RmlUi_ElementUtilities_BuildBox(void* element, float width, float height, bool inline_element, RmlUiLayoutBox* output) {
    RMLUI_TRY
    if (!element || !output) return false;
    Rml::Box box;
    Rml::ElementUtilities::BuildBox(box, {width, height}, static_cast<Rml::Element*>(element), inline_element);
    *output = ReadBox(box);
    return true;
    RMLUI_CATCH_RET(false)
}

void RmlUi_ElementUtilities_FormatElement(void* element, float width, float height) {
    RMLUI_TRY
    if (element) Rml::ElementUtilities::FormatElement(static_cast<Rml::Element*>(element), {width, height});
    RMLUI_CATCH_VOID
}

bool RmlUi_ElementUtilities_GetBoundingBox(void* element, int area, float* left, float* top, float* right, float* bottom) {
    RMLUI_TRY
    const auto box_area = static_cast<Rml::BoxArea>(area);
    if (!element || !left || !top || !right || !bottom || box_area < Rml::BoxArea::Margin || box_area > Rml::BoxArea::Auto)
        return false;
    Rml::Rectanglef rect;
    if (!Rml::ElementUtilities::GetBoundingBox(rect, static_cast<Rml::Element*>(element), box_area)) return false;
    *left = rect.Left();
    *top = rect.Top();
    *right = rect.Right();
    *bottom = rect.Bottom();
    return true;
    RMLUI_CATCH_RET(false)
}

float RmlUi_ElementUtilities_GetDensityIndependentPixelRatio(void* element) {
    RMLUI_TRY
    return element ? Rml::ElementUtilities::GetDensityIndependentPixelRatio(static_cast<Rml::Element*>(element)) : 1.f;
    RMLUI_CATCH_RET(1.f)
}

bool RmlUi_ElementUtilities_PositionElement(void* element, float x, float y, int anchor) {
    RMLUI_TRY
    return element && Rml::ElementUtilities::PositionElement(static_cast<Rml::Element*>(element), {x, y},
        static_cast<Rml::ElementUtilities::PositionAnchor>(anchor));
    RMLUI_CATCH_RET(false)
}

int RmlUi_ElementUtilities_GetStringWidth(void* element, const char* text, size_t length, uint32_t previous) {
    RMLUI_TRY
    if (!element || !text) return 0;
    return Rml::ElementUtilities::GetStringWidth(static_cast<Rml::Element*>(element),
        Rml::StringView(text, text + length), static_cast<Rml::Character>(previous));
    RMLUI_CATCH_RET(0)
}

bool RmlUi_ElementUtilities_ApplyTransform(void* element) {
    RMLUI_TRY
    return element && Rml::ElementUtilities::ApplyTransform(*static_cast<Rml::Element*>(element));
    RMLUI_CATCH_RET(false)
}

bool RmlUi_ElementUtilities_GetClippingRegion(void* element, bool force_self, int* x, int* y, int* width, int* height) {
    RMLUI_TRY
    if (!element || !x || !y || !width || !height) return false;
    Rml::Rectanglei region;
    if (!Rml::ElementUtilities::GetClippingRegion(static_cast<Rml::Element*>(element), region, nullptr, force_self))
        return false;
    *x = region.Left();
    *y = region.Top();
    *width = region.Width();
    *height = region.Height();
    return true;
    RMLUI_CATCH_RET(false)
}

bool RmlUi_ElementUtilities_SetClippingRegion(void* element, bool force_self) {
    RMLUI_TRY
    return element && Rml::ElementUtilities::SetClippingRegion(static_cast<Rml::Element*>(element), force_self);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_ElementUtilities_CopyClipping(void* element, bool force_self, bool* has_region,
    int* x, int* y, int* width, int* height, RmlUiClipMaskSnapshotCallback callback) {
    RMLUI_TRY
    if (!element || !has_region || !x || !y || !width || !height || !callback) return false;
    Rml::Rectanglei region;
    Rml::ClipMaskGeometryList masks;
    *has_region = Rml::ElementUtilities::GetClippingRegion(static_cast<Rml::Element*>(element), region, &masks, force_self);
    if (*has_region) {
        *x = region.Left();
        *y = region.Top();
        *width = region.Width();
        *height = region.Height();
    }
    for (const auto& mask : masks) {
        if (!mask.geometry) continue;
        const auto& mesh = mask.geometry->GetMesh();
        callback(static_cast<int>(mask.operation), mask.absolute_offset.x, mask.absolute_offset.y,
            mask.transform ? mask.transform->data() : nullptr,
            mesh.vertices.data(), static_cast<int>(mesh.vertices.size()),
            mesh.indices.data(), static_cast<int>(mesh.indices.size()));
    }
    return true;
    RMLUI_CATCH_RET(false)
}

bool RmlUi_ElementUtilities_ApplyDataViewsControllers(void* element) {
    RMLUI_TRY
    return element && Rml::ElementUtilities::ApplyDataViewsControllers(static_cast<Rml::Element*>(element));
    RMLUI_CATCH_RET(false)
}
