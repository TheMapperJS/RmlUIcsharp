#include "RmlUiWrapper.h"
#include "InteropExceptions.h"

#include <RmlUi/Core/Element.h>
#include <RmlUi/Core/Event.h>

void* RmlUi_EventParameters_Create() {
    RMLUI_TRY
    return new Rml::Dictionary();
    RMLUI_CATCH_RET(nullptr)
}

void RmlUi_EventParameters_Destroy(void* parameters) {
    delete static_cast<Rml::Dictionary*>(parameters);
}

bool RmlUi_EventParameters_Set(void* parameters, const char* name, const RmlUiVariantValue* value) {
    RMLUI_TRY
    if (!parameters || !name) return false;
    Rml::Variant parsed;
    if (!RmlUi_DataTransform_SetTypedResult(&parsed, value)) return false;
    (*static_cast<Rml::Dictionary*>(parameters))[name] = std::move(parsed);
    return true;
    RMLUI_CATCH_RET(false)
}

uint16_t RmlUi_Event_GetId(void* event_ptr) {
    return event_ptr ? static_cast<uint16_t>(static_cast<Rml::Event*>(event_ptr)->GetId()) : 0;
}

bool RmlUi_Element_DispatchEventWithParameters(void* element, const char* type, const void* parameters) {
    RMLUI_TRY
    return element && type && parameters && static_cast<Rml::Element*>(element)->DispatchEvent(
        type, *static_cast<const Rml::Dictionary*>(parameters));
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_DispatchEventById(void* element, uint16_t event_id, const void* parameters) {
    RMLUI_TRY
    const auto id = static_cast<Rml::EventId>(event_id);
    return element && parameters && id != Rml::EventId::Invalid && id != Rml::EventId::MaxNumIds
        && static_cast<Rml::Element*>(element)->DispatchEvent(id, *static_cast<const Rml::Dictionary*>(parameters));
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_DispatchEventWithOptions(void* element, const char* type, const void* parameters,
    bool interruptible, bool bubbles) {
    RMLUI_TRY
    return element && type && parameters && static_cast<Rml::Element*>(element)->DispatchEvent(
        type, *static_cast<const Rml::Dictionary*>(parameters), interruptible, bubbles);
    RMLUI_CATCH_RET(false)
}
