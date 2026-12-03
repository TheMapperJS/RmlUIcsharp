#include "RmlUiWrapper.h"
#include "InteropExceptions.h"

#include <RmlUi/Core/FontEffect.h>
#include <limits>

namespace {
bool PopulateGlyph(Rml::FontGlyph& glyph, const RmlUiGlyphBitmap& input) {
    if (input.width <= 0 || input.height <= 0 || !input.bitmap) return false;
    const auto format = static_cast<Rml::ColorFormat>(input.format);
    if (format != Rml::ColorFormat::A8 && format != Rml::ColorFormat::RGBA8) return false;
    const size_t bytes_per_pixel = format == Rml::ColorFormat::A8 ? 1 : 4;
    if (static_cast<size_t>(input.width) > static_cast<size_t>(std::numeric_limits<int>::max()) / input.height / bytes_per_pixel)
        return false;
    const size_t required = static_cast<size_t>(input.width) * input.height * bytes_per_pixel;
    if (input.length < required) return false;
    glyph.bearing = {input.bearing_x, input.bearing_y};
    glyph.advance = input.advance;
    glyph.bitmap_data = input.bitmap;
    glyph.bitmap_dimensions = {input.width, input.height};
    glyph.color_format = format;
    return true;
}

bool MeasureGlyph(const Rml::FontEffect& effect, const Rml::FontGlyph& glyph, RmlUiGlyphEffectMetrics& result) {
    Rml::Vector2i origin{};
    auto dimensions = glyph.bitmap_dimensions;
    if (!effect.GetGlyphMetrics(origin, dimensions, glyph)) return false;
    result = {origin.x, origin.y, dimensions.x, dimensions.y};
    return true;
}
}

bool RmlUi_FontEffect_GetInfo(const void* effect, uint32_t* rgba, int* layer, size_t* fingerprint, bool* unique_texture) {
    RMLUI_TRY
    if (!effect || !rgba || !layer || !fingerprint || !unique_texture) return false;
    const auto& font_effect = *static_cast<const Rml::FontEffect*>(effect);
    const auto color = font_effect.GetColour();
    *rgba = static_cast<uint32_t>(color.red) | (static_cast<uint32_t>(color.green) << 8)
        | (static_cast<uint32_t>(color.blue) << 16) | (static_cast<uint32_t>(color.alpha) << 24);
    *layer = static_cast<int>(font_effect.GetLayer());
    *fingerprint = font_effect.GetFingerprint();
    *unique_texture = font_effect.HasUniqueTexture();
    return true;
    RMLUI_CATCH_RET(false)
}

bool RmlUi_FontEffect_GetGlyphMetrics(const void* effect, const RmlUiGlyphBitmap* input, RmlUiGlyphEffectMetrics* result) {
    RMLUI_TRY
    if (!effect || !input || !result) return false;
    Rml::FontGlyph glyph;
    return PopulateGlyph(glyph, *input) && MeasureGlyph(*static_cast<const Rml::FontEffect*>(effect), glyph, *result);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_FontEffect_GenerateGlyphTexture(const void* effect, const RmlUiGlyphBitmap* input,
    uint8_t* destination, size_t length, int stride, RmlUiGlyphEffectMetrics* result) {
    RMLUI_TRY
    if (!effect || !input || !destination || !result || stride <= 0) return false;
    const auto& font_effect = *static_cast<const Rml::FontEffect*>(effect);
    Rml::FontGlyph glyph;
    if (!font_effect.HasUniqueTexture() || !PopulateGlyph(glyph, *input) || !MeasureGlyph(font_effect, glyph, *result)) return false;
    if (result->width <= 0 || result->height <= 0 || result->width > stride / 4) return false;
    // The effect receives a byte stride. Constrain its integer offsets as well as the supplied buffer.
    if (result->height > std::numeric_limits<int>::max() / stride) return false;
    const size_t needed = static_cast<size_t>(result->height - 1) * stride + static_cast<size_t>(result->width) * 4;
    if (length < needed) return false;
    font_effect.GenerateGlyphTexture(destination, {result->width, result->height}, stride, glyph);
    return true;
    RMLUI_CATCH_RET(false)
}
