#pragma once

#include <exception>
#include <RmlUi/Core/Log.h>

#define RMLUI_TRY try {
#define RMLUI_CATCH_RET(default_val) } catch (const std::exception& e) { Rml::Log::Message(Rml::Log::LT_ERROR, "C++ exception in %s: %s", __func__, e.what()); return (default_val); } catch (...) { Rml::Log::Message(Rml::Log::LT_ERROR, "Unknown C++ exception in %s", __func__); return (default_val); }
#define RMLUI_CATCH_VOID } catch (const std::exception& e) { Rml::Log::Message(Rml::Log::LT_ERROR, "C++ exception in %s: %s", __func__, e.what()); } catch (...) { Rml::Log::Message(Rml::Log::LT_ERROR, "Unknown C++ exception in %s", __func__); }
