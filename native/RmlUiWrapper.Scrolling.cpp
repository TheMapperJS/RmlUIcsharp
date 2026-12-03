#include "RmlUiWrapper.h"
#include "InteropExceptions.h"

#include <RmlUi/Core/Context.h>
#include <RmlUi/Core/Element.h>
#include <RmlUi/Core/ScrollTypes.h>
#include <cmath>

bool RmlUi_Context_ProcessMouseWheelVector(void* context, float x, float y, int modifiers) {
    RMLUI_TRY
    return context && std::isfinite(x) && std::isfinite(y)
        && static_cast<Rml::Context*>(context)->ProcessMouseWheel(Rml::Vector2f(x, y), modifiers);
    RMLUI_CATCH_RET(false)
}

void RmlUi_Element_ScrollIntoViewWithOptions(void* element, int vertical, int horizontal, int behavior, int parentage) {
    RMLUI_TRY
    if (!element || vertical < 0 || vertical > static_cast<int>(Rml::ScrollAlignment::Adaptive)
        || horizontal < 0 || horizontal > static_cast<int>(Rml::ScrollAlignment::Adaptive)
        || behavior < 0 || behavior > static_cast<int>(Rml::ScrollBehavior::Instant)
        || parentage < 0 || parentage > static_cast<int>(Rml::ScrollParentage::Closest))
        return;
    static_cast<Rml::Element*>(element)->ScrollIntoView(Rml::ScrollIntoViewOptions(
        static_cast<Rml::ScrollAlignment>(vertical), static_cast<Rml::ScrollAlignment>(horizontal),
        static_cast<Rml::ScrollBehavior>(behavior), static_cast<Rml::ScrollParentage>(parentage)));
    RMLUI_CATCH_VOID
}
