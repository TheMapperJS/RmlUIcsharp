cmake_minimum_required(VERSION 3.15)
project(RmlUiWrapper LANGUAGES CXX)

find_package(RmlUi 6.3 EXACT CONFIG REQUIRED)

add_library(RmlUiWrapper SHARED RmlUiWrapper.cpp RmlUiWrapper.Animation.cpp RmlUiWrapper.Style.cpp RmlUiWrapper.Events.cpp RmlUiWrapper.DataVariables.cpp RmlUiWrapper.FontEngine.cpp RmlUiWrapper.FontEffects.cpp RmlUiWrapper.CustomFontEffects.cpp RmlUiWrapper.Scrolling.cpp RmlUiWrapper.Layout.cpp RmlUiWrapper.RenderBoxes.cpp)
target_compile_features(RmlUiWrapper PRIVATE cxx_std_17)
target_link_libraries(RmlUiWrapper PRIVATE RmlUi::RmlUi RmlUi::Debugger)
set_target_properties(RmlUiWrapper PROPERTIES BUILD_RPATH "$ORIGIN" INSTALL_RPATH "$ORIGIN")

if(RMLUI_SVG_PLUGIN)
    target_compile_definitions(RmlUiWrapper PRIVATE RMLUI_WRAPPER_HAS_SVG)
endif()
if(RMLUI_LOTTIE_PLUGIN)
    target_compile_definitions(RmlUiWrapper PRIVATE RMLUI_WRAPPER_HAS_LOTTIE)
endif()
if(TARGET RmlUi::Lua)
    target_link_libraries(RmlUiWrapper PRIVATE RmlUi::Lua)
    target_compile_definitions(RmlUiWrapper PRIVATE RMLUI_WRAPPER_HAS_LUA)
endif()

if(MSVC AND VCPKG_TARGET_TRIPLET STREQUAL "x64-windows-static")
    set_property(TARGET RmlUiWrapper PROPERTY MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
endif()
