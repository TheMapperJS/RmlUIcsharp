#include "FontEngineBridge.h"
#include "InteropExceptions.h"
#include <RmlUi/Core/Core.h>
#include <RmlUi/Core/FontEngineInterface.h>
#include <RmlUi/Core/RenderManager.h>
#include <RmlUi/Core/StringUtilities.h>
#include <limits>
#include <unordered_map>

namespace {
enum Operation { Init, Finish, LoadFile, LoadMemory, FindFace, Effects, Metrics, Measure, Generate, Version, Release };

using Atlas = std::unordered_map<uintptr_t, Rml::CallbackTextureSource>;

struct MeshOutput {
    Rml::RenderManager& manager;
    Rml::TexturedMeshList& meshes;
    Atlas& atlas;
};

class ManagedFontEngine final : public Rml::FontEngineInterface {
public:
    RmlUiFontEngineCallback callback = nullptr;

    void Initialize() override { Call(Init); }
    void Shutdown() override {
        atlas.clear();
        metrics.clear();
        Call(Finish);
    }
    void ReleaseFontResources() override {
        atlas.clear();
        metrics.clear();
        Call(Release);
    }

    bool LoadFontFace(const Rml::String& file, int face, bool fallback, Rml::Style::FontWeight weight) override {
        RmlUiFontRequest request = FontRequest(nullptr, Rml::Style::FontStyle::Normal, weight, face, fallback);
        request.path = file.c_str();
        return Call(LoadFile, request) != 0;
    }

    bool LoadFontFace(const Rml::String& file, int face, const Rml::String& family, Rml::Style::FontStyle style,
        Rml::Style::FontWeight weight, bool fallback) override {
        auto request = FontRequest(family.c_str(), style, weight, face, fallback);
        request.path = file.c_str();
        return Call(LoadFile, request) != 0;
    }

    bool LoadFontFace(Rml::Span<const Rml::byte> data, int face, const Rml::String& family, Rml::Style::FontStyle style,
        Rml::Style::FontWeight weight, bool fallback) override {
        auto request = FontRequest(family.c_str(), style, weight, face, fallback);
        request.bytes = data.data();
        request.length = data.size();
        return Call(LoadMemory, request) != 0;
    }

    Rml::FontFaceHandle GetFontFaceHandle(const Rml::String& family, Rml::Style::FontStyle style,
        Rml::Style::FontWeight weight, int size) override {
        auto request = FontRequest(family.c_str(), style, weight, 0, false);
        request.size = size;
        return Call(FindFace, request);
    }

    Rml::FontEffectsHandle PrepareFontEffects(Rml::FontFaceHandle face, const Rml::FontEffectList& effects) override {
        RmlUiFontRequest request{};
        request.face = face;
        request.font_effects = &effects;
        request.effect_count = static_cast<int>(effects.size());
        return Call(Effects, request);
    }

    const Rml::FontMetrics& GetFontMetrics(Rml::FontFaceHandle face) override {
        RmlUiFontMetrics result{};
        RmlUiFontRequest request{};
        request.face = face;
        request.output = &result;
        Call(Metrics, request);
        auto& face_metrics = metrics[face];
        face_metrics = {result.size, result.ascent, result.descent, result.line_spacing, result.x_height,
            result.underline_position, result.underline_thickness, result.has_ellipsis != 0};
        return face_metrics;
    }

    int GetStringWidth(Rml::FontFaceHandle face, Rml::StringView text, const Rml::TextShapingContext& shaping,
        Rml::Character prior) override {
        auto request = TextRequest(face, text, shaping);
        request.prior_character = static_cast<uint32_t>(prior);
        return static_cast<int>(Call(Measure, request));
    }

    int GenerateString(Rml::RenderManager& manager, Rml::FontFaceHandle face, Rml::FontEffectsHandle effects,
        Rml::StringView text, Rml::Vector2f position, Rml::ColourbPremultiplied color, float opacity,
        const Rml::TextShapingContext& shaping, Rml::TexturedMeshList& meshes) override {
        auto request = TextRequest(face, text, shaping);
        request.effects = effects;
        request.x = position.x;
        request.y = position.y;
        request.opacity = opacity;
        request.rgba = static_cast<uint32_t>(color.red) | (static_cast<uint32_t>(color.green) << 8)
            | (static_cast<uint32_t>(color.blue) << 16) | (static_cast<uint32_t>(color.alpha) << 24);
        MeshOutput output{manager, meshes, atlas};
        request.output = &output;
        return static_cast<int>(Call(Generate, request));
    }

    int GetVersion(Rml::FontFaceHandle face) override {
        RmlUiFontRequest request{};
        request.face = face;
        return static_cast<int>(Call(Version, request));
    }

private:
    std::unordered_map<Rml::FontFaceHandle, Rml::FontMetrics> metrics;
    Atlas atlas;

    uintptr_t Call(Operation operation, RmlUiFontRequest request = {}) const {
        request.operation = operation;
        return callback ? callback(&request) : 0;
    }

    static RmlUiFontRequest FontRequest(const char* family, Rml::Style::FontStyle style, Rml::Style::FontWeight weight,
        int face_index, bool fallback) {
        RmlUiFontRequest request{};
        request.family = family;
        request.face_index = face_index;
        request.style = static_cast<int>(style);
        request.weight = static_cast<int>(weight);
        request.fallback = fallback;
        return request;
    }

    static RmlUiFontRequest TextRequest(Rml::FontFaceHandle face, Rml::StringView text, const Rml::TextShapingContext& shaping) {
        RmlUiFontRequest request{};
        request.face = face;
        request.bytes = reinterpret_cast<const uint8_t*>(text.begin());
        request.length = text.size();
        request.language = shaping.language.c_str();
        request.direction = static_cast<int>(shaping.text_direction);
        request.kerning = static_cast<int>(shaping.font_kerning);
        request.letter_spacing = shaping.letter_spacing;
        return request;
    }
};

ManagedFontEngine font_engine;
}

bool ConfigureManagedFontEngine(RmlUiFontEngineCallback callback) {
    font_engine.callback = callback;
    return true;
}

void PrepareManagedFontEngine() {
    Rml::SetFontEngineInterface(font_engine.callback ? &font_engine : nullptr);
}

const void* RmlUi_GetFontEffect(const void* effects, int index) {
    if (!effects || index < 0) return nullptr;
    const auto& list = *static_cast<const Rml::FontEffectList*>(effects);
    return static_cast<size_t>(index) < list.size() ? list[index].get() : nullptr;
}

bool RmlUi_FontMesh_Add(void* output, const Rml::Vertex* vertices, int vertex_count, const int* indices, int index_count,
    const char* texture_path, uintptr_t texture_key, const uint8_t* pixels, int width, int height) {
    RMLUI_TRY
    if (!output || !vertices || !indices || vertex_count <= 0 || index_count <= 0 || index_count % 3 != 0) return false;
    for (int i = 0; i < index_count; ++i)
        if (indices[i] < 0 || indices[i] >= vertex_count) return false;
    auto& sink = *static_cast<MeshOutput*>(output);
    Rml::TexturedMesh mesh;
    mesh.mesh.vertices.assign(vertices, vertices + vertex_count);
    mesh.mesh.indices.assign(indices, indices + index_count);
    if (texture_path && *texture_path)
        mesh.texture = sink.manager.LoadTexture(texture_path);
    else if (texture_key) {
        auto entry = sink.atlas.find(texture_key);
        if (entry == sink.atlas.end()) {
            if (!pixels || width <= 0 || height <= 0) return false;
            if (static_cast<size_t>(width) > std::numeric_limits<size_t>::max() / 4 / static_cast<size_t>(height))
                return false;
            const size_t length = static_cast<size_t>(width) * static_cast<size_t>(height) * 4;
            Rml::Vector<Rml::byte> copy(pixels, pixels + length);
            Rml::CallbackTextureSource source([copy = std::move(copy), width, height](const Rml::CallbackTextureInterface& texture) {
                return texture.GenerateTexture({copy.data(), copy.size()}, {width, height});
            });
            entry = sink.atlas.emplace(texture_key, std::move(source)).first;
        }
        mesh.texture = entry->second.GetTexture(sink.manager);
    }
    sink.meshes.push_back(std::move(mesh));
    return true;
    RMLUI_CATCH_RET(false)
}
