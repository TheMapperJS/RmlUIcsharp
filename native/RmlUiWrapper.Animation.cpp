#include "RmlUiWrapper.h"
#include "InteropExceptions.h"
#include "PropertyStorage.h"

#include <RmlUi/Core/Element.h>
#include <RmlUi/Core/PropertyDictionary.h>
#include <RmlUi/Core/StyleSheetSpecification.h>

static bool AnimateElement(void* el, const char* property_name, const char* target_value, float duration, bool add_key,
    Rml::Tween tween = {}, int iterations = 1, bool alternate_direction = true, float delay = 0.f, const char* start_value = nullptr) {
    if (!el || !property_name || !target_value) return false;
    RMLUI_TRY
    Rml::PropertyDictionary properties;
    if (!Rml::StyleSheetSpecification::ParsePropertyDeclaration(properties, property_name, target_value)) return false;
    const auto id = Rml::StyleSheetSpecification::GetPropertyId(property_name);
    const Rml::Property* property = properties.GetProperty(id);
    if (!property) return false;
    auto* element = static_cast<Rml::Element*>(el);
    if (add_key) return element->AddAnimationKey(id, *property, duration, tween);

    Rml::PropertyDictionary start_properties;
    if (start_value && !Rml::StyleSheetSpecification::ParsePropertyDeclaration(start_properties, property_name, start_value))
        return false;
    const auto* start = start_value ? start_properties.GetProperty(id) : nullptr;
    if (start_value && !start) return false;
    return element->Animate(id, *property, duration, tween, iterations, alternate_direction, delay, start);
    RMLUI_CATCH_RET(false)
}

static bool IsBuiltInTween(int type) {
    return type >= Rml::Tween::None && type < Rml::Tween::Callback;
}

bool RmlUi_Element_AnimateWithCustomTween(void* el, const char* property_name, const char* target_value,
    float duration, RmlUiTweenCallback callback, int direction, int iterations, bool alternate_direction, float delay, const char* start_value) {
    RMLUI_TRY
    if (!callback || direction < Rml::Tween::In || direction > Rml::Tween::InOut) return false;
    const Rml::Tween tween(callback, static_cast<Rml::Tween::Direction>(direction));
    return AnimateElement(el, property_name, target_value, duration, false, tween, iterations, alternate_direction, delay, start_value);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_AddAnimationKeyWithCustomTween(void* el, const char* property_name, const char* target_value,
    float duration, RmlUiTweenCallback callback, int direction) {
    RMLUI_TRY
    if (!callback || direction < Rml::Tween::In || direction > Rml::Tween::InOut) return false;
    return AnimateElement(el, property_name, target_value, duration, true,
        Rml::Tween(callback, static_cast<Rml::Tween::Direction>(direction)));
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_AnimateWithTween(void* el, const char* property_name, const char* target_value,
    float duration, int tween_in, int tween_out, int iterations, bool alternate_direction, float delay, const char* start_value) {
    RMLUI_TRY
    if (!IsBuiltInTween(tween_in) || !IsBuiltInTween(tween_out)) return false;
    const Rml::Tween tween(static_cast<Rml::Tween::Type>(tween_in), static_cast<Rml::Tween::Type>(tween_out));
    return AnimateElement(el, property_name, target_value, duration, false, tween, iterations, alternate_direction, delay, start_value);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_AddAnimationKeyWithTween(void* el, const char* property_name, const char* target_value,
    float duration, int tween_in, int tween_out) {
    RMLUI_TRY
    if (!IsBuiltInTween(tween_in) || !IsBuiltInTween(tween_out)) return false;
    const Rml::Tween tween(static_cast<Rml::Tween::Type>(tween_in), static_cast<Rml::Tween::Type>(tween_out));
    return AnimateElement(el, property_name, target_value, duration, true, tween);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_Animate(void* el, const char* property_name, const char* target_value, float duration) {
    return AnimateElement(el, property_name, target_value, duration, false);
}

bool RmlUi_Element_AddAnimationKey(void* el, const char* property_name, const char* target_value, float duration) {
    return AnimateElement(el, property_name, target_value, duration, true);
}


static bool AnimateStoredProperty(void* element, void* target, float duration, Rml::Tween tween, bool add_key,
    int iterations = 1, bool alternate_direction = true, float delay = 0.f, void* start = nullptr) {
    if (!element) return false;
    const auto property = CopyStoredProperty(target);
    if (!property) return false;
    auto* animated = static_cast<Rml::Element*>(element);
    if (add_key) return animated->AddAnimationKey(property->id, property->value, duration, tween);

    const auto start_property = start ? CopyStoredProperty(start) : std::nullopt;
    if (start && (!start_property || start_property->id != property->id)) return false;
    return animated->Animate(property->id, property->value, duration, tween,
        iterations, alternate_direction, delay, start_property ? &start_property->value : nullptr);
}

bool RmlUi_Element_AnimateProperty(void* element, void* target, float duration, int tween_in, int tween_out,
    int iterations, bool alternate_direction, float delay, void* start) {
    RMLUI_TRY
    if (!IsBuiltInTween(tween_in) || !IsBuiltInTween(tween_out)) return false;
    const Rml::Tween tween(static_cast<Rml::Tween::Type>(tween_in), static_cast<Rml::Tween::Type>(tween_out));
    return AnimateStoredProperty(element, target, duration, tween, false, iterations, alternate_direction, delay, start);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_AddPropertyAnimationKey(void* element, void* target, float duration, int tween_in, int tween_out) {
    RMLUI_TRY
    if (!IsBuiltInTween(tween_in) || !IsBuiltInTween(tween_out)) return false;
    const Rml::Tween tween(static_cast<Rml::Tween::Type>(tween_in), static_cast<Rml::Tween::Type>(tween_out));
    return AnimateStoredProperty(element, target, duration, tween, true);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_AnimatePropertyWithCustomTween(void* element, void* target, float duration,
    RmlUiTweenCallback callback, int direction, int iterations, bool alternate_direction, float delay, void* start) {
    RMLUI_TRY
    if (!callback || direction < Rml::Tween::In || direction > Rml::Tween::InOut) return false;
    const Rml::Tween tween(callback, static_cast<Rml::Tween::Direction>(direction));
    return AnimateStoredProperty(element, target, duration, tween, false, iterations, alternate_direction, delay, start);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_AddPropertyAnimationKeyWithCustomTween(void* element, void* target, float duration,
    RmlUiTweenCallback callback, int direction) {
    RMLUI_TRY
    if (!callback || direction < Rml::Tween::In || direction > Rml::Tween::InOut) return false;
    const Rml::Tween tween(callback, static_cast<Rml::Tween::Direction>(direction));
    return AnimateStoredProperty(element, target, duration, tween, true);
    RMLUI_CATCH_RET(false)
}
