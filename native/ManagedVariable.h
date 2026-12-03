#pragma once

#include "RmlUiWrapper.h"
#include <memory>

namespace Rml { class DataModelConstructor; }

bool IsManagedVariableKind(int kind);
std::shared_ptr<void> BindManagedVariable(Rml::DataModelConstructor& model, const char* name,
    int root_kind, RmlUiVariableCallback callback);
