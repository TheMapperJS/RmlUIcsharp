#include "RmlUiWrapper.h"
#include "InteropExceptions.h"

#include <RmlUi/Core/Element.h>
#include <RmlUi/Core/Mesh.h>
#include <RmlUi/Core/MeshUtilities.h>

namespace {
RmlUiRenderBoxData ReadBox(const Rml::RenderBox& box) {
    const auto size = box.GetFillSize();
    const auto offset = box.GetBorderOffset();
    const auto border = box.GetBorderWidths();
    const auto radius = box.GetBorderRadius();
    return {size.x, size.y, offset.x, offset.y, {border[0], border[1], border[2], border[3]},
        radius[0], radius[1], radius[2], radius[3]};
}

Rml::RenderBox MakeBox(const RmlUiRenderBoxData& data) {
    return {{data.width, data.height}, {data.border_x, data.border_y},
        {data.border.top, data.border.right, data.border.bottom, data.border.left},
        {data.top_left, data.top_right, data.bottom_right, data.bottom_left}};
}

Rml::ColourbPremultiplied ReadColor(uint32_t rgba) {
    return {static_cast<uint8_t>(rgba), static_cast<uint8_t>(rgba >> 8),
        static_cast<uint8_t>(rgba >> 16), static_cast<uint8_t>(rgba >> 24)};
}

template <typename Generator>
bool GenerateMesh(RmlUiMeshSnapshotCallback result, Generator generate) {
    RMLUI_TRY
    if (!result) return false;
    Rml::Mesh mesh;
    generate(mesh);
    result(mesh.vertices.data(), static_cast<int>(mesh.vertices.size()), mesh.indices.data(), static_cast<int>(mesh.indices.size()));
    return true;
    RMLUI_CATCH_RET(false)
}
}

bool RmlUi_Element_CopyRenderBox(void* element, int fill_area, int index, RmlUiRenderBoxData* output) {
    RMLUI_TRY
    const auto area = static_cast<Rml::BoxArea>(fill_area);
    if (!element || !output || area < Rml::BoxArea::Border || area > Rml::BoxArea::Content || index < 0)
        return false;
    auto* target = static_cast<Rml::Element*>(element);
    if (index >= target->GetNumBoxes()) return false;
    *output = ReadBox(target->GetRenderBox(area, index));
    return true;
    RMLUI_CATCH_RET(false)
}

bool RmlUi_RenderBox_Read(const void* box, RmlUiRenderBoxData* output) {
    if (!box || !output) return false;
    *output = ReadBox(*static_cast<const Rml::RenderBox*>(box));
    return true;
}

bool RmlUi_RenderBox_Write(void* box, const RmlUiRenderBoxData* data) {
    if (!box || !data) return false;
    *static_cast<Rml::RenderBox*>(box) = MakeBox(*data);
    return true;
}

bool RmlUi_RenderBox_GenerateMesh(const RmlUiRenderBoxData* data, uint32_t background,
    uint32_t top, uint32_t right, uint32_t bottom, uint32_t left, RmlUiMeshSnapshotCallback result) {
    if (!data) return false;
    const Rml::ColourbPremultiplied border[] = {ReadColor(top), ReadColor(right), ReadColor(bottom), ReadColor(left)};
    return GenerateMesh(result, [&](Rml::Mesh& mesh) {
        Rml::MeshUtilities::GenerateBackgroundBorder(mesh, MakeBox(*data), ReadColor(background), border);
    });
}

bool RmlUi_MeshUtilities_GenerateQuad(float x, float y, float width, float height,
    uint32_t color, RmlUiMeshSnapshotCallback result) {
    return GenerateMesh(result, [&](Rml::Mesh& mesh) {
        Rml::MeshUtilities::GenerateQuad(mesh, {x, y}, {width, height}, ReadColor(color));
    });
}

bool RmlUi_MeshUtilities_GenerateTexturedQuad(float x, float y, float width, float height,
    uint32_t color, float u0, float v0, float u1, float v1, RmlUiMeshSnapshotCallback result) {
    return GenerateMesh(result, [&](Rml::Mesh& mesh) {
        Rml::MeshUtilities::GenerateQuad(mesh, {x, y}, {width, height}, ReadColor(color), {u0, v0}, {u1, v1});
    });
}

bool RmlUi_MeshUtilities_GenerateLine(float x, float y, float width, float height,
    uint32_t color, RmlUiMeshSnapshotCallback result) {
    return GenerateMesh(result, [&](Rml::Mesh& mesh) {
        Rml::MeshUtilities::GenerateLine(mesh, {x, y}, {width, height}, ReadColor(color));
    });
}

bool RmlUi_MeshUtilities_GenerateBackground(const RmlUiRenderBoxData* data, uint32_t color,
    RmlUiMeshSnapshotCallback result) {
    if (!data) return false;
    return GenerateMesh(result, [&](Rml::Mesh& mesh) {
        Rml::MeshUtilities::GenerateBackground(mesh, MakeBox(*data), ReadColor(color));
    });
}
