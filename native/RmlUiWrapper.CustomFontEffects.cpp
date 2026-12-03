#include "FontEngineBridge.h"
#include "InteropExceptions.h"

#include <RmlUi/Core/Factory.h>
#include <RmlUi/Core/FontEffect.h>
#include <RmlUi/Core/FontEffectInstancer.h>
#include <RmlUi/Core/PropertyDefinition.h>

namespace {
RmlUiGlyphBitmap BorrowGlyph(const Rml::FontGlyph& glyph) {
    const auto dimensions = glyph.bitmap_dimensions;
    const size_t channels = glyph.color_format == Rml::ColorFormat::A8 ? 1 : 4;
    const size_t length = glyph.bitmap_data && dimensions.x > 0 && dimensions.y > 0
        ? static_cast<size_t>(dimensions.x) * dimensions.y * channels : 0;
    return {glyph.bitmap_data, length, dimensions.x, dimensions.y, glyph.bearing.x, glyph.bearing.y,
        glyph.advance, static_cast<int>(glyph.color_format)};
}

class ManagedFontEffect final : public Rml::FontEffect {
public:
    ManagedFontEffect(RmlUiFontEffectRelease release, RmlUiFontEffectMeasure measure, RmlUiFontEffectGenerate generate)
        : release(release), measure(measure), generate(generate) {}

    ~ManagedFontEffect() override {
        if (instance) release(instance);
    }

    void Configure(void* handle, uint32_t rgba, int layer, bool unique_texture) {
        instance = handle;
        unique = unique_texture;
        SetColour({static_cast<uint8_t>(rgba), static_cast<uint8_t>(rgba >> 8),
            static_cast<uint8_t>(rgba >> 16), static_cast<uint8_t>(rgba >> 24)});
        SetLayer(layer == 1 ? Layer::Front : Layer::Back);
    }

    bool HasUniqueTexture() const override { return unique; }

    bool GetGlyphMetrics(Rml::Vector2i& origin, Rml::Vector2i& dimensions, const Rml::FontGlyph& glyph) const override {
        const auto input = BorrowGlyph(glyph);
        RmlUiGlyphEffectMetrics output{origin.x, origin.y, dimensions.x, dimensions.y};
        if (!measure(instance, &input, &output) || output.width < 0 || output.height < 0) return false;
        origin = {output.x, output.y};
        dimensions = {output.width, output.height};
        return true;
    }

    void GenerateGlyphTexture(Rml::byte* destination, Rml::Vector2i dimensions, int stride, const Rml::FontGlyph& glyph) const override {
        const auto input = BorrowGlyph(glyph);
        generate(instance, &input, destination, dimensions.x, dimensions.y, stride);
    }

private:
    void* instance = nullptr;
    bool unique = false;
    RmlUiFontEffectRelease release;
    RmlUiFontEffectMeasure measure;
    RmlUiFontEffectGenerate generate;
};

class ManagedFontEffectInstancer final : public Rml::FontEffectInstancer {
public:
    ManagedFontEffectInstancer(RmlUiFontEffectCreate create, RmlUiFontEffectRelease release,
        RmlUiFontEffectMeasure measure, RmlUiFontEffectGenerate generate)
        : create(create), release(release), measure(measure), generate(generate) {
        value_id = RegisterProperty("value", Rml::String()).AddParser("string").GetId();
        RegisterShorthand("font-effect", "value", Rml::ShorthandType::FallThrough);
    }

    Rml::SharedPtr<Rml::FontEffect> InstanceFontEffect(const Rml::String& name, const Rml::PropertyDictionary& properties) override {
        const auto* property = properties.GetProperty(value_id);
        const auto arguments = property ? property->Get<Rml::String>() : Rml::String();
        auto result = std::make_shared<ManagedFontEffect>(release, measure, generate);
        uint32_t color = 0;
        int layer = 0, unique = 0;
        void* instance = create(name.c_str(), arguments.c_str(), &color, &layer, &unique);
        if (!instance) return {};
        result->Configure(instance, color, layer, unique != 0);
        return result;
    }

private:
    Rml::PropertyId value_id;
    RmlUiFontEffectCreate create;
    RmlUiFontEffectRelease release;
    RmlUiFontEffectMeasure measure;
    RmlUiFontEffectGenerate generate;
};

std::vector<std::unique_ptr<ManagedFontEffectInstancer>> instancers;
}

void ClearManagedFontEffects() {
    instancers.clear();
}

bool RmlUi_RegisterFontEffect(const char* name, RmlUiFontEffectCreate create, RmlUiFontEffectRelease release,
    RmlUiFontEffectMeasure measure, RmlUiFontEffectGenerate generate) {
    RMLUI_TRY
    if (!name || !*name || !create || !release || !measure || !generate || !RmlUi_Initialise()) return false;
    auto instancer = std::make_unique<ManagedFontEffectInstancer>(create, release, measure, generate);
    auto* registered = instancer.get();
    instancers.push_back(std::move(instancer));
    try {
        Rml::Factory::RegisterFontEffectInstancer(name, registered);
    } catch (...) {
        instancers.pop_back();
        throw;
    }
    return true;
    RMLUI_CATCH_RET(false)
}
