#pragma once

#include <RmlUi/Core/ID.h>
#include <RmlUi/Core/Property.h>
#include <optional>

struct StoredProperty {
    Rml::PropertyId id;
    Rml::Property value;
};

void EnablePropertyStorage();
void ClearPropertyStorage();
std::optional<StoredProperty> CopyStoredProperty(void* handle);
