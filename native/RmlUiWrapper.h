#pragma once

#ifdef _WIN32
#define RMLUI_API __declspec(dllexport)
#else
#define RMLUI_API __attribute__((visibility("default")))
#endif

#include <stdint.h>
#include <RmlUi/Core/Vertex.h>
#include <RmlUi/Core/Types.h>

extern "C" {

    // -------------------------------------------------------------------------
    // RenderInterface Callbacks
    // -------------------------------------------------------------------------

    typedef void (*RmlUiCompositeLayersWithFiltersCallback)(void* source, void* destination, int mode, const uintptr_t* filters, int count);
    typedef void* (*RmlUiSaveLayerCallback)();
    typedef void* (*RmlUiCompileRenderEffectCallback)(const char* name, const void* parameters);
    typedef void (*RmlUiReleaseRenderEffectCallback)(void* effect);
    typedef void (*RmlUiRenderShaderCallback)(void* shader, void* geometry, float x, float y, void* texture);
    typedef void (*RmlUiRenderParameterCallback)(const char* name, const void* value);
    typedef void (*RmlUiColorStopCallback)(float position, uint32_t unit, uint8_t red, uint8_t green, uint8_t blue, uint8_t alpha);

    struct AdvancedRenderCallbacks {
        RmlUiCompositeLayersWithFiltersCallback composite_layers;
        RmlUiSaveLayerCallback save_layer_as_texture;
        RmlUiSaveLayerCallback save_layer_as_mask_image;
        RmlUiCompileRenderEffectCallback compile_filter;
        RmlUiReleaseRenderEffectCallback release_filter;
        RmlUiCompileRenderEffectCallback compile_shader;
        RmlUiRenderShaderCallback render_shader;
        RmlUiReleaseRenderEffectCallback release_shader;
    };

    RMLUI_API void RmlUi_SetAdvancedRenderCallbacks(const AdvancedRenderCallbacks* callbacks);
    RMLUI_API void RmlUi_RenderEffect_EnumerateParameters(const void* parameters, RmlUiRenderParameterCallback callback);
    RMLUI_API void RmlUi_RenderEffect_EnumerateColorStops(const void* value, RmlUiColorStopCallback callback);

    typedef void* (*CompileGeometryCallback)(const Rml::Vertex* vertices, int num_vertices, const int* indices, int num_indices);
    typedef void (*RenderGeometryCallback)(void* geometry, float tx, float ty, void* texture);
    typedef void (*ReleaseGeometryCallback)(void* geometry);
    typedef void* (*LoadTextureCallback)(int* width, int* height, const char* source);
    typedef void* (*GenerateTextureCallback)(const unsigned char* source, int width, int height);
    typedef void (*ReleaseTextureCallback)(void* texture);
    typedef void (*EnableScissorRegionCallback)(bool enable);
    typedef void (*SetScissorRegionCallback)(int x, int y, int width, int height);
    typedef void (*SetTransformCallback)(const float* transform);
    typedef void (*EnableClipMaskCallback)(bool enable);
    typedef void (*RenderToClipMaskCallback)(int operation, void* geometry, float tx, float ty);
    typedef void* (*PushLayerCallback)();
    typedef void (*PopLayerCallback)();
    typedef void (*CompositeLayersCallback)(void* source, void* dest, int blend_mode);

    struct RenderCallbacks {
        CompileGeometryCallback compile_geometry;
        RenderGeometryCallback  render_geometry;
        ReleaseGeometryCallback release_geometry;
        LoadTextureCallback     load_texture;
        GenerateTextureCallback generate_texture;
        ReleaseTextureCallback  release_texture;
        EnableScissorRegionCallback enable_scissor;
        SetScissorRegionCallback    set_scissor;
        SetTransformCallback        set_transform;
        EnableClipMaskCallback      enable_clip_mask;
        RenderToClipMaskCallback    render_to_clip_mask;
        PushLayerCallback           push_layer;
        PopLayerCallback            pop_layer;
        CompositeLayersCallback     composite_layers;
    };

    // -------------------------------------------------------------------------
    // SystemInterface Callbacks
    // -------------------------------------------------------------------------

    typedef double (*GetElapsedTimeCallback)();
    typedef int    (*TranslateStringCallback)(char** translated, const char* input);
    typedef void   (*JoinPathCallback)(char** translated_path, const char* document_path, const char* path);
    typedef bool   (*LogMessageCallback)(int log_type, const char* message);

    typedef void         (*SetClipboardTextCallback)(const char* text);
    typedef char*        (*GetClipboardTextCallback)();
    typedef void         (*SetMouseCursorCallback)(const char* cursor_name);
    typedef void         (*ActivateKeyboardCallback)(float caret_x, float caret_y, float line_height);
    typedef void         (*DeactivateKeyboardCallback)();

    struct SystemCallbacks {
        GetElapsedTimeCallback      get_elapsed_time;
        TranslateStringCallback     translate_string;
        JoinPathCallback            join_path;
        LogMessageCallback          log_message;
        SetClipboardTextCallback    set_clipboard_text;
        GetClipboardTextCallback    get_clipboard_text;
        SetMouseCursorCallback      set_mouse_cursor;
        ActivateKeyboardCallback    activate_keyboard;
        DeactivateKeyboardCallback  deactivate_keyboard;
    };

    // -------------------------------------------------------------------------
    // FileInterface Callbacks
    // -------------------------------------------------------------------------

    typedef uintptr_t (*OpenFileCallback)(const char* path);
    typedef void      (*CloseFileCallback)(uintptr_t file_handle);
    typedef size_t    (*ReadFileCallback)(void* buffer, size_t size, uintptr_t file_handle);
    typedef bool      (*SeekFileCallback)(uintptr_t file_handle, int64_t offset, int origin);
    typedef size_t    (*TellFileCallback)(uintptr_t file_handle);
    typedef size_t    (*LengthFileCallback)(uintptr_t file_handle);

    struct FileCallbacks {
        OpenFileCallback   open_file;
        CloseFileCallback  close_file;
        ReadFileCallback   read_file;
        SeekFileCallback   seek_file;
        TellFileCallback   tell_file;
        LengthFileCallback length_file;
    };

    // -------------------------------------------------------------------------
    // Element enumeration callback (used for GetElementsByTagName / ClassName / QuerySelectorAll)
    // -------------------------------------------------------------------------

    typedef void (*ElementEnumCallback)(void* element, void* user_data);

    // Attribute enumeration callback
    typedef void (*AttributeEnumCallback)(const char* name, const char* value, void* user_data);

    // -------------------------------------------------------------------------
    // Event listener callback
    // -------------------------------------------------------------------------

    typedef void (*EventListenerCallback)(void* event_ptr, const char* event_type, const char* element_id, const char* target_id);

    // -------------------------------------------------------------------------
    // Decorator Callbacks
    // -------------------------------------------------------------------------

    typedef void (*DataModelEventCallback)(void* event_ptr);

    typedef void* (*DecoratorInstanceCallback)(const char* name, const char* value);
    typedef void  (*DecoratorReleaseCallback)(void* decorator_data);
    typedef void  (*DecoratorRenderCallback)(void* decorator_data, void* element, void* element_handle);

    // -------------------------------------------------------------------------
    // Core – Lifecycle & Interfaces
    // -------------------------------------------------------------------------

    RMLUI_API void RmlUi_SetRenderCallbacks(RenderCallbacks callbacks);
    RMLUI_API void RmlUi_SetSystemCallbacks(SystemCallbacks callbacks);
    RMLUI_API void RmlUi_SetFileCallbacks(FileCallbacks callbacks);

    RMLUI_API bool RmlUi_Initialise();
    RMLUI_API void RmlUi_Shutdown();
    RMLUI_API const char* RmlUi_GetVersion();
    RMLUI_API void RmlUi_ReleaseTextures();
    RMLUI_API void RmlUi_ReleaseCompiledGeometry();
    RMLUI_API void RmlUi_ReleaseFontResources();
    struct RmlUiFontMetrics {
        int size;
        float ascent, descent, line_spacing, x_height, underline_position, underline_thickness;
        int has_ellipsis;
    };

    struct RmlUiFontRequest {
        int operation;
        const char* path;
        const char* family;
        const uint8_t* bytes;
        size_t length;
        uintptr_t face;
        uintptr_t effects;
        int face_index, style, weight, fallback, size, direction, kerning;
        uint32_t prior_character;
        float letter_spacing, x, y, opacity;
        uint32_t rgba;
        const char* language;
        const void* font_effects;
        int effect_count;
        void* output;
    };

    typedef uintptr_t (*RmlUiFontEngineCallback)(const RmlUiFontRequest* request);
    RMLUI_API bool RmlUi_SetFontEngineCallback(RmlUiFontEngineCallback callback);
    struct RmlUiGlyphBitmap {
        const uint8_t* bitmap;
        size_t length;
        int width, height, bearing_x, bearing_y, advance, format;
    };
    struct RmlUiGlyphEffectMetrics { int x, y, width, height; };
    typedef void* (*RmlUiFontEffectCreate)(const char* name, const char* arguments, uint32_t* rgba, int* layer, int* unique_texture);
    typedef void (*RmlUiFontEffectRelease)(void* instance);
    typedef bool (*RmlUiFontEffectMeasure)(void* instance, const RmlUiGlyphBitmap* glyph, RmlUiGlyphEffectMetrics* metrics);
    typedef void (*RmlUiFontEffectGenerate)(void* instance, const RmlUiGlyphBitmap* glyph, uint8_t* destination,
        int width, int height, int stride);
    RMLUI_API bool RmlUi_RegisterFontEffect(const char* name, RmlUiFontEffectCreate create, RmlUiFontEffectRelease release,
        RmlUiFontEffectMeasure measure, RmlUiFontEffectGenerate generate);
    RMLUI_API bool RmlUi_FontEffect_GetInfo(const void* effect, uint32_t* rgba, int* layer, size_t* fingerprint, bool* unique_texture);
    RMLUI_API bool RmlUi_FontEffect_GetGlyphMetrics(const void* effect, const RmlUiGlyphBitmap* input, RmlUiGlyphEffectMetrics* result);
    RMLUI_API bool RmlUi_FontEffect_GenerateGlyphTexture(const void* effect, const RmlUiGlyphBitmap* input,
        uint8_t* destination, size_t length, int stride, RmlUiGlyphEffectMetrics* result);
    RMLUI_API const void* RmlUi_GetFontEffect(const void* effects, int index);
    RMLUI_API bool RmlUi_FontMesh_Add(void* output, const Rml::Vertex* vertices, int vertex_count,
        const int* indices, int index_count, const char* texture_path, uintptr_t texture_key,
        const uint8_t* pixels, int width, int height);
    RMLUI_API bool RmlUi_LoadFontFace(const char* file_path);
    RMLUI_API bool RmlUi_LoadFontFaceWithOptions(const char* path, bool fallback, int weight, int face_index);
    RMLUI_API bool RmlUi_LoadFontFaceFromMemoryWithOptions(const unsigned char* data, int size, const char* family,
        bool italic, int weight, bool fallback, int face_index);
    RMLUI_API bool RmlUi_LoadFontFaceWithFamily(const char* path, const char* family, bool italic, int weight, bool fallback, int face_index);
    RMLUI_API bool RmlUi_LoadFontFaceFromMemory(const unsigned char* data, int data_size, const char* family, bool is_fallback_face);
    RMLUI_API void RmlUi_Log_Message(int log_type, const char* message);
    RMLUI_API void RmlUi_Log_ParseError(const char* filename, int line_number, const char* message);

    // -------------------------------------------------------------------------
    // Context – Lifecycle & Dimensions
    // -------------------------------------------------------------------------

    typedef void (*RmlUiTextInputCallback)(void* input, int notification);
    RMLUI_API bool RmlUi_SetTextInputHandler(RmlUiTextInputCallback callback);
    RMLUI_API void* RmlUi_GetTextInputHandler();
    RMLUI_API void* RmlUi_GetContextByName(const char* name);
    RMLUI_API void* RmlUi_GetContextByIndex(int index);
    RMLUI_API int RmlUi_GetNumContexts();
    typedef void (*RmlUiPluginCallback)(int notification, void* subject, const char* detail);
    RMLUI_API void* RmlUi_RegisterPlugin(int event_classes, RmlUiPluginCallback callback);
    RMLUI_API bool RmlUi_UnregisterPlugin(void* plugin);
    RMLUI_API uint16_t RmlUi_RegisterEventType(const char* type, bool interruptible, bool bubbles, int default_action_phase);
    typedef void (*RmlUiTextureSourceCallback)(const char* source);
    RMLUI_API void RmlUi_GetTextureSourceList(RmlUiTextureSourceCallback callback);
    RMLUI_API bool RmlUi_ReleaseTexture(const char* source);
    RMLUI_API void RmlUi_ReleaseRenderManagers();
    RMLUI_API void* RmlUi_CreateContextWithTextInput(const char* name, int w, int h, RmlUiTextInputCallback callback);
    RMLUI_API bool RmlUi_TextInputContext_GetBoundingBox(void* input, float* x, float* y, float* width, float* height);
    RMLUI_API void RmlUi_TextInputContext_GetSelectionRange(void* input, int* start, int* end);
    RMLUI_API void RmlUi_TextInputContext_SetSelectionRange(void* input, int start, int end);
    RMLUI_API void RmlUi_TextInputContext_SetCursorPosition(void* input, int position);
    RMLUI_API void RmlUi_TextInputContext_SetText(void* input, const char* text, int start, int end);
    RMLUI_API void RmlUi_TextInputContext_SetCompositionRange(void* input, int start, int end);
    RMLUI_API void RmlUi_TextInputContext_CommitComposition(void* input, const char* text);

    RMLUI_API void* RmlUi_CreateContext(const char* name, int width, int height);
    RMLUI_API void  RmlUi_DestroyContext(void* context);
    RMLUI_API void  RmlUi_Context_SetDimensions(void* context, int width, int height);
    RMLUI_API void  RmlUi_Context_GetDimensions(void* context, int* out_width, int* out_height);
    RMLUI_API void  RmlUi_Context_SetDensityIndependentPixelRatio(void* context, float dp_ratio);
    RMLUI_API float RmlUi_Context_GetDensityIndependentPixelRatio(void* context);
    RMLUI_API void  RmlUi_Context_Update(void* context);
    RMLUI_API const char* RmlUi_Context_GetName(void* ctx);
    RMLUI_API void RmlUi_Context_PullDocumentToFront(void* ctx, void* doc);
    RMLUI_API void RmlUi_Context_PushDocumentToBack(void* ctx, void* doc);
    RMLUI_API void* RmlUi_Context_GetRenderManager(void* ctx);
    RMLUI_API void* RmlUi_Context_GetTextInputHandler(void* ctx);
    RMLUI_API void RmlUi_Context_SetInstancer(void* ctx, void* instancer);

    RMLUI_API void  RmlUi_Context_Render(void* context);
    RMLUI_API void* RmlUi_Context_GetElementAtPoint(void* context, float x, float y);

    // -------------------------------------------------------------------------
    // Context – Update Timing & Configuration
    // -------------------------------------------------------------------------

    RMLUI_API void   RmlUi_Context_RequestNextUpdate(void* context, double delay);
    RMLUI_API double RmlUi_Context_GetNextUpdateDelay(void* context);
    RMLUI_API void   RmlUi_Context_SetDocumentsBaseTag(void* context, const char* tag);
    RMLUI_API const char* RmlUi_Context_GetDocumentsBaseTag(void* context);
    RMLUI_API void   RmlUi_Context_SetDefaultScrollBehavior(void* context, int scroll_behavior, float speed_factor);
    RMLUI_API void* RmlUi_Context_GetFocusElement(void* context);

    // -------------------------------------------------------------------------
    // Context – Document Management
    // -------------------------------------------------------------------------

    RMLUI_API void* RmlUi_Context_CreateDocument(void* context, const char* instancer_name);
    RMLUI_API void* RmlUi_Context_LoadDocument(void* context, const char* document_path);
    RMLUI_API void* RmlUi_Context_LoadDocumentFromMemory(void* context, const char* rml, const char* source_url);
    RMLUI_API void* RmlUi_Context_GetDocument(void* context, const char* id);
    RMLUI_API void* RmlUi_Context_GetDocumentByIndex(void* context, int index);
    RMLUI_API int   RmlUi_Context_GetNumDocuments(void* context);
    RMLUI_API void  RmlUi_Context_UnloadDocument(void* context, void* document);
    RMLUI_API void  RmlUi_Context_UnloadAllDocuments(void* context);
    RMLUI_API void  RmlUi_Context_UnfocusDocument(void* context, void* document);

    // -------------------------------------------------------------------------
    // Context – Focus / Hover
    // -------------------------------------------------------------------------

    RMLUI_API void* RmlUi_Context_GetHoverElement(void* context);
    RMLUI_API void* RmlUi_Context_GetFocusElement(void* context);
    RMLUI_API void* RmlUi_Context_GetRootElement(void* context);

    // -------------------------------------------------------------------------
    // Context – Mouse & Input
    // -------------------------------------------------------------------------

    RMLUI_API bool RmlUi_Context_ProcessMouseMove(void* context, int x, int y, int key_modifier_state);
    RMLUI_API bool RmlUi_Context_ProcessMouseButtonDown(void* context, int button_index, int key_modifier_state);
    RMLUI_API bool RmlUi_Context_ProcessMouseButtonUp(void* context, int button_index, int key_modifier_state);
    RMLUI_API bool RmlUi_Context_ProcessMouseLeave(void* context);
    RMLUI_API bool RmlUi_Context_ProcessMouseWheelVector(void* context, float x, float y, int modifiers);
    RMLUI_API void RmlUi_Element_ScrollIntoViewWithOptions(void* element, int vertical, int horizontal, int behavior, int parentage);
    RMLUI_API bool RmlUi_Context_ProcessMouseWheel(void* context, float wheel_delta, int key_modifier_state);
    RMLUI_API bool RmlUi_Context_ProcessKeyDown(void* context, int key_identifier, int key_modifier_state);
    RMLUI_API bool RmlUi_Context_ProcessKeyUp(void* context, int key_identifier, int key_modifier_state);
    RMLUI_API bool RmlUi_Context_ProcessTextInput(void* context, const char* text);
    struct RmlUiTouch {
        uintptr_t id;
        float x;
        float y;
    };

    RMLUI_API bool RmlUi_Context_ProcessTouchMoveBatch(void* context, const RmlUiTouch* touches, int count, int modifiers);
    RMLUI_API bool RmlUi_Context_ProcessTouchStartBatch(void* context, const RmlUiTouch* touches, int count, int modifiers);
    RMLUI_API bool RmlUi_Context_ProcessTouchEndBatch(void* context, const RmlUiTouch* touches, int count, int modifiers);
    RMLUI_API bool RmlUi_Context_ProcessTouchCancelBatch(void* context, const RmlUiTouch* touches, int count);
    RMLUI_API bool RmlUi_Context_ProcessTouchMove(void* context, int touch_id, float x, float y, int key_modifier_state);
    RMLUI_API bool RmlUi_Context_ProcessTouchStart(void* context, int touch_id, float x, float y, int key_modifier_state);
    RMLUI_API bool RmlUi_Context_ProcessTouchEnd(void* context, int touch_id, float x, float y, int key_modifier_state);
    RMLUI_API bool RmlUi_Context_ProcessTouchCancel(void* context);
    RMLUI_API bool RmlUi_Context_IsMouseInteracting(void* context);
    RMLUI_API void RmlUi_Context_EnableMouseCursor(void* context, bool enable);

    // -------------------------------------------------------------------------
    // Context – Themes (RCSS media queries)
    // -------------------------------------------------------------------------

    RMLUI_API void RmlUi_Context_ActivateTheme(void* context, const char* theme_name, bool activate);
    RMLUI_API bool RmlUi_Context_IsThemeActive(void* context, const char* theme_name);

    // -------------------------------------------------------------------------
    // Context – Element at point
    // -------------------------------------------------------------------------

    RMLUI_API void* RmlUi_Context_GetElementAtPoint(void* context, float x, float y);

    // -------------------------------------------------------------------------
    // Document
    // -------------------------------------------------------------------------

    RMLUI_API void        RmlUi_Document_Show(void* document, int modal_flag, int focus_flag, int scroll_flag);
    RMLUI_API void        RmlUi_Document_Hide(void* document);
    RMLUI_API void        RmlUi_Document_Close(void* document);
    RMLUI_API void* RmlUi_Document_GetContext(void* doc);
    RMLUI_API void RmlUi_Document_ProcessHeader(void* doc, void* header);
    RMLUI_API void* RmlUi_Document_GetStyleSheet(void* doc);
    RMLUI_API void* RmlUi_Document_GetStyleSheetContainer(void* doc);
    RMLUI_API void RmlUi_Document_SetStyleSheetContainer(void* doc, void* style_sheet);
    RMLUI_API void RmlUi_Document_LoadInlineScript(void* doc, const char* content, const char* source_path, int source_line);
    RMLUI_API void RmlUi_Document_LoadExternalScript(void* doc, const char* source_path);

    RMLUI_API void        RmlUi_Document_PullToFront(void* document);
    RMLUI_API void        RmlUi_Document_PushToBack(void* document);
    RMLUI_API void        RmlUi_Document_UpdateDocument(void* document);
    RMLUI_API void        RmlUi_Document_ReloadStyleSheet(void* document);
    RMLUI_API void*       RmlUi_Document_FindNextTabElement(void* document, void* current_element, bool forward, bool wrap_around);
    RMLUI_API bool        RmlUi_Document_IsModal(void* document);
    RMLUI_API const char* RmlUi_Document_GetTitle(void* document);
    RMLUI_API void        RmlUi_Document_SetTitle(void* document, const char* title);
    RMLUI_API const char* RmlUi_Document_GetSourceURL(void* document);

    RMLUI_API void* RmlUi_Document_CreateElement(void* document, const char* tag);
    RMLUI_API void* RmlUi_Document_CreateTextNode(void* document, const char* text);

    RMLUI_API void* RmlUi_Document_GetElementById(void* document, const char* id);
    RMLUI_API void* RmlUi_Document_QuerySelector(void* document, const char* selector);
    RMLUI_API void  RmlUi_Document_QuerySelectorAll(void* document, const char* selector, ElementEnumCallback cb, void* user_data);
    RMLUI_API void  RmlUi_Document_GetElementsByTagName(void* document, const char* tag, ElementEnumCallback cb, void* user_data);
    RMLUI_API void  RmlUi_Document_GetElementsByClassName(void* document, const char* class_name, ElementEnumCallback cb, void* user_data);

    // -------------------------------------------------------------------------
    // Element – Id & Tag
    // -------------------------------------------------------------------------

    RMLUI_API const char* RmlUi_Element_GetId(void* element);
    RMLUI_API void        RmlUi_Element_SetId(void* element, const char* id);
    RMLUI_API const char* RmlUi_Element_GetTagName(void* element);

    // -------------------------------------------------------------------------
    // Element – Classes & Pseudo-classes
    // -------------------------------------------------------------------------

    RMLUI_API void        RmlUi_Element_SetClass(void* element, const char* class_name, bool activate);
    RMLUI_API bool        RmlUi_Element_IsClassSet(void* element, const char* class_name);
    RMLUI_API void        RmlUi_Element_SetClassNames(void* element, const char* class_names);
    RMLUI_API const char* RmlUi_Element_GetClassNames(void* element);
    RMLUI_API void        RmlUi_Element_SetPseudoClass(void* element, const char* pseudo_class, bool activate);
    RMLUI_API bool        RmlUi_Element_IsPseudoClassSet(void* element, const char* pseudo_class);
    RMLUI_API void        RmlUi_Element_GetActivePseudoClasses(void* element, ElementEnumCallback cb, void* user_data);

    // -------------------------------------------------------------------------
    // Element – Attributes
    // -------------------------------------------------------------------------

    RMLUI_API void        RmlUi_Element_SetAttribute(void* element, const char* name, const char* value);
    RMLUI_API const char* RmlUi_Element_GetAttribute(void* element, const char* name);
    RMLUI_API bool        RmlUi_Element_HasAttribute(void* element, const char* name);
    RMLUI_API void        RmlUi_Element_RemoveAttribute(void* element, const char* name);
    RMLUI_API int         RmlUi_Element_GetNumAttributes(void* element);
    RMLUI_API bool        RmlUi_Element_GetAttributeAtIndex(void* element, int index, const char** out_name, const char** out_value);
    RMLUI_API void        RmlUi_Element_GetAttributes(void* element, AttributeEnumCallback cb, void* user_data);

    // -------------------------------------------------------------------------
    // Element – CSS Properties
    // -------------------------------------------------------------------------

    RMLUI_API void        RmlUi_Element_SetProperty(void* element, const char* name, const char* value);
    RMLUI_API const char* RmlUi_Element_GetProperty(void* element, const char* name);
    RMLUI_API void        RmlUi_Element_RemoveProperty(void* element, const char* name);

    // -------------------------------------------------------------------------
    // Element – Inner RML content
    // -------------------------------------------------------------------------

    RMLUI_API void        RmlUi_Element_SetInnerRML(void* element, const char* rml);
    RMLUI_API const char* RmlUi_Element_GetInnerRML(void* element);

    // -------------------------------------------------------------------------
    // Element – Focus / Visibility / Click
    // -------------------------------------------------------------------------

    RMLUI_API bool RmlUi_Element_Focus(void* element);
    RMLUI_API void RmlUi_Element_Blur(void* element);
    RMLUI_API void RmlUi_Element_Click(void* element);
    RMLUI_API bool RmlUi_Element_IsVisible(void* element, bool include_ancestors);

    // -------------------------------------------------------------------------
    // Element – DOM Traversal
    // -------------------------------------------------------------------------

    RMLUI_API void* RmlUi_Element_GetParentNode(void* element);
    RMLUI_API void* RmlUi_Element_GetOwnerDocument(void* element);
    RMLUI_API void* RmlUi_Element_GetFirstChild(void* element);
    RMLUI_API void* RmlUi_Element_GetLastChild(void* element);
    RMLUI_API void* RmlUi_Element_GetNextSibling(void* element);
    RMLUI_API void* RmlUi_Element_GetPreviousSibling(void* element);
    RMLUI_API void* RmlUi_Element_GetChild(void* element, int index);
    RMLUI_API int   RmlUi_Element_GetNumChildren(void* element, bool include_non_dom);
    RMLUI_API bool  RmlUi_Element_HasChildNodes(void* element);

    // -------------------------------------------------------------------------
    // Element – DOM Queries
    // -------------------------------------------------------------------------

    RMLUI_API void* RmlUi_Element_QuerySelector(void* element, const char* selector);
    RMLUI_API void  RmlUi_Element_QuerySelectorAll(void* element, const char* selector, ElementEnumCallback cb, void* user_data);
    RMLUI_API bool  RmlUi_Element_Matches(void* element, const char* selector);
    RMLUI_API bool  RmlUi_Element_Contains(void* element, void* other);
    RMLUI_API void  RmlUi_Element_GetElementsByTagName(void* element, const char* tag, ElementEnumCallback cb, void* user_data);
    RMLUI_API void  RmlUi_Element_GetElementsByClassName(void* element, const char* class_name, ElementEnumCallback cb, void* user_data);
    RMLUI_API void* RmlUi_Element_GetElementById(void* element, const char* id);
    RMLUI_API void* RmlUi_Element_Closest(void* element, const char* selectors);

    // -------------------------------------------------------------------------
    // Element – DOM Mutation
    // -------------------------------------------------------------------------

    RMLUI_API void* RmlUi_Element_AppendChild(void* parent, void* child);
    RMLUI_API void* RmlUi_Element_InsertBefore(void* parent, void* child, void* adjacent);
    RMLUI_API void* RmlUi_Element_ReplaceChild(void* parent, void* inserted_child, void* replaced_child);
    RMLUI_API bool  RmlUi_Element_RemoveChild(void* parent, void* child);

    // -------------------------------------------------------------------------
    // Element – Layout: Offset Box
    // -------------------------------------------------------------------------

    RMLUI_API float RmlUi_Element_GetOffsetLeft(void* element);
    RMLUI_API float RmlUi_Element_GetOffsetTop(void* element);
    RMLUI_API float RmlUi_Element_GetOffsetWidth(void* element);
    RMLUI_API float RmlUi_Element_GetOffsetHeight(void* element);
    RMLUI_API void*       RmlUi_Element_Clone(void* element);
    RMLUI_API const char* RmlUi_Element_GetAddress(void* element, bool include_pseudo_classes, bool include_parents);
    RMLUI_API float       RmlUi_Element_GetBaseline(void* element);
    RMLUI_API float       RmlUi_Element_GetLineHeight(void* element);
    RMLUI_API float       RmlUi_Element_GetZIndex(void* element);
    RMLUI_API void        RmlUi_Element_SetOffset(void* element, float x, float y, void* offset_parent, bool offset_fixed);

    // -------------------------------------------------------------------------
    // Element – Layout: Absolute Position
    // -------------------------------------------------------------------------

    RMLUI_API float RmlUi_Element_GetAbsoluteLeft(void* element);
    RMLUI_API float RmlUi_Element_GetAbsoluteTop(void* element);

    // -------------------------------------------------------------------------
    // Element – Layout: Client Box
    // -------------------------------------------------------------------------

    RMLUI_API float RmlUi_Element_GetClientLeft(void* element);
    RMLUI_API float RmlUi_Element_GetClientTop(void* element);
    RMLUI_API float RmlUi_Element_GetClientWidth(void* element);
    RMLUI_API float RmlUi_Element_GetClientHeight(void* element);

    // -------------------------------------------------------------------------
    // Element – Scroll
    // -------------------------------------------------------------------------

    RMLUI_API float RmlUi_Element_GetScrollLeft(void* element);
    RMLUI_API float RmlUi_Element_GetScrollTop(void* element);
    RMLUI_API void  RmlUi_Element_SetScrollLeft(void* element, float value);
    RMLUI_API void  RmlUi_Element_SetScrollTop(void* element, float value);
    RMLUI_API float RmlUi_Element_GetScrollWidth(void* element);
    RMLUI_API float RmlUi_Element_GetScrollHeight(void* element);
    RMLUI_API void  RmlUi_Element_ScrollIntoView(void* element, bool align_with_top);
    RMLUI_API void  RmlUi_Element_ScrollTo(void* element, float x, float y, int behavior);

    // -------------------------------------------------------------------------
    // Element – Events
    // -------------------------------------------------------------------------

    RMLUI_API void RmlUi_Element_AddEventListener(void* element, const char* event_name, EventListenerCallback callback);
    RMLUI_API void RmlUi_Element_AddEventListenerCapture(void* element, const char* event_name, EventListenerCallback callback);
    RMLUI_API void RmlUi_Element_RemoveEventListener(void* element, const char* event_name, EventListenerCallback callback, bool in_capture_phase);
    RMLUI_API bool RmlUi_Element_DispatchEvent(void* element, const char* event_type);
    RMLUI_API bool RmlUi_Element_AddAnimationKey(void* element, const char* property_name, const char* target_value, float duration);
    typedef bool (*RmlUiParsedPropertyCallback)(void* property, uint8_t property_id);
    RMLUI_API bool RmlUi_Property_ParseDeclaration(const char* name, const char* value, RmlUiParsedPropertyCallback callback);
    RMLUI_API const char* RmlUi_Property_GetName(void* property);
    RMLUI_API void* RmlUi_Property_Parse(const char* name, const char* value, uint8_t* property_id);
    RMLUI_API void RmlUi_Property_Destroy(void* property);
    RMLUI_API const char* RmlUi_Property_ToString(void* property);
    RMLUI_API bool RmlUi_Property_GetNumericValue(void* property, float* number, int* unit);
    struct RmlUiShadowLength { float number; uint32_t unit; };
    struct RmlUiBoxShadow {
        RmlUiShadowLength offset_x, offset_y, blur_radius, spread_distance;
        uint8_t red, green, blue, alpha;
        int32_t inset;
    };
    typedef void (*RmlUiBoxShadowCallback)(const RmlUiBoxShadow* shadow);
    RMLUI_API int RmlUi_Property_CopyBoxShadows(void* property, RmlUiBoxShadowCallback callback);
    typedef void (*RmlUiAnimationSnapshotCallback)(const char* name, const char* easing, float duration,
        float delay, int iterations, int flags);
    typedef void (*RmlUiTransitionSnapshotCallback)(uint8_t id, const char* easing, float duration,
        float delay, float reverse_adjustment);
    RMLUI_API int RmlUi_Property_CopyAnimations(void* property, RmlUiAnimationSnapshotCallback callback);
    RMLUI_API int RmlUi_Property_CopyTransitions(void* property, int* flags, RmlUiTransitionSnapshotCallback callback);
    struct RmlUiTransformParameter { float number; uint32_t unit; };
    typedef void (*RmlUiTransformSnapshotCallback)(int type, const RmlUiTransformParameter* parameters, int count);
    RMLUI_API int RmlUi_Property_CopyTransform(void* property, RmlUiTransformSnapshotCallback callback);
    typedef void (*RmlUiStyleEffectCallback)(const char* type, int paint_area);
    typedef void (*RmlUiStyleEffectArgumentCallback)(uint8_t id, const char* value, uint32_t unit);
    RMLUI_API int RmlUi_Property_CopyStyleEffects(void* property, RmlUiStyleEffectCallback effect,
        RmlUiStyleEffectArgumentCallback argument);
    RMLUI_API void* RmlUi_Element_CopyProperty(void* element, uint8_t property_id, bool local);
    RMLUI_API bool RmlUi_Element_SetParsedProperty(void* element, void* property);
    RMLUI_API bool RmlUi_Element_AnimateProperty(void* element, void* target, float duration, int tween_in, int tween_out,
        int iterations, bool alternate_direction, float delay, void* start);
    RMLUI_API bool RmlUi_Element_AddPropertyAnimationKey(void* element, void* target, float duration, int tween_in, int tween_out);
    typedef float (*RmlUiTweenCallback)(float progress);
    RMLUI_API bool RmlUi_Element_AnimatePropertyWithCustomTween(void* element, void* target, float duration,
        RmlUiTweenCallback callback, int direction, int iterations, bool alternate_direction, float delay, void* start);
    RMLUI_API bool RmlUi_Element_AddPropertyAnimationKeyWithCustomTween(void* element, void* target, float duration,
        RmlUiTweenCallback callback, int direction);
    RMLUI_API bool RmlUi_Element_AnimateWithCustomTween(void* element, const char* property_name, const char* target_value,
        float duration, RmlUiTweenCallback callback, int direction, int iterations, bool alternate_direction, float delay, const char* start_value);
    RMLUI_API bool RmlUi_Element_AddAnimationKeyWithCustomTween(void* element, const char* property_name, const char* target_value,
        float duration, RmlUiTweenCallback callback, int direction);
    RMLUI_API bool RmlUi_Element_AnimateWithTween(void* element, const char* property_name, const char* target_value,
        float duration, int tween_in, int tween_out, int iterations, bool alternate_direction, float delay, const char* start_value);
    RMLUI_API bool RmlUi_Element_AddAnimationKeyWithTween(void* element, const char* property_name, const char* target_value,
        float duration, int tween_in, int tween_out);
    RMLUI_API bool RmlUi_Element_Animate(void* element, const char* property_name, const char* target_value, float duration);

    // -------------------------------------------------------------------------
    // Event Inspection & Propagation
    // -------------------------------------------------------------------------

    RMLUI_API const char* RmlUi_Event_GetType(void* event_ptr);
    RMLUI_API int         RmlUi_Event_GetPhase(void* event_ptr);
    RMLUI_API void RmlUi_Event_SetPhase(void* ev, int phase);
    RMLUI_API void RmlUi_Event_SetCurrentElement(void* ev, void* element);
    RMLUI_API bool RmlUi_Event_IsInterruptible(void* ev);
    RMLUI_API bool RmlUi_Event_IsPropagating(void* ev);
    RMLUI_API bool RmlUi_Event_IsImmediatePropagating(void* ev);
    RMLUI_API void* RmlUi_Event_GetParameters(void* ev);

    RMLUI_API void        RmlUi_Event_GetUnprojectedMouseScreenPos(void* event_ptr, float* out_x, float* out_y);
    RMLUI_API void*       RmlUi_Event_GetTargetElement(void* event_ptr);
    RMLUI_API void*       RmlUi_Event_GetCurrentElement(void* event_ptr);
    RMLUI_API const char* RmlUi_Event_GetParameterString(void* event_ptr, const char* key, const char* default_val);
    RMLUI_API int         RmlUi_Event_GetParameterInt(void* event_ptr, const char* key, int default_val);
    RMLUI_API float       RmlUi_Event_GetParameterFloat(void* event_ptr, const char* key, float default_val);
    RMLUI_API void        RmlUi_Event_StopPropagation(void* event_ptr);
    RMLUI_API void        RmlUi_Event_StopImmediatePropagation(void* event_ptr);
    RMLUI_API void        RmlUi_Event_PreventDefault(void* event_ptr);

    // -------------------------------------------------------------------------
    // Data Model – scalar & array binding
    // -------------------------------------------------------------------------

    RMLUI_API void* RmlUi_Context_CreateDataModel(void* context, const char* name);
    typedef void (*RmlUiDataTransformCallback)(const void* arguments, int count, void* result);
    RMLUI_API void* RmlUi_DataTypeRegister_Create();
    RMLUI_API void RmlUi_DataTypeRegister_Destroy(void* registry);
    RMLUI_API bool RmlUi_DataTypeRegister_RegisterTransform(void* registry, const char* name, RmlUiDataTransformCallback callback);
    struct RmlUiVariantValue {
        int type;
        uint64_t integer;
        double x, y, z, w;
        const char* text;
    };
    RMLUI_API bool RmlUi_Variant_Read(const void* value, RmlUiVariantValue* output);
    RMLUI_API bool RmlUi_DataTransform_GetTypedArgument(const void* arguments, int index, RmlUiVariantValue* output);
    RMLUI_API bool RmlUi_DataTransform_SetTypedResult(void* result, const RmlUiVariantValue* value);
    RMLUI_API void* RmlUi_EventParameters_Create();
    RMLUI_API void RmlUi_EventParameters_Destroy(void* parameters);
    RMLUI_API bool RmlUi_EventParameters_Set(void* parameters, const char* name, const RmlUiVariantValue* value);
    RMLUI_API uint16_t RmlUi_Event_GetId(void* event_ptr);
    RMLUI_API bool RmlUi_Element_DispatchEventById(void* element, uint16_t event_id, const void* parameters);
    RMLUI_API bool RmlUi_Element_DispatchEventWithParameters(void* element, const char* type, const void* parameters);
    RMLUI_API bool RmlUi_Element_DispatchEventWithOptions(void* element, const char* type, const void* parameters,
        bool interruptible, bool bubbles);
    RMLUI_API const char* RmlUi_DataTransform_GetArgument(const void* arguments, int index);
    RMLUI_API void RmlUi_DataTransform_SetStringResult(void* result, const char* value);
    RMLUI_API void* RmlUi_Context_CreateDataModelWithRegistry(void* context, const char* name, bool allow_missing_variables, void* registry);
    RMLUI_API void* RmlUi_Context_CreateDataModelWithOptions(void* context, const char* name, bool allow_missing_variables);

    RMLUI_API void RmlUi_DataModel_BindString(void* model_handle, const char* name, const char* initial_value);
    RMLUI_API void RmlUi_DataModel_BindFloat(void* model_handle, const char* name, float initial_value);
    RMLUI_API void RmlUi_DataModel_BindInt(void* model_handle, const char* name, int initial_value);
    RMLUI_API void RmlUi_DataModel_BindBool(void* model_handle, const char* name, bool initial_value);

    RMLUI_API void RmlUi_DataModel_SetString(void* model_handle, const char* name, const char* value);
    RMLUI_API void RmlUi_DataModel_SetFloat(void* model_handle, const char* name, float value);
    RMLUI_API void RmlUi_DataModel_SetInt(void* model_handle, const char* name, int value);
    RMLUI_API void RmlUi_DataModel_SetBool(void* model_handle, const char* name, bool value);

    RMLUI_API const char* RmlUi_DataModel_GetString(void* model_handle, const char* name);
    RMLUI_API float        RmlUi_DataModel_GetFloat(void* model_handle, const char* name);
    RMLUI_API int          RmlUi_DataModel_GetInt(void* model_handle, const char* name);
    RMLUI_API bool         RmlUi_DataModel_GetBool(void* model_handle, const char* name);

    // Dynamic Array / Sequence binding
    RMLUI_API void RmlUi_DataModel_BindArray(void* model_handle, const char* name);
    RMLUI_API void RmlUi_DataModel_SetArraySize(void* model_handle, const char* name, int size);
    RMLUI_API int  RmlUi_DataModel_GetArraySize(void* model_handle, const char* name);
    RMLUI_API void RmlUi_DataModel_SetArrayItemString(void* model_handle, const char* name, int index, const char* value);
    RMLUI_API void RmlUi_DataModel_SetArrayItemFloat(void* model_handle, const char* name, int index, float value);
    RMLUI_API void RmlUi_DataModel_SetArrayItemInt(void* model_handle, const char* name, int index, int value);
    RMLUI_API void RmlUi_DataModel_SetArrayItemBool(void* model_handle, const char* name, int index, bool value);
    RMLUI_API const char* RmlUi_DataModel_GetArrayItemString(void* model_handle, const char* name, int index);

    RMLUI_API void RmlUi_DataModel_SetArrayItemsInt(void* model_handle, const char* name, const int* values, int count);
    RMLUI_API void RmlUi_DataModel_SetArrayItemsFloat(void* model_handle, const char* name, const float* values, int count);
    RMLUI_API void RmlUi_DataModel_SetArrayItemsBool(void* model_handle, const char* name, const bool* values, int count);
    RMLUI_API void RmlUi_DataModel_SetArrayItemsString(void* model_handle, const char* name, const char** values, int count);
    RMLUI_API void RmlUi_DataModel_GetArrayItemsString(void* model_handle, const char* name, const char** out_values, int count);


    RMLUI_API void RmlUi_DataModel_DirtyVariable(void* model_handle, const char* name);
    RMLUI_API void RmlUi_DataModel_DirtyAll(void* model_handle);
    typedef int (*RmlUiVariableCallback)(int operation, int node, const char* name, int index, void* value, int* child_kind);
    RMLUI_API bool RmlUi_DataModel_BindCustomVariable(void* model, const char* name, int root_kind, RmlUiVariableCallback callback);
    RMLUI_API void RmlUi_Variable_AddMemberName(void* names, const char* name);

    typedef void (*RmlUiDataModelGetCallback)(void* result);
    typedef void (*RmlUiDataModelSetCallback)(const void* value);
    typedef void (*RmlUiDataModelEventWithArgumentsCallback)(void* event_ptr, const void* arguments, int count);
    RMLUI_API bool RmlUi_DataModel_BindFunction(void* model, const char* name, RmlUiDataModelGetCallback getter, RmlUiDataModelSetCallback setter);
    RMLUI_API bool RmlUi_DataModel_BindEventWithArguments(void* model, const char* name, RmlUiDataModelEventWithArgumentsCallback callback);
    RMLUI_API bool RmlUi_DataModel_BindEventCallback(void* model_handle, const char* name, DataModelEventCallback callback);

    RMLUI_API void RmlUi_DataModel_Destroy(void* model_handle);
    RMLUI_API bool RmlUi_Context_RemoveDataModel(void* context, const char* name);

    // -------------------------------------------------------------------------
    // Decorators
    // -------------------------------------------------------------------------

    RMLUI_API bool RmlUi_RegisterDecoratorInstancer(const char* name, DecoratorInstanceCallback inst_cb, DecoratorReleaseCallback rel_cb, DecoratorRenderCallback rnd_cb);

    // -------------------------------------------------------------------------
    // Specialized Form Control C API
    // -------------------------------------------------------------------------

    RMLUI_API const char* RmlUi_ElementInput_GetValue(void* element);
    RMLUI_API void        RmlUi_ElementInput_SetValue(void* element, const char* value);
    RMLUI_API bool        RmlUi_ElementInput_IsChecked(void* element);
    RMLUI_API void        RmlUi_ElementInput_SetChecked(void* element, bool checked);
    RMLUI_API void        RmlUi_ElementInput_Select(void* element);
    RMLUI_API void        RmlUi_ElementInput_SetSelectionRange(void* element, int selection_start, int selection_end);
    RMLUI_API void        RmlUi_ElementInput_GetSelection(void* element, int* selection_start, int* selection_end, const char** selected_text);
    RMLUI_API bool        RmlUi_ElementInput_IsSubmitted(void* element);
    RMLUI_API void        RmlUi_ElementInput_SetCompositionRange(void* element, int range_start, int range_end);

    RMLUI_API int         RmlUi_ElementSelect_GetSelection(void* element);
    RMLUI_API void        RmlUi_ElementSelect_SetSelection(void* element, int selection);
    RMLUI_API const char* RmlUi_ElementSelect_GetValue(void* element);

    RMLUI_API void        RmlUi_ElementSelect_SetValue(void* element, const char* value);
    RMLUI_API int         RmlUi_ElementSelect_Add(void* element, const char* rml, const char* value, int before, bool selectable);
    RMLUI_API int         RmlUi_ElementSelect_AddElement(void* element, void* option_element, int before);
    RMLUI_API int         RmlUi_ElementSelect_GetNumOptions(void* element);
    RMLUI_API void*       RmlUi_ElementSelect_GetOption(void* element, int index);
    RMLUI_API void        RmlUi_ElementSelect_Remove(void* element, int index);
    RMLUI_API void        RmlUi_ElementSelect_RemoveAll(void* element);
    RMLUI_API void        RmlUi_ElementSelect_ShowSelectBox(void* element);
    RMLUI_API void        RmlUi_ElementSelect_HideSelectBox(void* element);
    RMLUI_API void        RmlUi_ElementSelect_CancelSelectBox(void* element);
    RMLUI_API bool        RmlUi_ElementSelect_IsSelectBoxVisible(void* element);

    RMLUI_API const char* RmlUi_ElementText_GetText(void* element);
    RMLUI_API void        RmlUi_ElementText_SetText(void* element, const char* text);
    RMLUI_API void        RmlUi_ElementText_ClearLines(void* element);

    RMLUI_API void        RmlUi_ElementText_SuppressAutoLayout(void* element);

    RMLUI_API const char* RmlUi_ElementFormControl_GetName(void* element);
    RMLUI_API void        RmlUi_ElementFormControl_SetName(void* element, const char* name);
    RMLUI_API bool        RmlUi_ElementFormControl_IsDisabled(void* element);
    RMLUI_API const char* RmlUi_ElementFormControl_GetValue(void* element);

    RMLUI_API void        RmlUi_ElementFormControl_SetValue(void* element, const char* value);
    RMLUI_API void        RmlUi_ElementFormControl_SetDisabled(void* element, bool disable);
    RMLUI_API bool        RmlUi_ElementFormControl_IsSubmitted(void* element);

    RMLUI_API void RmlUi_ElementForm_Submit(void* element, const char* name, const char* submit_value);

    RMLUI_API void        RmlUi_ElementTabSet_SetNumTabs(void* element, int num_tabs);
    RMLUI_API void        RmlUi_ElementTabSet_SetActiveTab(void* element, int tab_index);
    RMLUI_API int         RmlUi_ElementTabSet_GetActiveTab(void* element);
    RMLUI_API int         RmlUi_ElementTabSet_GetNumTabs(void* element);
    RMLUI_API void        RmlUi_ElementTabSet_SetTab(void* element, int tab_index, const char* rml);
    RMLUI_API void        RmlUi_ElementTabSet_SetPanel(void* element, int tab_index, const char* rml);
    RMLUI_API void        RmlUi_ElementTabSet_RemoveTab(void* element, int tab_index);

    RMLUI_API const char* RmlUi_ElementTextArea_GetValue(void* element);
    RMLUI_API void        RmlUi_ElementTextArea_SetValue(void* element, const char* value);
    RMLUI_API int         RmlUi_ElementTextArea_GetNumColumns(void* element);
    RMLUI_API void        RmlUi_ElementTextArea_SetNumColumns(void* element, int num_columns);
    RMLUI_API int         RmlUi_ElementTextArea_GetNumRows(void* element);
    RMLUI_API void        RmlUi_ElementTextArea_SetNumRows(void* element, int num_rows);
    RMLUI_API int         RmlUi_ElementTextArea_GetMaxLength(void* element);
    RMLUI_API void        RmlUi_ElementTextArea_SetMaxLength(void* element, int max_length);
    RMLUI_API bool        RmlUi_ElementTextArea_GetWordWrap(void* element);
    RMLUI_API void        RmlUi_ElementTextArea_SetWordWrap(void* element, bool word_wrap);
    RMLUI_API void        RmlUi_ElementTextArea_Select(void* element);
    RMLUI_API void        RmlUi_ElementTextArea_SetSelectionRange(void* element, int selection_start, int selection_end);
    RMLUI_API void        RmlUi_ElementTextArea_GetSelection(void* element, int* selection_start, int* selection_end, const char** selected_text);
    RMLUI_API void        RmlUi_ElementTextArea_SetCompositionRange(void* element, int range_start, int range_end);

    RMLUI_API float       RmlUi_ElementProgress_GetValue(void* element);
    RMLUI_API void        RmlUi_ElementProgress_SetValue(void* element, float value);
    RMLUI_API float       RmlUi_ElementProgress_GetMax(void* element);
    RMLUI_API void        RmlUi_ElementProgress_SetMax(void* element, float max_value);

    // -------------------------------------------------------------------------
    // Debugger
    // -------------------------------------------------------------------------

    RMLUI_API bool RmlUi_Debugger_Initialise(void* context);
    RMLUI_API void RmlUi_Debugger_Shutdown();
    RMLUI_API void RmlUi_Debugger_SetContext(void* context);
    RMLUI_API bool RmlUi_Debugger_TrySetContext(void* context);
    RMLUI_API void RmlUi_Debugger_SetVisible(bool visible);
    RMLUI_API bool RmlUi_Debugger_IsVisible();

    // -------------------------------------------------------------------------
    // Plugins
    // -------------------------------------------------------------------------

    RMLUI_API void RmlUi_Lottie_Initialise();
    RMLUI_API void RmlUi_SVG_Initialise();
    RMLUI_API void RmlUi_Lua_Initialise();


    RMLUI_API bool        RmlUi_ElementProgress_GetIntrinsicDimensions(void* element, float* dim_x, float* dim_y, float* ratio);
    RMLUI_API bool        RmlUi_ElementTextArea_GetIntrinsicDimensions(void* element, float* dim_x, float* dim_y, float* ratio);
    RMLUI_API void        RmlUi_ElementTabSet_ProcessDefaultAction(void* element, void* event);
    RMLUI_API void        RmlUi_ElementText_AddLine(void* element, float x, float y, const char* line);
    RMLUI_API void*       RmlUi_Element_GetStyleSheet(void* element);
    RMLUI_API void        RmlUi_Element_GetRelativeOffset(void* element, float* offset_x, float* offset_y);
    RMLUI_API void        RmlUi_Element_GetAbsoluteOffset(void* element, float* offset_x, float* offset_y);
    RMLUI_API void        RmlUi_Element_SetClipArea(void* element, int clip_area);
    RMLUI_API int         RmlUi_Element_GetClipArea(void* element);
    RMLUI_API void*       RmlUi_Element_GetFocusLeafNode(void* element);

    RMLUI_API void        RmlUi_Element_SetScrollableOverflowRectangle(void* element, float x, float y, bool clamp_scroll_offset);
    RMLUI_API int         RmlUi_Element_GetNumBoxes(void* element);
    RMLUI_API bool        RmlUi_Element_GetIntrinsicDimensions(void* element, float* out_width, float* out_height, float* out_ratio);
    RMLUI_API bool        RmlUi_Element_IsReplaced(void* element);
    RMLUI_API bool        RmlUi_Element_IsPointWithinElement(void* element, float x, float y);
    RMLUI_API uint64_t    RmlUi_Element_GetFontFaceHandle(void* element);
    RMLUI_API void        RmlUi_Element_GetContainingBlock(void* element, float* out_width, float* out_height);
    RMLUI_API int         RmlUi_Element_GetPosition(void* element);
    RMLUI_API int         RmlUi_Element_GetFloat(void* element);
    RMLUI_API int         RmlUi_Element_GetDisplay(void* element);
    RMLUI_API bool        RmlUi_Element_Project(void* element, float* io_x, float* io_y);
    RMLUI_API bool        RmlUi_Element_ArePseudoClassesSet(void* element, const char* pseudo_classes);
    RMLUI_API void*       RmlUi_Element_GetContext(void* element);
    RMLUI_API void*       RmlUi_Element_GetRenderManager(void* element);
    RMLUI_API void*       RmlUi_Element_GetOffsetParent(void* element);
    RMLUI_API const char* RmlUi_Element_GetEventDispatcherSummary(void* element);
    RMLUI_API void*       RmlUi_Element_GetClosestScrollableContainer(void* element, float scroll_x, float scroll_y);
    RMLUI_API void*       RmlUi_Element_GetDataModel(void* element);
    RMLUI_API void        RmlUi_Element_ProcessDefaultAction(void* element, void* event);


    RMLUI_API int RmlUi_Context_GetNumDataModels(void* context);
    RMLUI_API void RmlUi_Context_GetDataModels(void* context, const char** out_names, void** out_constructors, int max_count);

    struct RmlUiBoxEdges { float top, right, bottom, left; };
    struct RmlUiLayoutBox { float width, height; RmlUiBoxEdges margin, border, padding; };
    RMLUI_API bool RmlUi_Element_CopyLayoutBox(void* element, int index, RmlUiLayoutBox* box, float* x, float* y);
    RMLUI_API void RmlUi_Element_SetLayoutBox(void* element, const RmlUiLayoutBox* box);
    RMLUI_API void RmlUi_Element_AddLayoutBox(void* element, const RmlUiLayoutBox* box, float x, float y);
    RMLUI_API bool RmlUi_ElementUtilities_BuildBox(void* element, float width, float height, bool inline_element, RmlUiLayoutBox* output);
    RMLUI_API void RmlUi_ElementUtilities_FormatElement(void* element, float width, float height);
    RMLUI_API bool RmlUi_ElementUtilities_GetBoundingBox(void* element, int area, float* left, float* top, float* right, float* bottom);
    RMLUI_API float RmlUi_ElementUtilities_GetDensityIndependentPixelRatio(void* element);
    RMLUI_API bool RmlUi_ElementUtilities_PositionElement(void* element, float x, float y, int anchor);
    RMLUI_API int RmlUi_ElementUtilities_GetStringWidth(void* element, const char* text, size_t length, uint32_t previous);
    RMLUI_API bool RmlUi_ElementUtilities_ApplyTransform(void* element);
    RMLUI_API bool RmlUi_ElementUtilities_GetClippingRegion(void* element, bool force_self, int* x, int* y, int* width, int* height);
    typedef void (*RmlUiClipMaskSnapshotCallback)(int operation, float x, float y, const float* transform,
        const Rml::Vertex* vertices, int vertex_count, const int* indices, int index_count);
    RMLUI_API bool RmlUi_ElementUtilities_CopyClipping(void* element, bool force_self, bool* has_region,
        int* x, int* y, int* width, int* height, RmlUiClipMaskSnapshotCallback callback);
    RMLUI_API bool RmlUi_ElementUtilities_SetClippingRegion(void* element, bool force_self);
    RMLUI_API bool RmlUi_ElementUtilities_ApplyDataViewsControllers(void* element);
    RMLUI_API void RmlUi_Element_SetBox(void* element, void* box);
    RMLUI_API void RmlUi_Element_AddBox(void* element, void* box, float offset_x, float offset_y);
    RMLUI_API void* RmlUi_Element_GetBox(void* element);
    RMLUI_API void* RmlUi_Element_GetBoxByIndex(void* element, int index, float* offset_x, float* offset_y);
    struct RmlUiRenderBoxData {
        float width, height, border_x, border_y;
        RmlUiBoxEdges border;
        float top_left, top_right, bottom_right, bottom_left;
    };
    typedef void (*RmlUiMeshSnapshotCallback)(const Rml::Vertex* vertices, int vertex_count, const int* indices, int index_count);
    RMLUI_API bool RmlUi_Element_CopyRenderBox(void* element, int fill_area, int index, RmlUiRenderBoxData* output);
    RMLUI_API bool RmlUi_RenderBox_Read(const void* box, RmlUiRenderBoxData* output);
    RMLUI_API bool RmlUi_RenderBox_Write(void* box, const RmlUiRenderBoxData* data);
    RMLUI_API bool RmlUi_RenderBox_GenerateMesh(const RmlUiRenderBoxData* data, uint32_t background,
        uint32_t top, uint32_t right, uint32_t bottom, uint32_t left, RmlUiMeshSnapshotCallback result);
    RMLUI_API bool RmlUi_MeshUtilities_GenerateQuad(float x, float y, float width, float height,
        uint32_t color, RmlUiMeshSnapshotCallback result);
    RMLUI_API bool RmlUi_MeshUtilities_GenerateTexturedQuad(float x, float y, float width, float height,
        uint32_t color, float u0, float v0, float u1, float v1, RmlUiMeshSnapshotCallback result);
    RMLUI_API bool RmlUi_MeshUtilities_GenerateLine(float x, float y, float width, float height,
        uint32_t color, RmlUiMeshSnapshotCallback result);
    RMLUI_API bool RmlUi_MeshUtilities_GenerateBackground(const RmlUiRenderBoxData* data, uint32_t color,
        RmlUiMeshSnapshotCallback result);
    RMLUI_API void* RmlUi_Element_GetRenderBox(void* element, int fill_area, int index);
    RMLUI_API void* RmlUi_Element_GetLocalProperty(void* element, const char* name);
    RMLUI_API void* RmlUi_Element_GetLocalPropertyById(void* element, int id);
    RMLUI_API void* RmlUi_Element_GetLocalStyleProperties(void* element);
    RMLUI_API float RmlUi_Element_ResolveLength(void* element, float value, int unit);
    RMLUI_API float RmlUi_Element_ResolveNumericValue(void* element, float value, int unit, float base_value);
    RMLUI_API void* RmlUi_Element_IterateLocalProperties(void* element, void* filter_inherited_by);
    RMLUI_API void RmlUi_Element_SetAttributes(void* element, void* attributes);
    RMLUI_API void* RmlUi_Element_GetStyle(void* element);
    RMLUI_API void* RmlUi_Element_GetEventDispatcher(void* element);
    RMLUI_API void* RmlUi_Element_GetElementBackgroundBorder(void* element);
    RMLUI_API void* RmlUi_Element_GetElementScroll(void* element);
    RMLUI_API void* RmlUi_Element_GetTransformState(void* element);
    RMLUI_API void RmlUi_Element_SetInstancer(void* element, void* instancer);
    RMLUI_API void* RmlUi_Element_GetComputedValues(void* element);

    RMLUI_API int RmlUi_ElementText_GetNumLines(void* element);
    RMLUI_API const char* RmlUi_ElementText_GetLine(void* element, int index, float* x, float* y, int* width);
    RMLUI_API bool RmlUi_ElementText_GenerateLine(void* element, const char** out_line, int* line_length, float* line_width, int line_begin, float maximum_line_width, float right_spacing_width, bool trim_whitespace_prefix, bool decode_escape_characters, bool allow_empty);


    RMLUI_API void RmlUi_RenderBox_Free(void* render_box);
    RMLUI_API void RmlUi_PropertiesIteratorView_Free(void* iterator_view);

} // extern "C"
