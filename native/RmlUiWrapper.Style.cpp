#include "RmlUiWrapper.h"
#include "InteropExceptions.h"
#include "PropertyStorage.h"

#include <RmlUi/Core/Element.h>
#include <RmlUi/Core/DecorationTypes.h>
#include <RmlUi/Core/PropertyDictionary.h>
#include <RmlUi/Core/StyleSheetSpecification.h>
#include <RmlUi/Core/StyleSheetTypes.h>
#include <RmlUi/Core/Transform.h>
#include <mutex>
#include <type_traits>
#include <unordered_map>

namespace {
std::mutex properties_mutex;
std::unordered_map<uintptr_t, StoredProperty> properties;
uintptr_t next_property_handle = 1;
bool properties_enabled = false;

// Tokens are never reused, including across RmlUi restarts. SafeHandles from a
// prior runtime therefore cannot refer to properties allocated by a new one.
void* StoreProperty(Rml::PropertyId id, const Rml::Property& property) {
    std::lock_guard<std::mutex> lock(properties_mutex);
    if (!properties_enabled || next_property_handle == 0) return nullptr;
    const uintptr_t handle = next_property_handle++;
    properties.emplace(handle, StoredProperty{id, property});
    return reinterpret_cast<void*>(handle);
}
}

void EnablePropertyStorage() {
    std::lock_guard<std::mutex> lock(properties_mutex);
    properties_enabled = true;
}

void ClearPropertyStorage() {
    std::lock_guard<std::mutex> lock(properties_mutex);
    properties_enabled = false;
    properties.clear();
}

std::optional<StoredProperty> CopyStoredProperty(void* handle) {
    std::lock_guard<std::mutex> lock(properties_mutex);
    const auto entry = properties.find(reinterpret_cast<uintptr_t>(handle));
    if (entry == properties.end()) return std::nullopt;
    return entry->second;
}

bool RmlUi_Property_ParseDeclaration(const char* name, const char* value, RmlUiParsedPropertyCallback callback) {
    RMLUI_TRY
    if (!name || !value || !callback || !properties_enabled) return false;
    Rml::PropertyDictionary parsed;
    if (!Rml::StyleSheetSpecification::ParsePropertyDeclaration(parsed, name, value)) return false;
    for (const auto& [id, property] : parsed.GetProperties()) {
        void* handle = StoreProperty(id, property);
        if (!handle) return false;
        if (!callback(handle, static_cast<uint8_t>(id))) {
            RmlUi_Property_Destroy(handle);
            return false;
        }
    }
    return true;
    RMLUI_CATCH_RET(false)
}

const char* RmlUi_Property_GetName(void* property) {
    RMLUI_TRY
    const auto entry = CopyStoredProperty(property);
    if (!entry) return nullptr;
    static thread_local Rml::String text;
    text = Rml::StyleSheetSpecification::GetPropertyName(entry->id);
    return text.c_str();
    RMLUI_CATCH_RET(nullptr)
}

void* RmlUi_Property_Parse(const char* name, const char* value, uint8_t* property_id) {
    RMLUI_TRY
    if (!name || !value || !property_id || !properties_enabled) return nullptr;
    const auto id = Rml::StyleSheetSpecification::GetPropertyId(name);
    if (id == Rml::PropertyId::Invalid) return nullptr;
    Rml::PropertyDictionary parsed;
    if (!Rml::StyleSheetSpecification::ParsePropertyDeclaration(parsed, name, value)) return nullptr;
    const auto* property = parsed.GetProperty(id);
    if (!property) return nullptr;
    *property_id = static_cast<uint8_t>(id);
    return StoreProperty(id, *property);
    RMLUI_CATCH_RET(nullptr)
}

void RmlUi_Property_Destroy(void* property) {
    std::lock_guard<std::mutex> lock(properties_mutex);
    properties.erase(reinterpret_cast<uintptr_t>(property));
}

const char* RmlUi_Property_ToString(void* property) {
    RMLUI_TRY
    const auto entry = CopyStoredProperty(property);
    if (!entry) return nullptr;
    static thread_local Rml::String text;
    text = entry->value.ToString();
    return text.c_str();
    RMLUI_CATCH_RET(nullptr)
}

bool RmlUi_Property_GetNumericValue(void* property, float* number, int* unit) {
    RMLUI_TRY
    const auto entry = CopyStoredProperty(property);
    if (!entry || !number || !unit) return false;
    const auto value = entry->value.GetNumericValue();
    *number = value.number;
    *unit = static_cast<int>(value.unit);
    return true;
    RMLUI_CATCH_RET(false)
}

int RmlUi_Property_CopyBoxShadows(void* property, RmlUiBoxShadowCallback callback) {
    RMLUI_TRY
    const auto entry = CopyStoredProperty(property);
    if (!entry || !callback) return -1;
    const auto& value = entry->value.value;
    if (value.GetType() != Rml::Variant::BOXSHADOWLIST) return 0;
    const auto length = [](const Rml::NumericValue& part) -> RmlUiShadowLength {
        return {part.number, static_cast<uint32_t>(part.unit)};
    };
    for (const auto& shadow : value.GetReference<Rml::BoxShadowList>()) {
        const auto& color = shadow.color;
        const RmlUiBoxShadow snapshot{length(shadow.offset_x), length(shadow.offset_y),
            length(shadow.blur_radius), length(shadow.spread_distance),
            color.red, color.green, color.blue, color.alpha, shadow.inset ? 1 : 0};
        callback(&snapshot);
    }
    return 1;
    RMLUI_CATCH_RET(-1)
}

int RmlUi_Property_CopyStyleEffects(void* property, RmlUiStyleEffectCallback effect,
    RmlUiStyleEffectArgumentCallback argument) {
    RMLUI_TRY
    const auto entry = CopyStoredProperty(property);
    if (!entry || !effect || !argument) return -1;
    const auto emit_arguments = [argument](const Rml::PropertyDictionary& properties) {
        for (const auto& [id, property] : properties.GetProperties()) {
            const auto text = property.ToString();
            argument(static_cast<uint8_t>(id), text.c_str(), static_cast<uint32_t>(property.unit));
        }
    };
    const auto& value = entry->value.value;
    if (value.GetType() == Rml::Variant::DECORATORSPTR) {
        if (const auto& decorators = value.GetReference<Rml::DecoratorsPtr>()) {
            for (const auto& decorator : decorators->list) {
                effect(decorator.type.c_str(), static_cast<int>(decorator.paint_area));
                emit_arguments(decorator.properties);
            }
        }
        return 1;
    }
    if (value.GetType() == Rml::Variant::FILTERSPTR) {
        if (const auto& filters = value.GetReference<Rml::FiltersPtr>()) {
            for (const auto& filter : filters->list) {
                effect(filter.type.c_str(), -1);
                emit_arguments(filter.properties);
            }
        }
        return 1;
    }
    return 0;
    RMLUI_CATCH_RET(-1)
}

int RmlUi_Property_CopyAnimations(void* property, RmlUiAnimationSnapshotCallback callback) {
    RMLUI_TRY
    const auto entry = CopyStoredProperty(property);
    if (!entry || !callback) return -1;
    const auto& value = entry->value.value;
    if (value.GetType() != Rml::Variant::ANIMATIONLIST) return 0;
    for (const auto& animation : value.GetReference<Rml::AnimationList>()) {
        const auto easing = animation.tween.to_string();
        const int flags = (animation.alternate ? 1 : 0) | (animation.paused ? 2 : 0);
        callback(animation.name.c_str(), easing.c_str(), animation.duration, animation.delay, animation.num_iterations, flags);
    }
    return 1;
    RMLUI_CATCH_RET(-1)
}

int RmlUi_Property_CopyTransitions(void* property, int* flags, RmlUiTransitionSnapshotCallback callback) {
    RMLUI_TRY
    const auto entry = CopyStoredProperty(property);
    if (!entry || !flags || !callback) return -1;
    const auto& value = entry->value.value;
    if (value.GetType() != Rml::Variant::TRANSITIONLIST) return 0;
    const auto& list = value.GetReference<Rml::TransitionList>();
    *flags = (list.none ? 1 : 0) | (list.all ? 2 : 0);
    for (const auto& transition : list.transitions) {
        const auto easing = transition.tween.to_string();
        callback(static_cast<uint8_t>(transition.id), easing.c_str(), transition.duration, transition.delay,
            transition.reverse_adjustment_factor);
    }
    return 1;
    RMLUI_CATCH_RET(-1)
}

int RmlUi_Property_CopyTransform(void* property, RmlUiTransformSnapshotCallback callback) {
    RMLUI_TRY
    const auto entry = CopyStoredProperty(property);
    if (!entry || !callback) return -1;
    const auto& value = entry->value.value;
    if (value.GetType() != Rml::Variant::TRANSFORMPTR) return 0;
    const auto& transform = value.GetReference<Rml::TransformPtr>();
    if (!transform) return 1;
    for (const auto& primitive : transform->GetPrimitives()) {
        const auto emit = [&](const auto& parameters, Rml::Unit unit = Rml::Unit::NUMBER, int angle_index = -1) {
            RmlUiTransformParameter output[17];
            int count = 0;
            for (const auto& parameter : parameters) {
                using Parameter = std::decay_t<decltype(parameter)>;
                if constexpr (std::is_same_v<Parameter, Rml::NumericValue>)
                    output[count] = {parameter.number, static_cast<uint32_t>(parameter.unit)};
                else
                    output[count] = {parameter, static_cast<uint32_t>(count == angle_index ? Rml::Unit::RAD : unit)};
                ++count;
            }
            callback(static_cast<int>(primitive.type), output, count);
        };
        using Primitive = Rml::TransformPrimitive;
        switch (primitive.type) {
        case Primitive::MATRIX2D: emit(primitive.matrix_2d.values); break;
        case Primitive::MATRIX3D: emit(primitive.matrix_3d.values); break;
        case Primitive::TRANSLATEX: emit(primitive.translate_x.values); break;
        case Primitive::TRANSLATEY: emit(primitive.translate_y.values); break;
        case Primitive::TRANSLATEZ: emit(primitive.translate_z.values); break;
        case Primitive::TRANSLATE2D: emit(primitive.translate_2d.values); break;
        case Primitive::TRANSLATE3D: emit(primitive.translate_3d.values); break;
        case Primitive::SCALEX: emit(primitive.scale_x.values); break;
        case Primitive::SCALEY: emit(primitive.scale_y.values); break;
        case Primitive::SCALEZ: emit(primitive.scale_z.values); break;
        case Primitive::SCALE2D: emit(primitive.scale_2d.values); break;
        case Primitive::SCALE3D: emit(primitive.scale_3d.values); break;
        case Primitive::ROTATEX: emit(primitive.rotate_x.values, Rml::Unit::RAD); break;
        case Primitive::ROTATEY: emit(primitive.rotate_y.values, Rml::Unit::RAD); break;
        case Primitive::ROTATEZ: emit(primitive.rotate_z.values, Rml::Unit::RAD); break;
        case Primitive::ROTATE2D: emit(primitive.rotate_2d.values, Rml::Unit::RAD); break;
        case Primitive::ROTATE3D: emit(primitive.rotate_3d.values, Rml::Unit::NUMBER, 3); break;
        case Primitive::SKEWX: emit(primitive.skew_x.values, Rml::Unit::RAD); break;
        case Primitive::SKEWY: emit(primitive.skew_y.values, Rml::Unit::RAD); break;
        case Primitive::SKEW2D: emit(primitive.skew_2d.values, Rml::Unit::RAD); break;
        case Primitive::PERSPECTIVE: emit(primitive.perspective.values); break;
        case Primitive::DECOMPOSEDMATRIX4: {
            const auto& m = primitive.decomposed_matrix_4;
            const float parts[] = {m.perspective.x, m.perspective.y, m.perspective.z, m.perspective.w,
                m.quaternion.x, m.quaternion.y, m.quaternion.z, m.quaternion.w,
                m.translation.x, m.translation.y, m.translation.z, m.scale.x, m.scale.y, m.scale.z,
                m.skew.x, m.skew.y, m.skew.z};
            emit(parts);
            break;
        }
        }
    }
    return 1;
    RMLUI_CATCH_RET(-1)
}

void* RmlUi_Element_CopyProperty(void* element, uint8_t property_id, bool local) {
    RMLUI_TRY
    if (!element || !properties_enabled) return nullptr;
    const auto id = static_cast<Rml::PropertyId>(property_id);
    if (!Rml::StyleSheetSpecification::GetProperty(id)) return nullptr;
    auto* target = static_cast<Rml::Element*>(element);
    const auto* property = local ? target->GetLocalProperty(id) : target->GetProperty(id);
    return property ? StoreProperty(id, *property) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

bool RmlUi_Element_SetParsedProperty(void* element, void* property) {
    RMLUI_TRY
    if (!element) return false;
    const auto entry = CopyStoredProperty(property);
    return entry && static_cast<Rml::Element*>(element)->SetProperty(entry->id, entry->value);
    RMLUI_CATCH_RET(false)
}
