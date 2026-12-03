#ifdef _WIN32
#include <combaseapi.h>
#endif
#include "RmlUiWrapper.h"
#include <RmlUi/Core.h>
#include <RmlUi/Core/ElementDocument.h>
#include <RmlUi/Core/Elements/ElementFormControl.h>
#include <RmlUi/Core/Elements/ElementFormControlInput.h>
#include <RmlUi/Core/Elements/ElementFormControlSelect.h>
#include <RmlUi/Core/Elements/ElementTabSet.h>
#include <RmlUi/Core/Elements/ElementForm.h>
#include <RmlUi/Core/Elements/ElementFormControlTextArea.h>
#include <RmlUi/Core/Elements/ElementProgress.h>
#include <RmlUi/Core/ElementText.h>
#include <RmlUi/Core/StyleSheetSpecification.h>
#include <RmlUi/Core/Factory.h>
#include <RmlUi/Core/Decorator.h>
#include <RmlUi/Core/ComputedValues.h>
#include <RmlUi/Core/DecorationTypes.h>
#include <RmlUi/Core/Plugin.h>
#include <RmlUi/Core/TextInputContext.h>
#include <RmlUi/Core/TextInputHandler.h>
#include <RmlUi/Core/StyleSheetContainer.h>
#include <list>
#include <unordered_set>
#include <RmlUi/Debugger.h>

#include <cstdio>
#include <charconv>
#include <string>
#include <unordered_map>
#include <vector>
#include <variant>

// Forward declarations for Lottie and SVG plugin initializers
namespace Rml {
namespace Lottie {
    void Initialise();
}
namespace SVG {
    void Initialise();
}
namespace Lua {
    void Initialise();
}
}

#include "InteropExceptions.h"
#include "PropertyStorage.h"
#include "ManagedVariable.h"
#include "FontEngineBridge.h"

// ─────────────────────────────────────────────────────────────────────────────
// String scratch buffers
// ─────────────────────────────────────────────────────────────────────────────

// WARNING & ARCHITECTURE NOTE:
// The thread-local string scratch buffer per Tag struct is safe *only* as long as each
// returned native string pointer is fully consumed (i.e. marshaled into a managed C# string)
// before the next call using the exact same Tag on the same thread.
// If a future call site or native wrapper function holds onto two returned pointers across two
// calls to the same tagged template function on the same thread, the second call will silently
// overwrite the contents of the first buffer.
//
// Every string-returning P/Invoke in Managed/RmlUiNative.cs immediately copies the string
// via Marshal.PtrToStringUTF8 or PtrToString before returning or executing subsequent P/Invokes,
// satisfying this safety invariant. Maintainers adding new string-returning C APIs must define
// a unique Tag struct type per API call site or ensure multiple outputs use distinct Tags.
template <typename Tag>
static const char* to_cstr_unique(const Rml::String& s) {
    static thread_local std::string buf;
    buf = s;
    return buf.c_str();
}

struct TitleTag {};
struct SourceUrlTag {};
struct ClassNamesTag {};
struct InnerRmlTag {};
struct PropertyTag {};
struct DataModelStringTag {};
struct DataModelArrayStringTag {};
struct EventTypeTag {};
struct EventParamTag {};
struct InputValTag {};
struct SelectValTag {};
struct FormControlValTag {};
struct AttributeValTag {};
struct TextAreaValTag {};
struct TextValTag {};
struct BaseTagTag {};
struct LogTag {};
struct AddressTag {};
struct AttributeNameTag {};
struct AttributeValIdxTag {};
struct PseudoClassTag {};
struct TagNameTag {};
struct IdTag {};


// ─────────────────────────────────────────────────────────────────────────────
// Render / System / File interface implementations
// ─────────────────────────────────────────────────────────────────────────────

static RenderCallbacks g_renderCallbacks = {};
static AdvancedRenderCallbacks g_advancedRenderCallbacks = {};
static SystemCallbacks g_systemCallbacks = {};
static FileCallbacks   g_fileCallbacks   = {};

class NativeSystemInterface : public Rml::SystemInterface {
public:

    double GetElapsedTime() override {
        return g_systemCallbacks.get_elapsed_time ? g_systemCallbacks.get_elapsed_time() : 0.0;
    }

    int TranslateString(Rml::String& translated, const Rml::String& input) override {
        if (g_systemCallbacks.translate_string) {
            char* translated_ptr = nullptr;
            int result = g_systemCallbacks.translate_string(&translated_ptr, input.c_str());
            if (translated_ptr) {
                translated = translated_ptr;
                // Free memory allocated by managed code via CoTaskMemAlloc
                #ifdef _WIN32
                CoTaskMemFree(translated_ptr);
                #else
                free(translated_ptr);
                #endif
            }
            return result;
        }
        return Rml::SystemInterface::TranslateString(translated, input);
    }

    void JoinPath(Rml::String& translated_path, const Rml::String& document_path, const Rml::String& path) override {
        if (g_systemCallbacks.join_path) {
            char* translated_ptr = nullptr;
            g_systemCallbacks.join_path(&translated_ptr, document_path.c_str(), path.c_str());
            if (translated_ptr) {
                translated_path = translated_ptr;
                #ifdef _WIN32
                CoTaskMemFree(translated_ptr);
                #else
                free(translated_ptr);
                #endif
            }
        } else {
            Rml::SystemInterface::JoinPath(translated_path, document_path, path);
        }
    }

    bool LogMessage(Rml::Log::Type type, const Rml::String& message) override {

        return g_systemCallbacks.log_message ? g_systemCallbacks.log_message((int)type, message.c_str()) : true;
    }
    void SetClipboardText(const Rml::String& text) override {
        if (g_systemCallbacks.set_clipboard_text) g_systemCallbacks.set_clipboard_text(text.c_str());
    }
    void GetClipboardText(Rml::String& text) override {
        if (g_systemCallbacks.get_clipboard_text) {
            char* res = g_systemCallbacks.get_clipboard_text();
            if (res) {
                text = res;
                #ifdef _WIN32
                CoTaskMemFree(res);
                #else
                free(res);
                #endif
            }
        }
    }
    void SetMouseCursor(const Rml::String& cursor_name) override {
        if (g_systemCallbacks.set_mouse_cursor) g_systemCallbacks.set_mouse_cursor(cursor_name.c_str());
    }
    void ActivateKeyboard(Rml::Vector2f caret_position, float line_height) override {
        if (g_systemCallbacks.activate_keyboard) g_systemCallbacks.activate_keyboard(caret_position.x, caret_position.y, line_height);
    }
    void DeactivateKeyboard() override {
        if (g_systemCallbacks.deactivate_keyboard) g_systemCallbacks.deactivate_keyboard();
    }
};

class NativeRenderInterface : public Rml::RenderInterface {
public:
    Rml::CompiledGeometryHandle CompileGeometry(Rml::Span<const Rml::Vertex> v, Rml::Span<const int> idx) override {
        return g_renderCallbacks.compile_geometry
            ? reinterpret_cast<Rml::CompiledGeometryHandle>(g_renderCallbacks.compile_geometry(v.data(), (int)v.size(), idx.data(), (int)idx.size()))
            : 0;
    }
    void RenderGeometry(Rml::CompiledGeometryHandle g, Rml::Vector2f t, Rml::TextureHandle tex) override {
        if (g_renderCallbacks.render_geometry)
            g_renderCallbacks.render_geometry(reinterpret_cast<void*>(g), t.x, t.y, reinterpret_cast<void*>(tex));
    }
    void ReleaseGeometry(Rml::CompiledGeometryHandle g) override {
        if (g_renderCallbacks.release_geometry) g_renderCallbacks.release_geometry(reinterpret_cast<void*>(g));
    }
    Rml::TextureHandle LoadTexture(Rml::Vector2i& dims, const Rml::String& source) override {
        if (!g_renderCallbacks.load_texture) return 0;
        int w = 0, h = 0;
        void* t = g_renderCallbacks.load_texture(&w, &h, source.c_str());
        dims = { w, h };
        return reinterpret_cast<Rml::TextureHandle>(t);
    }
    Rml::TextureHandle GenerateTexture(Rml::Span<const Rml::byte> src, Rml::Vector2i dims) override {
        return g_renderCallbacks.generate_texture
            ? reinterpret_cast<Rml::TextureHandle>(g_renderCallbacks.generate_texture(src.data(), dims.x, dims.y))
            : 0;
    }
    void ReleaseTexture(Rml::TextureHandle t) override {
        if (g_renderCallbacks.release_texture) g_renderCallbacks.release_texture(reinterpret_cast<void*>(t));
    }
    void EnableScissorRegion(bool e) override {
        if (g_renderCallbacks.enable_scissor) g_renderCallbacks.enable_scissor(e);
    }
    void SetScissorRegion(Rml::Rectanglei r) override {
        if (g_renderCallbacks.set_scissor) g_renderCallbacks.set_scissor(r.Left(), r.Top(), r.Width(), r.Height());
    }
    void SetTransform(const Rml::Matrix4f* transform) override {
        if (g_renderCallbacks.set_transform) {
            g_renderCallbacks.set_transform(transform ? transform->data() : nullptr);
        }
    }
    void EnableClipMask(bool enable) override {
        if (g_renderCallbacks.enable_clip_mask) g_renderCallbacks.enable_clip_mask(enable);
    }
    void RenderToClipMask(Rml::ClipMaskOperation op, Rml::CompiledGeometryHandle g, Rml::Vector2f t) override {
        if (g_renderCallbacks.render_to_clip_mask)
            g_renderCallbacks.render_to_clip_mask(static_cast<int>(op), reinterpret_cast<void*>(g), t.x, t.y);
    }
    Rml::LayerHandle PushLayer() override {
        return g_renderCallbacks.push_layer
            ? reinterpret_cast<Rml::LayerHandle>(g_renderCallbacks.push_layer())
            : 0;
    }
    void PopLayer() override {
        if (g_renderCallbacks.pop_layer) g_renderCallbacks.pop_layer();
    }
    void CompositeLayers(Rml::LayerHandle src, Rml::LayerHandle dst, Rml::BlendMode mode, Rml::Span<const Rml::CompiledFilterHandle> filters) override {
        if (g_advancedRenderCallbacks.composite_layers)
            g_advancedRenderCallbacks.composite_layers(reinterpret_cast<void*>(src), reinterpret_cast<void*>(dst),
                static_cast<int>(mode), filters.data(), static_cast<int>(filters.size()));
        else if (g_renderCallbacks.composite_layers)
            g_renderCallbacks.composite_layers(reinterpret_cast<void*>(src), reinterpret_cast<void*>(dst), static_cast<int>(mode));
    }

    Rml::TextureHandle SaveLayerAsTexture() override {
        const auto callback = g_advancedRenderCallbacks.save_layer_as_texture;
        return callback ? reinterpret_cast<Rml::TextureHandle>(callback()) : 0;
    }
    Rml::CompiledFilterHandle SaveLayerAsMaskImage() override {
        const auto callback = g_advancedRenderCallbacks.save_layer_as_mask_image;
        return callback ? reinterpret_cast<Rml::CompiledFilterHandle>(callback()) : 0;
    }
    Rml::CompiledFilterHandle CompileFilter(const Rml::String& name, const Rml::Dictionary& parameters) override {
        const auto callback = g_advancedRenderCallbacks.compile_filter;
        return callback ? reinterpret_cast<Rml::CompiledFilterHandle>(callback(name.c_str(), &parameters)) : 0;
    }
    void ReleaseFilter(Rml::CompiledFilterHandle filter) override {
        if (const auto callback = g_advancedRenderCallbacks.release_filter)
            callback(reinterpret_cast<void*>(filter));
    }
    Rml::CompiledShaderHandle CompileShader(const Rml::String& name, const Rml::Dictionary& parameters) override {
        const auto callback = g_advancedRenderCallbacks.compile_shader;
        return callback ? reinterpret_cast<Rml::CompiledShaderHandle>(callback(name.c_str(), &parameters)) : 0;
    }
    void RenderShader(Rml::CompiledShaderHandle shader, Rml::CompiledGeometryHandle geometry,
        Rml::Vector2f translation, Rml::TextureHandle texture) override {
        if (const auto callback = g_advancedRenderCallbacks.render_shader)
            callback(reinterpret_cast<void*>(shader), reinterpret_cast<void*>(geometry),
                translation.x, translation.y, reinterpret_cast<void*>(texture));
    }
    void ReleaseShader(Rml::CompiledShaderHandle shader) override {
        if (const auto callback = g_advancedRenderCallbacks.release_shader)
            callback(reinterpret_cast<void*>(shader));
    }
};

class NativeFileInterface : public Rml::FileInterface {
    struct OpenFile {
        FileCallbacks callbacks{};
        uintptr_t managed_handle = 0;
        std::FILE* disk = nullptr;
    };

public:
    Rml::FileHandle Open(const Rml::String& path) override {
        auto file = std::make_unique<OpenFile>();
        file->callbacks = g_fileCallbacks;
        if (file->callbacks.open_file)
            file->managed_handle = file->callbacks.open_file(path.c_str());
        else
            file->disk = std::fopen(path.c_str(), "rb");
        if (!file->disk && !file->managed_handle) return 0;
        return reinterpret_cast<Rml::FileHandle>(file.release());
    }

    void Close(Rml::FileHandle handle) override {
        std::unique_ptr<OpenFile> file(reinterpret_cast<OpenFile*>(handle));
        if (!file) return;
        if (file->disk)
            std::fclose(file->disk);
        else if (file->callbacks.close_file)
            file->callbacks.close_file(file->managed_handle);
    }

    size_t Read(void* buffer, size_t size, Rml::FileHandle handle) override {
        auto* file = reinterpret_cast<OpenFile*>(handle);
        if (!file) return 0;
        if (file->disk) return std::fread(buffer, 1, size, file->disk);
        return file->callbacks.read_file ? file->callbacks.read_file(buffer, size, file->managed_handle) : 0;
    }

    bool Seek(Rml::FileHandle handle, long offset, int origin) override {
        auto* file = reinterpret_cast<OpenFile*>(handle);
        if (!file) return false;
        if (file->disk) return std::fseek(file->disk, offset, origin) == 0;
        return file->callbacks.seek_file && file->callbacks.seek_file(file->managed_handle, static_cast<int64_t>(offset), origin);
    }

    size_t Tell(Rml::FileHandle handle) override {
        auto* file = reinterpret_cast<OpenFile*>(handle);
        if (!file) return 0;
        if (file->disk) {
            const long position = std::ftell(file->disk);
            return position >= 0 ? static_cast<size_t>(position) : 0;
        }
        return file->callbacks.tell_file ? file->callbacks.tell_file(file->managed_handle) : 0;
    }

    size_t Length(Rml::FileHandle handle) override {
        auto* file = reinterpret_cast<OpenFile*>(handle);
        if (!file) return 0;
        if (!file->disk && file->callbacks.length_file)
            return file->callbacks.length_file(file->managed_handle);
        return Rml::FileInterface::Length(handle);
    }
};

class NativeTextInputHandler final : public Rml::TextInputHandler {
public:
    explicit NativeTextInputHandler(RmlUiTextInputCallback callback) : callback(callback) {}

    void OnActivate(Rml::TextInputContext* input) override { callback(input, 0); }
    void OnDeactivate(Rml::TextInputContext* input) override { callback(input, 1); }
    void OnDestroy(Rml::TextInputContext* input) override { callback(input, 2); }

private:
    RmlUiTextInputCallback callback;
};

static int g_pluginCallbackDepth = 0;

class NativePlugin final : public Rml::Plugin {
public:
    NativePlugin(int event_classes, RmlUiPluginCallback callback) : event_classes(event_classes), callback(callback) {}

    int GetEventClasses() override { return event_classes; }
    void OnInitialise() override { Notify(0); }
    void OnShutdown() override { Notify(1); }
    void OnContextCreate(Rml::Context* context) override { Notify(2, context); }
    void OnContextDestroy(Rml::Context* context) override { Notify(3, context); }
    void OnDocumentOpen(Rml::Context* context, const Rml::String& path) override { Notify(4, context, path.c_str()); }
    void OnDocumentLoad(Rml::ElementDocument* document) override { Notify(5, document); }
    void OnDocumentUnload(Rml::ElementDocument* document) override { Notify(6, document); }
    void OnElementCreate(Rml::Element* element) override { Notify(7, element); }
    void OnElementDestroy(Rml::Element* element) override { Notify(8, element); }
    void OnDataModelCreate(Rml::Context* context, const Rml::String& name) override { Notify(9, context, name.c_str()); }
    void OnDataModelDestroy(Rml::Context* context, const Rml::String& name) override { Notify(10, context, name.c_str()); }

    bool registered = true;

private:
    void Notify(int notification, void* subject = nullptr, const char* detail = nullptr) const {
        struct CallbackScope {
            CallbackScope() { ++g_pluginCallbackDepth; }
            ~CallbackScope() { --g_pluginCallbackDepth; }
        } scope;
        callback(notification, subject, detail);
    }

    int event_classes;
    RmlUiPluginCallback callback;
};

static std::unordered_map<void*, std::unique_ptr<NativePlugin>> g_plugins;
static Rml::TextInputHandler g_defaultTextInputHandler;
static std::shared_ptr<NativeTextInputHandler> g_globalTextInputHandler;
static std::unordered_map<Rml::String, std::shared_ptr<NativeTextInputHandler>> g_textInputHandlers;
static NativeSystemInterface g_systemInterface;
static NativeRenderInterface g_renderInterface;
static NativeFileInterface   g_fileInterface;

// ─────────────────────────────────────────────────────────────────────────────
// Event listener
// ─────────────────────────────────────────────────────────────────────────────

struct EventListenerKey {
    void* element;
    std::string event_name;
    EventListenerCallback callback;
    bool in_capture_phase;

    bool operator==(const EventListenerKey& other) const {
        return element == other.element &&
               event_name == other.event_name &&
               callback == other.callback &&
               in_capture_phase == other.in_capture_phase;
    }
};

struct EventListenerKeyHash {
    std::size_t operator()(const EventListenerKey& k) const {
        std::size_t h1 = std::hash<void*>{}(k.element);
        std::size_t h2 = std::hash<std::string>{}(k.event_name);
        std::size_t h3 = std::hash<EventListenerCallback>{}(k.callback);
        std::size_t h4 = std::hash<bool>{}(k.in_capture_phase);
        return h1 ^ (h2 << 1) ^ (h3 << 2) ^ (h4 << 3);
    }
};

class NativeEventListener;
static std::unordered_map<EventListenerKey, NativeEventListener*, EventListenerKeyHash> g_eventListeners;

class NativeEventListener : public Rml::EventListener {
    EventListenerKey m_key;
public:
    NativeEventListener(const EventListenerKey& key) : m_key(key) {}
    void ProcessEvent(Rml::Event& event) override {
        if (!m_key.callback) return;
        Rml::Element* current = event.GetCurrentElement();
        Rml::Element* t = event.GetTargetElement();
        const char* el_id = (current && !current->GetId().empty()) ? current->GetId().c_str() : "";
        const char* target_id = (t && !t->GetId().empty()) ? t->GetId().c_str() : "";
        m_key.callback(&event, event.GetType().c_str(), el_id, target_id);
    }
    void OnDetach(Rml::Element*) override {
        g_eventListeners.erase(m_key);
        delete this;
    }
};

// ─────────────────────────────────────────────────────────────────────────────
// Data Model store
// ─────────────────────────────────────────────────────────────────────────────

using DmVariant = std::variant<std::string, float, int, bool>;

struct ManagedDataTypeRegister {
    Rml::DataTypeRegister registry;
    std::unordered_set<Rml::String> transform_names = {"to_lower", "to_upper", "format", "round"};
};
using DataTypeRegisterHandle = std::shared_ptr<ManagedDataTypeRegister>;

struct DataModelStore {
    DataTypeRegisterHandle registry;
    std::vector<std::shared_ptr<void>> custom_variables;
    Rml::DataModelHandle                                                   handle;
    std::unordered_map<std::string, std::shared_ptr<DmVariant>>            vars;
    std::unordered_map<std::string, std::vector<std::string>>             string_arrays;
};

static std::unordered_map<void*, Rml::DataModelConstructor> g_constructors;

// ─────────────────────────────────────────────────────────────────────────────
// Custom Decorator Implementation
// ─────────────────────────────────────────────────────────────────────────────

class ManagedDecorator : public Rml::Decorator {
    void*                    m_instanceData;
    DecoratorRenderCallback  m_renderCb;
    DecoratorReleaseCallback m_releaseCb;
public:
    ManagedDecorator(void* instData, DecoratorRenderCallback rndCb, DecoratorReleaseCallback relCb)
        : m_instanceData(instData), m_renderCb(rndCb), m_releaseCb(relCb) {}

    void SetInstanceData(void* data) { m_instanceData = data; }

    ~ManagedDecorator() override {
        if (m_releaseCb && m_instanceData) {
            m_releaseCb(m_instanceData);
        }
    }

    Rml::DecoratorDataHandle GenerateElementData(Rml::Element* element, Rml::BoxArea paint_area) const override {
        return reinterpret_cast<Rml::DecoratorDataHandle>(element);
    }

    void ReleaseElementData(Rml::DecoratorDataHandle element_data) const override {}

    void RenderElement(Rml::Element* element, Rml::DecoratorDataHandle element_data) const override {
        if (m_renderCb) {
            m_renderCb(m_instanceData, (void*)element, (void*)element_data);
        }
    }
};

class ManagedDecoratorInstancer : public Rml::DecoratorInstancer {
    DecoratorInstanceCallback m_instanceCb;
    DecoratorReleaseCallback  m_releaseCb;
    DecoratorRenderCallback   m_renderCb;
    Rml::PropertyId m_valueId;
public:
    ManagedDecoratorInstancer(DecoratorInstanceCallback instCb, DecoratorReleaseCallback relCb, DecoratorRenderCallback rndCb)
        : m_instanceCb(instCb), m_releaseCb(relCb), m_renderCb(rndCb) {
        m_valueId = RegisterProperty("value", Rml::String()).AddParser("string").GetId();
        RegisterShorthand("decorator", "value", Rml::ShorthandType::FallThrough);
    }

    std::shared_ptr<Rml::Decorator> InstanceDecorator(const Rml::String& name, const Rml::PropertyDictionary& properties, const Rml::DecoratorInstancerInterface&) override {
        // Allocate the decorator before requesting a managed instance so allocation
        // failure cannot strand a GCHandle returned by the callback.
        const auto* property = properties.GetProperty(m_valueId);
        const Rml::String value = property ? property->Get<Rml::String>() : Rml::String();
        auto decorator = std::make_shared<ManagedDecorator>(nullptr, m_renderCb, m_releaseCb);
        void* instance = m_instanceCb ? m_instanceCb(name.c_str(), value.c_str()) : nullptr;
        if (!instance) return nullptr;
        decorator->SetInstanceData(instance);
        return decorator;
    }
};

static std::vector<std::unique_ptr<ManagedDecoratorInstancer>> g_decoratorInstancers;

// ─────────────────────────────────────────────────────────────────────────────
// Begin C API
// ─────────────────────────────────────────────────────────────────────────────

static Rml::TouchList MakeTouchList(const RmlUiTouch* touches, int count) {
    Rml::TouchList result;
    if (!touches || count <= 0) return result;
    result.reserve(count);
    for (int i = 0; i < count; ++i)
        result.push_back({touches[i].id, {touches[i].x, touches[i].y}});
    return result;
}

static void* CreateContextWithHandler(const char* name, int w, int h, std::shared_ptr<NativeTextInputHandler> handler) {
    if (!name) return nullptr;
    if (!handler) return Rml::CreateContext(name, {w, h});
    if (Rml::GetContext(name)) return nullptr;
    auto [it, inserted] = g_textInputHandlers.try_emplace(name, std::move(handler));
    if (!inserted) return nullptr;
    try {
        auto* context = Rml::CreateContext(name, {w, h}, nullptr, it->second.get());
        if (!context) g_textInputHandlers.erase(it);
        return context;
    } catch (...) {
        g_textInputHandlers.erase(name);
        throw;
    }
}

static std::string FormatDataModelFloat(float value) {
    char buffer[64];
    const auto formatted = std::to_chars(buffer, buffer + sizeof(buffer), value);
    return formatted.ec == std::errc{} ? std::string(buffer, formatted.ptr) : std::string();
}

extern "C" {

// ── Callbacks ────────────────────────────────────────────────────────────────

void RmlUi_SetAdvancedRenderCallbacks(const AdvancedRenderCallbacks* callbacks) {
    g_advancedRenderCallbacks = callbacks ? *callbacks : AdvancedRenderCallbacks{};
}

void RmlUi_RenderEffect_EnumerateParameters(const void* parameters, RmlUiRenderParameterCallback callback) {
    RMLUI_TRY
    if (!parameters || !callback) return;
    const auto& dictionary = *static_cast<const Rml::Dictionary*>(parameters);
    for (const auto& entry : dictionary)
        callback(entry.first.c_str(), &entry.second);
    RMLUI_CATCH_VOID
}

void RmlUi_RenderEffect_EnumerateColorStops(const void* input, RmlUiColorStopCallback callback) {
    RMLUI_TRY
    if (!input || !callback) return;
    const auto& value = *static_cast<const Rml::Variant*>(input);
    if (value.GetType() != Rml::Variant::COLORSTOPLIST) return;
    for (const auto& stop : value.GetReference<Rml::ColorStopList>())
        callback(stop.position.number, static_cast<uint32_t>(stop.position.unit),
            stop.color.red, stop.color.green, stop.color.blue, stop.color.alpha);
    RMLUI_CATCH_VOID
}

void RmlUi_SetRenderCallbacks(RenderCallbacks cb) {
    RMLUI_TRY
    g_renderCallbacks = cb;
    RMLUI_CATCH_VOID
}
void RmlUi_SetSystemCallbacks(SystemCallbacks cb) {
    RMLUI_TRY
    g_systemCallbacks = cb;
    RMLUI_CATCH_VOID
}
void RmlUi_SetFileCallbacks(FileCallbacks cb)     {
    RMLUI_TRY
    g_fileCallbacks = cb;
    RMLUI_CATCH_VOID
}

// ── Lifecycle ────────────────────────────────────────────────────────────────

static bool g_initialised = false;
static Rml::Context* g_debuggerTarget = nullptr;
static bool g_initialising = false;

bool RmlUi_SetFontEngineCallback(RmlUiFontEngineCallback callback) {
    if (g_initialised || g_initialising) return false;
    return ConfigureManagedFontEngine(callback);
}

bool RmlUi_Initialise() {
    RMLUI_TRY
    if (g_initialised) return true;
    if (g_initialising) return false;
    struct InitialiseScope {
        InitialiseScope() { g_initialising = true; }
        ~InitialiseScope() { g_initialising = false; }
    } scope;
    PrepareManagedFontEngine();
    Rml::SetSystemInterface(&g_systemInterface);
    Rml::SetRenderInterface(&g_renderInterface);
    Rml::SetFileInterface(&g_fileInterface);
    Rml::SetTextInputHandler(g_globalTextInputHandler
        ? static_cast<Rml::TextInputHandler*>(g_globalTextInputHandler.get()) : &g_defaultTextInputHandler);
    g_initialised = Rml::Initialise();
    if (g_initialised) EnablePropertyStorage();
    return g_initialised;
    RMLUI_CATCH_RET(false)
}
struct VersionTag {};

struct ContextNameTag {};
struct InputSelTextTag {};
struct FormControlNameTag {};
struct TextAreaSelTextTag {};


const char* RmlUi_GetVersion() {
    RMLUI_TRY
    return to_cstr_unique<VersionTag>(Rml::GetVersion());
    RMLUI_CATCH_RET(nullptr)
}

void* RmlUi_GetContextByName(const char* name) {
    RMLUI_TRY
    return g_initialised && name ? Rml::GetContext(name) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

void* RmlUi_GetContextByIndex(int index) {
    RMLUI_TRY
    return g_initialised ? Rml::GetContext(index) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

int RmlUi_GetNumContexts() {
    RMLUI_TRY
    return g_initialised ? Rml::GetNumContexts() : 0;
    RMLUI_CATCH_RET(0)
}

void* RmlUi_RegisterPlugin(int event_classes, RmlUiPluginCallback callback) {
    RMLUI_TRY
    if (!callback || g_pluginCallbackDepth || (event_classes & ~Rml::Plugin::EVT_ALL)) return nullptr;
    auto plugin = std::make_unique<NativePlugin>(event_classes, callback);
    auto* handle = plugin.get();
    g_plugins.emplace(handle, std::move(plugin));
    try {
        Rml::RegisterPlugin(handle);
    } catch (...) {
        Rml::UnregisterPlugin(handle);
        g_plugins.erase(handle);
        throw;
    }
    return handle;
    RMLUI_CATCH_RET(nullptr)
}

bool RmlUi_UnregisterPlugin(void* plugin) {
    RMLUI_TRY
    if (g_pluginCallbackDepth) return false;
    auto it = g_plugins.find(plugin);
    if (it == g_plugins.end()) return false;
    if (it->second->registered)
        Rml::UnregisterPlugin(it->second.get());
    g_plugins.erase(it);
    return true;
    RMLUI_CATCH_RET(false)
}

uint16_t RmlUi_RegisterEventType(const char* type, bool interruptible, bool bubbles, int default_action_phase) {
    RMLUI_TRY
    if (!g_initialised || !type) return 0;
    const auto phase = static_cast<Rml::DefaultActionPhase>(default_action_phase);
    switch (phase) {
        case Rml::DefaultActionPhase::None:
        case Rml::DefaultActionPhase::Target:
        case Rml::DefaultActionPhase::TargetAndBubble:
            return static_cast<uint16_t>(Rml::RegisterEventType(type, interruptible, bubbles, phase));
    }
    return 0;
    RMLUI_CATCH_RET(0)
}

void RmlUi_GetTextureSourceList(RmlUiTextureSourceCallback callback) {
    RMLUI_TRY
    if (callback) {
        for (const auto& source : Rml::GetTextureSourceList())
            callback(source.c_str());
    }
    RMLUI_CATCH_VOID
}

bool RmlUi_ReleaseTexture(const char* source) {
    RMLUI_TRY
    return g_initialised && source && Rml::ReleaseTexture(source);
    RMLUI_CATCH_RET(false)
}

void RmlUi_ReleaseRenderManagers() {
    RMLUI_TRY
    if (g_initialised) Rml::ReleaseRenderManagers();
    RMLUI_CATCH_VOID
}

void RmlUi_ReleaseTextures() {
    RMLUI_TRY
    Rml::ReleaseTextures();
    RMLUI_CATCH_VOID
}

void RmlUi_ReleaseCompiledGeometry() {
    RMLUI_TRY
    Rml::ReleaseCompiledGeometry();
    RMLUI_CATCH_VOID
}

void RmlUi_ReleaseFontResources() {
    RMLUI_TRY
    Rml::ReleaseFontResources();
    RMLUI_CATCH_VOID
}

static std::list<std::vector<Rml::byte>> g_fontData;
static std::unordered_map<Rml::StyleSheetContainer*, std::shared_ptr<Rml::StyleSheetContainer>> g_styleSheetContainers;

void RmlUi_Shutdown() {
    RMLUI_TRY
    g_debuggerTarget = nullptr;
    if (!g_initialised || g_pluginCallbackDepth) return;
    g_styleSheetContainers.clear();
    ClearPropertyStorage();
    Rml::Shutdown();
    g_decoratorInstancers.clear();
    ClearManagedFontEffects();
    for (auto& entry : g_plugins) entry.second->registered = false;
    g_textInputHandlers.clear();
    g_fontData.clear();
    g_initialised = false;
    RMLUI_CATCH_VOID
}

void RmlUi_Log_Message(int log_type, const char* message) {
    RMLUI_TRY
    if (message) {
        Rml::Log::Message((Rml::Log::Type)log_type, "%s", message);
    }
    RMLUI_CATCH_VOID
}

void RmlUi_Log_ParseError(const char* filename, int line_number, const char* message) {
    RMLUI_TRY
    if (filename && message)
        Rml::Log::ParseError(filename, line_number, "%s", message);
    RMLUI_CATCH_VOID
}


bool RmlUi_LoadFontFace(const char* path) {
    return RmlUi_LoadFontFaceWithOptions(path, false, 0, 0);
}

bool RmlUi_LoadFontFaceWithOptions(const char* path, bool fallback, int weight, int face_index) {
    RMLUI_TRY
    return g_initialised && path && weight >= 0 && weight <= 1000 && face_index >= 0
        && Rml::LoadFontFace(path, fallback, static_cast<Rml::Style::FontWeight>(weight), face_index);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_LoadFontFaceWithFamily(const char* path, const char* family, bool italic, int weight, bool fallback, int face_index) {
    if (!g_initialised || !path || !family || weight < 0 || weight > 1000 || face_index < 0) return false;
    RMLUI_TRY
    const auto style = italic ? Rml::Style::FontStyle::Italic : Rml::Style::FontStyle::Normal;
    return Rml::LoadFontFace(path, family, style, static_cast<Rml::Style::FontWeight>(weight), fallback, face_index);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_LoadFontFaceFromMemory(const unsigned char* data, int size, const char* family, bool is_fallback) {
    return RmlUi_LoadFontFaceFromMemoryWithOptions(data, size, family, false, 400, is_fallback, 0);
}

bool RmlUi_LoadFontFaceFromMemoryWithOptions(const unsigned char* data, int size, const char* family,
    bool italic, int weight, bool fallback, int face_index) {
    RMLUI_TRY
    if (!g_initialised || !data || size <= 0 || !family || weight < 0 || weight > 1000 || face_index < 0)
        return false;
    // RmlUi borrows the memory until shutdown. Keep an independent allocation for each loaded face.
    auto bytes = g_fontData.emplace(g_fontData.end(), data, data + size);
    const auto style = italic ? Rml::Style::FontStyle::Italic : Rml::Style::FontStyle::Normal;
    if (Rml::LoadFontFace({bytes->data(), bytes->size()}, family, style,
        static_cast<Rml::Style::FontWeight>(weight), fallback, face_index))
        return true;
    g_fontData.erase(bytes);
    return false;
    RMLUI_CATCH_RET(false)
}

// ── Context: Lifecycle & Dimensions ──────────────────────────────────────────

bool RmlUi_SetTextInputHandler(RmlUiTextInputCallback callback) {
    RMLUI_TRY
    auto handler = callback ? std::make_shared<NativeTextInputHandler>(callback) : nullptr;
    Rml::SetTextInputHandler(handler ? static_cast<Rml::TextInputHandler*>(handler.get()) : &g_defaultTextInputHandler);
    g_globalTextInputHandler = std::move(handler);
    return true;
    RMLUI_CATCH_RET(false)
}

void* RmlUi_GetTextInputHandler() {
    return Rml::GetTextInputHandler();
}

void* RmlUi_CreateContextWithTextInput(const char* name, int w, int h, RmlUiTextInputCallback callback) {
    RMLUI_TRY
    return callback ? CreateContextWithHandler(name, w, h, std::make_shared<NativeTextInputHandler>(callback)) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

bool RmlUi_TextInputContext_GetBoundingBox(void* input, float* x, float* y, float* width, float* height) {
    RMLUI_TRY
    Rml::Rectanglef box;
    if (!input || !x || !y || !width || !height || !static_cast<Rml::TextInputContext*>(input)->GetBoundingBox(box))
        return false;
    *x = box.Left();
    *y = box.Top();
    *width = box.Width();
    *height = box.Height();
    return true;
    RMLUI_CATCH_RET(false)
}

void RmlUi_TextInputContext_GetSelectionRange(void* input, int* start, int* end) {
    RMLUI_TRY
    if (input && start && end) static_cast<Rml::TextInputContext*>(input)->GetSelectionRange(*start, *end);
    RMLUI_CATCH_VOID
}

void RmlUi_TextInputContext_SetSelectionRange(void* input, int start, int end) {
    RMLUI_TRY
    if (input) static_cast<Rml::TextInputContext*>(input)->SetSelectionRange(start, end);
    RMLUI_CATCH_VOID
}

void RmlUi_TextInputContext_SetCursorPosition(void* input, int position) {
    RMLUI_TRY
    if (input) static_cast<Rml::TextInputContext*>(input)->SetCursorPosition(position);
    RMLUI_CATCH_VOID
}

void RmlUi_TextInputContext_SetText(void* input, const char* text, int start, int end) {
    RMLUI_TRY
    if (input && text) static_cast<Rml::TextInputContext*>(input)->SetText(Rml::String(text), start, end);
    RMLUI_CATCH_VOID
}

void RmlUi_TextInputContext_SetCompositionRange(void* input, int start, int end) {
    RMLUI_TRY
    if (input) static_cast<Rml::TextInputContext*>(input)->SetCompositionRange(start, end);
    RMLUI_CATCH_VOID
}

void RmlUi_TextInputContext_CommitComposition(void* input, const char* text) {
    RMLUI_TRY
    if (input && text) static_cast<Rml::TextInputContext*>(input)->CommitComposition(Rml::String(text));
    RMLUI_CATCH_VOID
}

void* RmlUi_CreateContext(const char* name, int w, int h) {
    RMLUI_TRY
    return CreateContextWithHandler(name, w, h, g_globalTextInputHandler);
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_DestroyContext(void* ctx) {
    RMLUI_TRY
    if (ctx) {
        if (ctx == g_debuggerTarget) g_debuggerTarget = nullptr;
        const Rml::String name = static_cast<Rml::Context*>(ctx)->GetName();
        if (Rml::RemoveContext(name)) g_textInputHandlers.erase(name);
    }
    RMLUI_CATCH_VOID
}
void RmlUi_Context_SetDimensions(void* ctx, int w, int h) {
    RMLUI_TRY
    if (ctx) static_cast<Rml::Context*>(ctx)->SetDimensions({ w, h });
    RMLUI_CATCH_VOID
}
void RmlUi_Context_GetDimensions(void* ctx, int* ow, int* oh) {
    if (!ctx || !ow || !oh) return;
    RMLUI_TRY
    auto d = static_cast<Rml::Context*>(ctx)->GetDimensions();
    *ow = d.x; *oh = d.y;
    RMLUI_CATCH_VOID
}
void RmlUi_Context_SetDensityIndependentPixelRatio(void* ctx, float r) {
    RMLUI_TRY
    if (ctx) static_cast<Rml::Context*>(ctx)->SetDensityIndependentPixelRatio(r);
    RMLUI_CATCH_VOID
}
float RmlUi_Context_GetDensityIndependentPixelRatio(void* ctx) {
    RMLUI_TRY
    return ctx ? static_cast<Rml::Context*>(ctx)->GetDensityIndependentPixelRatio() : 1.f;
    RMLUI_CATCH_RET(1.f)
}
void RmlUi_Context_Update(void* ctx) {
    RMLUI_TRY
    if (ctx) static_cast<Rml::Context*>(ctx)->Update();
    RMLUI_CATCH_VOID
}
const char* RmlUi_Context_GetName(void* ctx) {
    RMLUI_TRY
    if (!ctx) return nullptr;
    return to_cstr_unique<ContextNameTag>(static_cast<Rml::Context*>(ctx)->GetName());
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_Context_PullDocumentToFront(void* ctx, void* doc) {
    RMLUI_TRY
    if (ctx && doc) static_cast<Rml::Context*>(ctx)->PullDocumentToFront(static_cast<Rml::ElementDocument*>(doc));
    RMLUI_CATCH_VOID
}
void RmlUi_Context_PushDocumentToBack(void* ctx, void* doc) {
    RMLUI_TRY
    if (ctx && doc) static_cast<Rml::Context*>(ctx)->PushDocumentToBack(static_cast<Rml::ElementDocument*>(doc));
    RMLUI_CATCH_VOID
}
void* RmlUi_Context_GetRenderManager(void* ctx) {
    RMLUI_TRY
    return ctx ? (void*)&(static_cast<Rml::Context*>(ctx)->GetRenderManager()) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Context_GetTextInputHandler(void* ctx) {
    RMLUI_TRY
    return ctx ? (void*)static_cast<Rml::Context*>(ctx)->GetTextInputHandler() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_Context_SetInstancer(void* ctx, void* instancer) {
    RMLUI_TRY
    if (ctx) static_cast<Rml::Context*>(ctx)->SetInstancer(static_cast<Rml::ContextInstancer*>(instancer));
    RMLUI_CATCH_VOID
}


void RmlUi_Context_Render(void* ctx) {
    RMLUI_TRY
    if (ctx) static_cast<Rml::Context*>(ctx)->Render();
    RMLUI_CATCH_VOID
}


// ── Context: Document management ─────────────────────────────────────────────

void* RmlUi_Context_CreateDocument(void* ctx, const char* instancer_name) {
    if (!ctx) return nullptr;
    RMLUI_TRY
    return (void*)static_cast<Rml::Context*>(ctx)->CreateDocument(instancer_name ? instancer_name : "body");
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Context_LoadDocument(void* ctx, const char* path) {
    if (!ctx || !path) return nullptr;
    RMLUI_TRY
    return (void*)static_cast<Rml::Context*>(ctx)->LoadDocument(path);
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Context_LoadDocumentFromMemory(void* ctx, const char* rml, const char* source_url) {
    if (!ctx || !rml) return nullptr;
    RMLUI_TRY
    return (void*)static_cast<Rml::Context*>(ctx)->LoadDocumentFromMemory(rml, source_url ? source_url : "[memory]");
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Context_GetDocument(void* ctx, const char* id) {
    RMLUI_TRY
    return (ctx && id) ? (void*)static_cast<Rml::Context*>(ctx)->GetDocument(id) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Context_GetDocumentByIndex(void* ctx, int i) {
    RMLUI_TRY
    return ctx ? (void*)static_cast<Rml::Context*>(ctx)->GetDocument(i) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
int RmlUi_Context_GetNumDocuments(void* ctx) {
    RMLUI_TRY
    return ctx ? static_cast<Rml::Context*>(ctx)->GetNumDocuments() : 0;
    RMLUI_CATCH_RET(0)
}
void RmlUi_Context_UnloadDocument(void* ctx, void* doc) {
    RMLUI_TRY
    if (ctx && doc) static_cast<Rml::Context*>(ctx)->UnloadDocument(static_cast<Rml::ElementDocument*>(doc));
    RMLUI_CATCH_VOID
}
void RmlUi_Context_UnloadAllDocuments(void* ctx) {
    RMLUI_TRY
    if (ctx) static_cast<Rml::Context*>(ctx)->UnloadAllDocuments();
    RMLUI_CATCH_VOID
}
void RmlUi_Context_UnfocusDocument(void* ctx, void* doc) {
    RMLUI_TRY
    if (ctx && doc) static_cast<Rml::Context*>(ctx)->UnfocusDocument(static_cast<Rml::ElementDocument*>(doc));
    RMLUI_CATCH_VOID
}

// ── Context: Focus / Hover / Root ────────────────────────────────────────────

void* RmlUi_Context_GetHoverElement(void* ctx) {
    RMLUI_TRY
    return ctx ? (void*)static_cast<Rml::Context*>(ctx)->GetHoverElement()  : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Context_GetFocusElement(void* ctx) {
    RMLUI_TRY
    return ctx ? (void*)static_cast<Rml::Context*>(ctx)->GetFocusElement()  : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Context_GetRootElement(void* ctx)  {
    RMLUI_TRY
    return ctx ? (void*)static_cast<Rml::Context*>(ctx)->GetRootElement()   : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

// ── Context: Input ───────────────────────────────────────────────────────────

bool RmlUi_Context_ProcessMouseMove(void* ctx, int x, int y, int mods) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->ProcessMouseMove(x, y, mods);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_ProcessMouseButtonDown(void* ctx, int btn, int mods) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->ProcessMouseButtonDown(btn, mods);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_ProcessMouseButtonUp(void* ctx, int btn, int mods) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->ProcessMouseButtonUp(btn, mods);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_ProcessMouseLeave(void* ctx) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->ProcessMouseLeave();
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_ProcessMouseWheel(void* ctx, float delta, int mods) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->ProcessMouseWheel(delta, mods);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_ProcessKeyDown(void* ctx, int key, int mods) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->ProcessKeyDown((Rml::Input::KeyIdentifier)key, mods);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_ProcessKeyUp(void* ctx, int key, int mods) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->ProcessKeyUp((Rml::Input::KeyIdentifier)key, mods);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_ProcessTextInput(void* ctx, const char* text) {
    RMLUI_TRY
    return ctx && text && static_cast<Rml::Context*>(ctx)->ProcessTextInput(text);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_ProcessTouchMoveBatch(void* ctx, const RmlUiTouch* touches, int count, int mods) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->ProcessTouchMove(MakeTouchList(touches, count), mods);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Context_ProcessTouchStartBatch(void* ctx, const RmlUiTouch* touches, int count, int mods) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->ProcessTouchStart(MakeTouchList(touches, count), mods);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Context_ProcessTouchEndBatch(void* ctx, const RmlUiTouch* touches, int count, int mods) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->ProcessTouchEnd(MakeTouchList(touches, count), mods);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Context_ProcessTouchCancelBatch(void* ctx, const RmlUiTouch* touches, int count) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->ProcessTouchCancel(MakeTouchList(touches, count));
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Context_ProcessTouchMove(void* ctx, int touch_id, float x, float y, int mods) {
    if (!ctx) return false;
    RMLUI_TRY
    Rml::TouchList touches;
    touches.push_back(Rml::Touch{ static_cast<Rml::TouchId>(touch_id), Rml::Vector2f(x, y) });
    return static_cast<Rml::Context*>(ctx)->ProcessTouchMove(touches, mods);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_ProcessTouchStart(void* ctx, int touch_id, float x, float y, int mods) {
    if (!ctx) return false;
    RMLUI_TRY
    Rml::TouchList touches;
    touches.push_back(Rml::Touch{ static_cast<Rml::TouchId>(touch_id), Rml::Vector2f(x, y) });
    return static_cast<Rml::Context*>(ctx)->ProcessTouchStart(touches, mods);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_ProcessTouchEnd(void* ctx, int touch_id, float x, float y, int mods) {
    if (!ctx) return false;
    RMLUI_TRY
    Rml::TouchList touches;
    touches.push_back(Rml::Touch{ static_cast<Rml::TouchId>(touch_id), Rml::Vector2f(x, y) });
    return static_cast<Rml::Context*>(ctx)->ProcessTouchEnd(touches, mods);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_ProcessTouchCancel(void* ctx) {
    if (!ctx) return false;
    RMLUI_TRY
    Rml::TouchList touches;
    return static_cast<Rml::Context*>(ctx)->ProcessTouchCancel(touches);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Context_IsMouseInteracting(void* ctx) {
    RMLUI_TRY
    return ctx && static_cast<Rml::Context*>(ctx)->IsMouseInteracting();
    RMLUI_CATCH_RET(false)
}
void RmlUi_Context_EnableMouseCursor(void* ctx, bool e) {
    RMLUI_TRY
    if (ctx) static_cast<Rml::Context*>(ctx)->EnableMouseCursor(e);
    RMLUI_CATCH_VOID
}

// ── Context: Themes ──────────────────────────────────────────────────────────

void RmlUi_Context_ActivateTheme(void* ctx, const char* name, bool activate) {
    RMLUI_TRY
    if (ctx && name) static_cast<Rml::Context*>(ctx)->ActivateTheme(name, activate);
    RMLUI_CATCH_VOID
}
bool RmlUi_Context_IsThemeActive(void* ctx, const char* name) {
    RMLUI_TRY
    return ctx && name && static_cast<Rml::Context*>(ctx)->IsThemeActive(name);
    RMLUI_CATCH_RET(false)
}

// ── Context: Element at point ────────────────────────────────────────────────

void* RmlUi_Context_GetElementAtPoint(void* ctx, float x, float y) {
    RMLUI_TRY
    return ctx ? (void*)static_cast<Rml::Context*>(ctx)->GetElementAtPoint({ x, y }) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

// ── Context: Update Timing & Configuration ───────────────────────────────────

void RmlUi_Context_RequestNextUpdate(void* ctx, double delay) {
    RMLUI_TRY
    if (ctx) static_cast<Rml::Context*>(ctx)->RequestNextUpdate(delay);
    RMLUI_CATCH_VOID
}
double RmlUi_Context_GetNextUpdateDelay(void* ctx) {
    RMLUI_TRY
    return ctx ? static_cast<Rml::Context*>(ctx)->GetNextUpdateDelay() : 0.0;
    RMLUI_CATCH_RET(0.f)
}
void RmlUi_Context_SetDocumentsBaseTag(void* ctx, const char* tag) {
    RMLUI_TRY
    if (ctx && tag) static_cast<Rml::Context*>(ctx)->SetDocumentsBaseTag(tag);
    RMLUI_CATCH_VOID
}

void RmlUi_Context_SetDefaultScrollBehavior(void* ctx, int scroll_behavior, float speed_factor) {
    RMLUI_TRY
    if (ctx) {
        static_cast<Rml::Context*>(ctx)->SetDefaultScrollBehavior((Rml::ScrollBehavior)scroll_behavior, speed_factor);
    }
    RMLUI_CATCH_VOID
}

const char* RmlUi_Context_GetDocumentsBaseTag(void* ctx) {
    RMLUI_TRY
    return ctx ? to_cstr_unique<BaseTagTag>(static_cast<Rml::Context*>(ctx)->GetDocumentsBaseTag()) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

// ── Document ─────────────────────────────────────────────────────────────────

void RmlUi_Document_Show(void* doc, int modal_flag, int focus_flag, int scroll_flag) {
    RMLUI_TRY
    if (doc) static_cast<Rml::ElementDocument*>(doc)->Show(static_cast<Rml::ModalFlag>(modal_flag), static_cast<Rml::FocusFlag>(focus_flag), static_cast<Rml::ScrollFlag>(scroll_flag));
    RMLUI_CATCH_VOID
}
void RmlUi_Document_Hide(void* doc)        {
    RMLUI_TRY
    if (doc) static_cast<Rml::ElementDocument*>(doc)->Hide();
    RMLUI_CATCH_VOID
}
void RmlUi_Document_Close(void* doc)       {
    RMLUI_TRY
    if (doc) static_cast<Rml::ElementDocument*>(doc)->Close();
    RMLUI_CATCH_VOID
}
void* RmlUi_Document_GetContext(void* doc) {
    RMLUI_TRY
    return doc ? (void*)static_cast<Rml::ElementDocument*>(doc)->GetContext() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_Document_ProcessHeader(void* doc, void* header) {
    RMLUI_TRY
    if (doc) static_cast<Rml::ElementDocument*>(doc)->ProcessHeader(static_cast<const Rml::DocumentHeader*>(header));
    RMLUI_CATCH_VOID
}
void* RmlUi_Document_GetStyleSheet(void* doc) {
    RMLUI_TRY
    return doc ? (void*)static_cast<Rml::ElementDocument*>(doc)->GetStyleSheet() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Document_GetStyleSheetContainer(void* doc) {
    RMLUI_TRY
    if (!doc) return nullptr;
    auto* document = static_cast<Rml::ElementDocument*>(doc);
    auto* container = const_cast<Rml::StyleSheetContainer*>(document->GetStyleSheetContainer());
    if (!container || g_styleSheetContainers.count(container)) return container;

    // RmlUi 6.3 exposes a borrowed container. Give exported handles their own
    // storage until shutdown, including after the source document closes.
    auto owned = std::make_shared<Rml::StyleSheetContainer>();
    owned->MergeStyleSheetContainer(*container);
    if (auto* context = document->GetContext()) owned->UpdateCompiledStyleSheet(context);
    g_styleSheetContainers.emplace(owned.get(), owned);
    document->SetStyleSheetContainer(owned);
    return owned.get();
    RMLUI_CATCH_RET(nullptr)
}

void RmlUi_Document_SetStyleSheetContainer(void* doc, void* style_sheet) {
    RMLUI_TRY
    if (!doc || !style_sheet) return;
    const auto it = g_styleSheetContainers.find(static_cast<Rml::StyleSheetContainer*>(style_sheet));
    if (it != g_styleSheetContainers.end())
        static_cast<Rml::ElementDocument*>(doc)->SetStyleSheetContainer(it->second);
    RMLUI_CATCH_VOID
}
void RmlUi_Document_LoadInlineScript(void* doc, const char* content, const char* source_path, int source_line) {
    RMLUI_TRY
    if (doc) static_cast<Rml::ElementDocument*>(doc)->LoadInlineScript(content ? content : "", source_path ? source_path : "", source_line);
    RMLUI_CATCH_VOID
}
void RmlUi_Document_LoadExternalScript(void* doc, const char* source_path) {
    RMLUI_TRY
    if (doc && source_path) static_cast<Rml::ElementDocument*>(doc)->LoadExternalScript(source_path);
    RMLUI_CATCH_VOID
}


void RmlUi_Document_PullToFront(void* doc) {
    RMLUI_TRY
    if (doc) static_cast<Rml::ElementDocument*>(doc)->PullToFront();
    RMLUI_CATCH_VOID
}
void RmlUi_Document_PushToBack(void* doc)  {
    RMLUI_TRY
    if (doc) static_cast<Rml::ElementDocument*>(doc)->PushToBack();
    RMLUI_CATCH_VOID
}
void RmlUi_Document_UpdateDocument(void* doc) {
    RMLUI_TRY
    if (doc) static_cast<Rml::ElementDocument*>(doc)->UpdateDocument();
    RMLUI_CATCH_VOID
}
void RmlUi_Document_ReloadStyleSheet(void* doc) {
    RMLUI_TRY
    if (doc) static_cast<Rml::ElementDocument*>(doc)->ReloadStyleSheet();
    RMLUI_CATCH_VOID
}
void* RmlUi_Document_FindNextTabElement(void* doc, void* current_el, bool forward, bool wrap_around) {
    RMLUI_TRY
    return doc ? (void*)static_cast<Rml::ElementDocument*>(doc)->FindNextTabElement(static_cast<Rml::Element*>(current_el), forward, wrap_around) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
bool RmlUi_Document_IsModal(void* doc)     {
    RMLUI_TRY
    return doc && static_cast<Rml::ElementDocument*>(doc)->IsModal();
    RMLUI_CATCH_RET(false)
}

const char* RmlUi_Document_GetTitle(void* doc) {
    RMLUI_TRY
    return doc ? to_cstr_unique<TitleTag>(static_cast<Rml::ElementDocument*>(doc)->GetTitle()) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_Document_SetTitle(void* doc, const char* title) {
    RMLUI_TRY
    if (doc && title) static_cast<Rml::ElementDocument*>(doc)->SetTitle(title);
    RMLUI_CATCH_VOID
}
const char* RmlUi_Document_GetSourceURL(void* doc) {
    RMLUI_TRY
    return doc ? to_cstr_unique<SourceUrlTag>(static_cast<Rml::ElementDocument*>(doc)->GetSourceURL()) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

void* RmlUi_Document_CreateElement(void* doc, const char* tag) {
    if (!doc || !tag) return nullptr;
    RMLUI_TRY
    return static_cast<Rml::ElementDocument*>(doc)->CreateElement(tag).release();
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Document_CreateTextNode(void* doc, const char* text) {
    if (!doc || !text) return nullptr;
    RMLUI_TRY
    return static_cast<Rml::ElementDocument*>(doc)->CreateTextNode(text).release();
    RMLUI_CATCH_RET(nullptr)
}

void* RmlUi_Document_GetElementById(void* doc, const char* id) {
    RMLUI_TRY
    return (doc && id) ? (void*)static_cast<Rml::ElementDocument*>(doc)->GetElementById(id) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Document_QuerySelector(void* doc, const char* sel) {
    RMLUI_TRY
    return (doc && sel) ? (void*)static_cast<Rml::ElementDocument*>(doc)->QuerySelector(sel) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_Document_QuerySelectorAll(void* doc, const char* sel, ElementEnumCallback cb, void* ud) {
    if (!doc || !sel || !cb) return;
    RMLUI_TRY
    Rml::ElementList list;
    static_cast<Rml::ElementDocument*>(doc)->QuerySelectorAll(list, sel);
    for (auto* e : list) cb((void*)e, ud);
    RMLUI_CATCH_VOID
}
void RmlUi_Document_GetElementsByTagName(void* doc, const char* tag, ElementEnumCallback cb, void* ud) {
    if (!doc || !tag || !cb) return;
    RMLUI_TRY
    Rml::ElementList list;
    static_cast<Rml::ElementDocument*>(doc)->GetElementsByTagName(list, tag);
    for (auto* e : list) cb((void*)e, ud);
    RMLUI_CATCH_VOID
}
void RmlUi_Document_GetElementsByClassName(void* doc, const char* cls, ElementEnumCallback cb, void* ud) {
    if (!doc || !cls || !cb) return;
    RMLUI_TRY
    Rml::ElementList list;
    static_cast<Rml::ElementDocument*>(doc)->GetElementsByClassName(list, cls);
    for (auto* e : list) cb((void*)e, ud);
    RMLUI_CATCH_VOID
}

// ── Element: Id & Tag ────────────────────────────────────────────────────────

const char* RmlUi_Element_GetId(void* el) {
    RMLUI_TRY
    if (!el) return nullptr;
    const auto& id = static_cast<Rml::Element*>(el)->GetId();
    return id.empty() ? nullptr : to_cstr_unique<IdTag>(id);
    RMLUI_CATCH_RET(nullptr)
}
void        RmlUi_Element_SetId(void* el, const char* id) {
    RMLUI_TRY
    if (el && id) static_cast<Rml::Element*>(el)->SetId(id);
    RMLUI_CATCH_VOID
}
const char* RmlUi_Element_GetTagName(void* el) {
    RMLUI_TRY
    return el ? to_cstr_unique<TagNameTag>(static_cast<Rml::Element*>(el)->GetTagName()) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

// ── Element: Classes & Pseudo-classes ────────────────────────────────────────

void RmlUi_Element_SetClass(void* el, const char* cls, bool on) {
    RMLUI_TRY
    if (el && cls) static_cast<Rml::Element*>(el)->SetClass(cls, on);
    RMLUI_CATCH_VOID
}
bool RmlUi_Element_IsClassSet(void* el, const char* cls) {
    RMLUI_TRY
    return el && cls && static_cast<Rml::Element*>(el)->IsClassSet(cls);
    RMLUI_CATCH_RET(false)
}
void RmlUi_Element_SetClassNames(void* el, const char* names) {
    RMLUI_TRY
    if (el && names) static_cast<Rml::Element*>(el)->SetClassNames(names);
    RMLUI_CATCH_VOID
}
const char* RmlUi_Element_GetClassNames(void* el) {
    RMLUI_TRY
    return el ? to_cstr_unique<ClassNamesTag>(static_cast<Rml::Element*>(el)->GetClassNames()) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_Element_SetPseudoClass(void* el, const char* pc, bool on) {
    RMLUI_TRY
    if (el && pc) static_cast<Rml::Element*>(el)->SetPseudoClass(pc, on);
    RMLUI_CATCH_VOID
}

void RmlUi_Element_GetActivePseudoClasses(void* el, ElementEnumCallback cb, void* user_data) {
    if (!el || !cb) return;
    RMLUI_TRY
    auto pseudo_classes = static_cast<Rml::Element*>(el)->GetActivePseudoClasses();
    for (const auto& pc : pseudo_classes) {
        cb((void*)pc.c_str(), user_data);
    }
    RMLUI_CATCH_VOID
}

bool RmlUi_Element_IsPseudoClassSet(void* el, const char* pc) {
    RMLUI_TRY
    return el && pc && static_cast<Rml::Element*>(el)->IsPseudoClassSet(pc);
    RMLUI_CATCH_RET(false)
}

// ── Element: Attributes ──────────────────────────────────────────────────────

void RmlUi_Element_SetAttribute(void* el, const char* name, const char* val) {
    RMLUI_TRY
    if (el && name && val) static_cast<Rml::Element*>(el)->SetAttribute(name, Rml::String(val));
    RMLUI_CATCH_VOID
}
const char* RmlUi_Element_GetAttribute(void* el, const char* name) {
    RMLUI_TRY
    if (!el || !name) return nullptr;
    Rml::Variant* v = static_cast<Rml::Element*>(el)->GetAttribute(name);
    return v ? to_cstr_unique<AttributeValTag>(v->Get<Rml::String>()) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
bool RmlUi_Element_HasAttribute(void* el, const char* name) {
    RMLUI_TRY
    return el && name && static_cast<Rml::Element*>(el)->HasAttribute(name);
    RMLUI_CATCH_RET(false)
}

int RmlUi_Element_GetNumAttributes(void* el) {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetNumAttributes() : 0;
    RMLUI_CATCH_RET(0)
}
bool RmlUi_Element_GetAttributeAtIndex(void* el, int index, const char** out_name, const char** out_value) {
    if (!el || index < 0 || !out_name || !out_value) return false;
    RMLUI_TRY
    auto* element = static_cast<Rml::Element*>(el);
    const auto& attrs = element->GetAttributes();
    if (index >= (int)attrs.size()) return false;
    auto it = attrs.begin();
    std::advance(it, index);
    *out_name = to_cstr_unique<AttributeNameTag>(it->first);
    *out_value = to_cstr_unique<AttributeValIdxTag>(it->second.Get<Rml::String>());
    return true;
    RMLUI_CATCH_RET(false)
}

void RmlUi_Element_GetAttributes(void* el, AttributeEnumCallback cb, void* user_data) {
    if (!el || !cb) return;
    RMLUI_TRY
    auto* element = static_cast<Rml::Element*>(el);
    const auto& attrs = element->GetAttributes();
    for (const auto& pair : attrs) {
        cb(pair.first.c_str(), pair.second.Get<Rml::String>().c_str(), user_data);
    }
    RMLUI_CATCH_VOID
}

void RmlUi_Element_RemoveAttribute(void* el, const char* name) {
    RMLUI_TRY
    if (el && name) static_cast<Rml::Element*>(el)->RemoveAttribute(name);
    RMLUI_CATCH_VOID
}

// ── Element: CSS Properties ──────────────────────────────────────────────────

void RmlUi_Element_SetProperty(void* el, const char* name, const char* val) {
    RMLUI_TRY
    if (el && name && val) static_cast<Rml::Element*>(el)->SetProperty(name, val);
    RMLUI_CATCH_VOID
}
const char* RmlUi_Element_GetProperty(void* el, const char* name) {
    RMLUI_TRY
    if (!el || !name) return nullptr;
    const Rml::Property* p = static_cast<Rml::Element*>(el)->GetProperty(name);
    if (!p) return nullptr;
    return to_cstr_unique<PropertyTag>(p->ToString());
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_Element_RemoveProperty(void* el, const char* name) {
    RMLUI_TRY
    if (el && name) static_cast<Rml::Element*>(el)->RemoveProperty(name);
    RMLUI_CATCH_VOID
}

// ── Element: Inner RML ───────────────────────────────────────────────────────

void RmlUi_Element_SetInnerRML(void* el, const char* rml) {
    if (!el || !rml) return;
    RMLUI_TRY
    static_cast<Rml::Element*>(el)->SetInnerRML(rml);
    RMLUI_CATCH_VOID
}
const char* RmlUi_Element_GetInnerRML(void* el) {
    RMLUI_TRY
    return el ? to_cstr_unique<InnerRmlTag>(static_cast<Rml::Element*>(el)->GetInnerRML()) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

// ── Element: Focus / Click / Visibility ─────────────────────────────────────

bool RmlUi_Element_Focus(void* el)  {
    RMLUI_TRY
    return el && static_cast<Rml::Element*>(el)->Focus();
    RMLUI_CATCH_RET(false)
}
void RmlUi_Element_Blur(void* el)   {
    RMLUI_TRY
    if (el) static_cast<Rml::Element*>(el)->Blur();
    RMLUI_CATCH_VOID
}
void RmlUi_Element_Click(void* el)  {
    RMLUI_TRY
    if (el) static_cast<Rml::Element*>(el)->Click();
    RMLUI_CATCH_VOID
}
bool RmlUi_Element_IsVisible(void* el, bool ancestors) {
    RMLUI_TRY
    return el && static_cast<Rml::Element*>(el)->IsVisible(ancestors);
    RMLUI_CATCH_RET(false)
}

// ── Element: DOM Traversal ───────────────────────────────────────────────────

void* RmlUi_Element_GetParentNode(void* el)       {
    RMLUI_TRY
    return el ? (void*)static_cast<Rml::Element*>(el)->GetParentNode()       : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetOwnerDocument(void* el)    {
    RMLUI_TRY
    return el ? (void*)static_cast<Rml::Element*>(el)->GetOwnerDocument()    : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetFirstChild(void* el)       {
    RMLUI_TRY
    return el ? (void*)static_cast<Rml::Element*>(el)->GetFirstChild()       : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetLastChild(void* el)        {
    RMLUI_TRY
    return el ? (void*)static_cast<Rml::Element*>(el)->GetLastChild()        : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetNextSibling(void* el)      {
    RMLUI_TRY
    return el ? (void*)static_cast<Rml::Element*>(el)->GetNextSibling()      : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetPreviousSibling(void* el)  {
    RMLUI_TRY
    return el ? (void*)static_cast<Rml::Element*>(el)->GetPreviousSibling()  : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetChild(void* el, int i)     {
    RMLUI_TRY
    return el ? (void*)static_cast<Rml::Element*>(el)->GetChild(i)           : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
int   RmlUi_Element_GetNumChildren(void* el, bool nd) {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetNumChildren(nd) : 0;
    RMLUI_CATCH_RET(0)
}
bool  RmlUi_Element_HasChildNodes(void* el)       {
    RMLUI_TRY
    return el && static_cast<Rml::Element*>(el)->HasChildNodes();
    RMLUI_CATCH_RET(false)
}

// ── Element: DOM Queries ─────────────────────────────────────────────────────

void* RmlUi_Element_QuerySelector(void* el, const char* sel) {
    RMLUI_TRY
    return (el && sel) ? (void*)static_cast<Rml::Element*>(el)->QuerySelector(sel) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_Element_QuerySelectorAll(void* el, const char* sel, ElementEnumCallback cb, void* ud) {
    if (!el || !sel || !cb) return;
    RMLUI_TRY
    Rml::ElementList list;
    static_cast<Rml::Element*>(el)->QuerySelectorAll(list, sel);
    for (auto* e : list) cb((void*)e, ud);
    RMLUI_CATCH_VOID
}
bool RmlUi_Element_Matches(void* el, const char* sel) {
    RMLUI_TRY
    return el && sel && static_cast<Rml::Element*>(el)->Matches(sel);
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Element_Contains(void* el, void* other) {
    RMLUI_TRY
    return el && other && static_cast<Rml::Element*>(el)->Contains(static_cast<Rml::Element*>(other));
    RMLUI_CATCH_RET(false)
}
void RmlUi_Element_GetElementsByTagName(void* el, const char* tag, ElementEnumCallback cb, void* ud) {
    if (!el || !tag || !cb) return;
    RMLUI_TRY
    Rml::ElementList list;
    static_cast<Rml::Element*>(el)->GetElementsByTagName(list, tag);
    for (auto* e : list) cb((void*)e, ud);
    RMLUI_CATCH_VOID
}
void RmlUi_Element_GetElementsByClassName(void* el, const char* cls, ElementEnumCallback cb, void* ud) {
    if (!el || !cls || !cb) return;
    RMLUI_TRY
    Rml::ElementList list;
    static_cast<Rml::Element*>(el)->GetElementsByClassName(list, cls);
    for (auto* e : list) cb((void*)e, ud);
    RMLUI_CATCH_VOID
}
void* RmlUi_Element_GetElementById(void* el, const char* id) {
    RMLUI_TRY
    return (el && id) ? (void*)static_cast<Rml::Element*>(el)->GetElementById(id) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_Closest(void* el, const char* sel) {
    RMLUI_TRY
    return (el && sel) ? (void*)static_cast<Rml::Element*>(el)->Closest(sel) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

// ── Element: DOM Mutation ────────────────────────────────────────────────────

void* RmlUi_Element_AppendChild(void* parent, void* child) {
    if (!parent || !child) return nullptr;
    RMLUI_TRY
    auto* p = static_cast<Rml::Element*>(parent);
    auto* c = static_cast<Rml::Element*>(child);
    if (c->GetParentNode()) {
        Rml::ElementPtr owned = c->GetParentNode()->RemoveChild(c);
        if (owned) {
            return (void*)p->AppendChild(std::move(owned));
        }
        return nullptr;
    } else {
        Rml::ElementPtr owned(c);
        return (void*)p->AppendChild(std::move(owned));
    }
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_InsertBefore(void* parent, void* child, void* adjacent) {
    if (!parent || !child) return nullptr;
    RMLUI_TRY
    auto* p = static_cast<Rml::Element*>(parent);
    auto* c = static_cast<Rml::Element*>(child);
    auto* adj = static_cast<Rml::Element*>(adjacent);
    if (c->GetParentNode()) {
        Rml::ElementPtr owned = c->GetParentNode()->RemoveChild(c);
        return owned ? (void*)p->InsertBefore(std::move(owned), adj) : nullptr;
    } else {
        Rml::ElementPtr owned(c);
        return (void*)p->InsertBefore(std::move(owned), adj);
    }
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_ReplaceChild(void* parent, void* inserted_child, void* replaced_child) {
    if (!parent || !inserted_child || !replaced_child) return nullptr;
    RMLUI_TRY
    auto* p = static_cast<Rml::Element*>(parent);
    auto* ins = static_cast<Rml::Element*>(inserted_child);
    auto* rep = static_cast<Rml::Element*>(replaced_child);
    if (rep->GetParentNode() != p || ins == rep || ins == p || ins->Contains(p)) return nullptr;
    auto* source = ins->GetParentNode();
    Rml::ElementPtr owned = source ? source->RemoveChild(ins) : Rml::ElementPtr(ins);
    if (!owned) return nullptr;
    auto removed = p->ReplaceChild(std::move(owned), rep);
    return removed ? ins : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
bool RmlUi_Element_RemoveChild(void* parent, void* child) {
    if (!parent || !child) return false;
    RMLUI_TRY
    return static_cast<Rml::Element*>(parent)->RemoveChild(static_cast<Rml::Element*>(child)) != nullptr;
    RMLUI_CATCH_RET(false)
}

// ── Element: Layout ──────────────────────────────────────────────────────────

float RmlUi_Element_GetOffsetLeft(void* el)    {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetOffsetLeft()    : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetOffsetTop(void* el)     {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetOffsetTop()     : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetOffsetWidth(void* el)   {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetOffsetWidth()   : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetOffsetHeight(void* el)  {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetOffsetHeight()  : 0.f;
    RMLUI_CATCH_RET(0.f)
}

void* RmlUi_Element_Clone(void* el) {
    if (!el) return nullptr;
    RMLUI_TRY
    return static_cast<Rml::Element*>(el)->Clone().release();
    RMLUI_CATCH_RET(nullptr)
}
const char* RmlUi_Element_GetAddress(void* el, bool include_pseudo_classes, bool include_parents) {
    RMLUI_TRY
    if (!el) return nullptr;
    return to_cstr_unique<AddressTag>(static_cast<Rml::Element*>(el)->GetAddress(include_pseudo_classes, include_parents));
    RMLUI_CATCH_RET(nullptr)
}
float RmlUi_Element_GetBaseline(void* el) {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetBaseline() : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetLineHeight(void* el) {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetLineHeight() : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetZIndex(void* el) {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetZIndex() : 0.f;
    RMLUI_CATCH_RET(0.f)
}
void RmlUi_Element_SetOffset(void* el, float x, float y, void* offset_parent, bool offset_fixed) {
    RMLUI_TRY
    if (el) {
        static_cast<Rml::Element*>(el)->SetOffset(Rml::Vector2f(x, y), static_cast<Rml::Element*>(offset_parent), offset_fixed);
    }
    RMLUI_CATCH_VOID
}

float RmlUi_Element_GetAbsoluteLeft(void* el)  {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetAbsoluteLeft()  : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetAbsoluteTop(void* el)   {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetAbsoluteTop()   : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetClientLeft(void* el)    {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetClientLeft()    : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetClientTop(void* el)     {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetClientTop()     : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetClientWidth(void* el)   {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetClientWidth()   : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetClientHeight(void* el)  {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetClientHeight()  : 0.f;
    RMLUI_CATCH_RET(0.f)
}

// ── Element: Scroll ──────────────────────────────────────────────────────────

float RmlUi_Element_GetScrollLeft(void* el)   {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetScrollLeft()   : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetScrollTop(void* el)    {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetScrollTop()    : 0.f;
    RMLUI_CATCH_RET(0.f)
}
void  RmlUi_Element_SetScrollLeft(void* el, float v) {
    RMLUI_TRY
    if (el) static_cast<Rml::Element*>(el)->SetScrollLeft(v);
    RMLUI_CATCH_VOID
}
void  RmlUi_Element_SetScrollTop(void* el, float v)  {
    RMLUI_TRY
    if (el) static_cast<Rml::Element*>(el)->SetScrollTop(v);
    RMLUI_CATCH_VOID
}
float RmlUi_Element_GetScrollWidth(void* el)  {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetScrollWidth()  : 0.f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_GetScrollHeight(void* el) {
    RMLUI_TRY
    return el ? static_cast<Rml::Element*>(el)->GetScrollHeight() : 0.f;
    RMLUI_CATCH_RET(0.f)
}
void  RmlUi_Element_ScrollIntoView(void* el, bool top) {
    RMLUI_TRY
    if (el) static_cast<Rml::Element*>(el)->ScrollIntoView(top);
    RMLUI_CATCH_VOID
}
void  RmlUi_Element_ScrollTo(void* el, float x, float y, int behavior) {
    RMLUI_TRY
    if (el) static_cast<Rml::Element*>(el)->ScrollTo(Rml::Vector2f(x, y), static_cast<Rml::ScrollBehavior>(behavior));
    RMLUI_CATCH_VOID
}

// ── Element: Events ──────────────────────────────────────────────────────────

void RmlUi_Element_AddEventListener(void* el, const char* evt, EventListenerCallback cb) {
    if (!el || !evt || !cb) return;
    RMLUI_TRY
    EventListenerKey key{el, std::string(evt), cb, false};
    if (g_eventListeners.find(key) != g_eventListeners.end()) return;
    auto* e = static_cast<Rml::Element*>(el);
    auto* listener = new NativeEventListener(key);
    g_eventListeners[key] = listener;
    e->AddEventListener(evt, listener, false);
    RMLUI_CATCH_VOID
}
void RmlUi_Element_AddEventListenerCapture(void* el, const char* evt, EventListenerCallback cb) {
    if (!el || !evt || !cb) return;
    RMLUI_TRY
    EventListenerKey key{el, std::string(evt), cb, true};
    if (g_eventListeners.find(key) != g_eventListeners.end()) return;
    auto* e = static_cast<Rml::Element*>(el);
    auto* listener = new NativeEventListener(key);
    g_eventListeners[key] = listener;
    e->AddEventListener(evt, listener, true);
    RMLUI_CATCH_VOID
}
void RmlUi_Element_RemoveEventListener(void* el, const char* evt, EventListenerCallback cb, bool in_capture_phase) {
    if (!el || !evt || !cb) return;
    RMLUI_TRY
    EventListenerKey key{el, std::string(evt), cb, in_capture_phase};
    auto it = g_eventListeners.find(key);
    if (it != g_eventListeners.end()) {
        auto* listener = it->second;
        static_cast<Rml::Element*>(el)->RemoveEventListener(evt, listener, in_capture_phase);
    }
    RMLUI_CATCH_VOID
}
bool RmlUi_Element_DispatchEvent(void* el, const char* event_type) {
    if (!el || !event_type) return false;
    RMLUI_TRY
    return static_cast<Rml::Element*>(el)->DispatchEvent(event_type, Rml::Dictionary());
    RMLUI_CATCH_RET(false)
}
// ── Event Inspection & Propagation ──────────────────────────────────────────

const char* RmlUi_Event_GetType(void* event_ptr) {
    RMLUI_TRY
    if (!event_ptr) return "";
    return to_cstr_unique<EventTypeTag>(static_cast<Rml::Event*>(event_ptr)->GetType());
    RMLUI_CATCH_RET("")
}
int RmlUi_Event_GetPhase(void* event_ptr) {
    if (!event_ptr) return 0;
    RMLUI_TRY
    return static_cast<int>(static_cast<Rml::Event*>(event_ptr)->GetPhase());
    RMLUI_CATCH_RET(0)
}
void RmlUi_Event_SetPhase(void* ev, int phase) {
    RMLUI_TRY
    if (ev) static_cast<Rml::Event*>(ev)->SetPhase(static_cast<Rml::EventPhase>(phase));
    RMLUI_CATCH_VOID
}
void RmlUi_Event_SetCurrentElement(void* ev, void* element) {
    RMLUI_TRY
    if (ev) static_cast<Rml::Event*>(ev)->SetCurrentElement(static_cast<Rml::Element*>(element));
    RMLUI_CATCH_VOID
}
bool RmlUi_Event_IsInterruptible(void* ev) {
    RMLUI_TRY
    return ev ? static_cast<Rml::Event*>(ev)->IsInterruptible() : false;
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Event_IsPropagating(void* ev) {
    RMLUI_TRY
    return ev ? static_cast<Rml::Event*>(ev)->IsPropagating() : false;
    RMLUI_CATCH_RET(false)
}
bool RmlUi_Event_IsImmediatePropagating(void* ev) {
    RMLUI_TRY
    return ev ? static_cast<Rml::Event*>(ev)->IsImmediatePropagating() : false;
    RMLUI_CATCH_RET(false)
}
void* RmlUi_Event_GetParameters(void* ev) {
    RMLUI_TRY
    return ev ? (void*)&(static_cast<Rml::Event*>(ev)->GetParameters()) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

void RmlUi_Event_GetUnprojectedMouseScreenPos(void* event_ptr, float* out_x, float* out_y) {
    if (!event_ptr || !out_x || !out_y) return;
    RMLUI_TRY
    auto pos = static_cast<Rml::Event*>(event_ptr)->GetUnprojectedMouseScreenPos();
    *out_x = pos.x;
    *out_y = pos.y;
    RMLUI_CATCH_VOID
}
void* RmlUi_Event_GetTargetElement(void* event_ptr) {
    RMLUI_TRY
    return event_ptr ? (void*)static_cast<Rml::Event*>(event_ptr)->GetTargetElement() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Event_GetCurrentElement(void* event_ptr) {
    RMLUI_TRY
    return event_ptr ? (void*)static_cast<Rml::Event*>(event_ptr)->GetCurrentElement() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
const char* RmlUi_Event_GetParameterString(void* event_ptr, const char* key, const char* default_val) {
    RMLUI_TRY
    if (!event_ptr || !key) return default_val;
    Rml::String val = static_cast<Rml::Event*>(event_ptr)->GetParameter<Rml::String>(key, default_val ? default_val : "");
    return to_cstr_unique<EventParamTag>(val);
    RMLUI_CATCH_RET(default_val)
}
int RmlUi_Event_GetParameterInt(void* event_ptr, const char* key, int default_val) {
    if (!event_ptr || !key) return default_val;
    RMLUI_TRY
    return static_cast<Rml::Event*>(event_ptr)->GetParameter<int>(key, default_val);
    RMLUI_CATCH_RET(default_val)
}
float RmlUi_Event_GetParameterFloat(void* event_ptr, const char* key, float default_val) {
    if (!event_ptr || !key) return default_val;
    RMLUI_TRY
    return static_cast<Rml::Event*>(event_ptr)->GetParameter<float>(key, default_val);
    RMLUI_CATCH_RET(default_val)
}
void RmlUi_Event_StopPropagation(void* event_ptr) {
    RMLUI_TRY
    if (event_ptr) static_cast<Rml::Event*>(event_ptr)->StopPropagation();
    RMLUI_CATCH_VOID
}
void RmlUi_Event_StopImmediatePropagation(void* event_ptr) {
    RMLUI_TRY
    if (event_ptr) static_cast<Rml::Event*>(event_ptr)->StopImmediatePropagation();
    RMLUI_CATCH_VOID
}
void RmlUi_Event_PreventDefault(void* event_ptr) {
    RMLUI_TRY
    // PreventDefault: RmlUi events stop propagation via StopPropagation
    if (event_ptr) static_cast<Rml::Event*>(event_ptr)->StopPropagation();
    RMLUI_CATCH_VOID
}

// ── Data Model ───────────────────────────────────────────────────────────────

void* RmlUi_Context_CreateDataModel(void* ctx, const char* name) {
    return RmlUi_Context_CreateDataModelWithOptions(ctx, name, false);
}

void* RmlUi_DataTypeRegister_Create() {
    RMLUI_TRY
    return new DataTypeRegisterHandle(std::make_shared<ManagedDataTypeRegister>());
    RMLUI_CATCH_RET(nullptr)
}

void RmlUi_DataTypeRegister_Destroy(void* registry) {
    delete static_cast<DataTypeRegisterHandle*>(registry);
}

bool RmlUi_DataTypeRegister_RegisterTransform(void* registry, const char* name, RmlUiDataTransformCallback callback) {
    RMLUI_TRY
    if (!registry || !name || !*name || !callback) return false;
    auto& owner = **static_cast<DataTypeRegisterHandle*>(registry);
    if (!owner.transform_names.emplace(name).second) return false;
    try {
        owner.registry.GetTransformFuncRegister()->Register(name, [callback](const Rml::VariantList& arguments) {
            Rml::Variant result;
            callback(&arguments, static_cast<int>(arguments.size()), &result);
            return result;
        });
    } catch (...) {
        owner.transform_names.erase(name);
        throw;
    }
    return true;
    RMLUI_CATCH_RET(false)
}

bool RmlUi_DataTransform_GetTypedArgument(const void* arguments, int index, RmlUiVariantValue* output) {
    RMLUI_TRY
    if (!arguments || index < 0 || !output) return false;
    const auto& values = *static_cast<const Rml::VariantList*>(arguments);
    if (static_cast<size_t>(index) >= values.size()) return false;
    return RmlUi_Variant_Read(&values[index], output);
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Variant_Read(const void* input, RmlUiVariantValue* output) {
    RMLUI_TRY
    if (!input || !output) return false;
    const auto& value = *static_cast<const Rml::Variant*>(input);
    using V = Rml::Variant;
    *output = {};
    output->type = static_cast<int>(value.GetType());
    switch (value.GetType()) {
        case V::NONE: break;
        case V::BOOL: output->integer = value.GetReference<bool>(); break;
        case V::BYTE: output->integer = value.GetReference<Rml::byte>(); break;
        case V::CHAR: output->integer = static_cast<unsigned char>(value.GetReference<char>()); break;
        case V::INT: output->integer = static_cast<uint64_t>(value.GetReference<int>()); break;
        case V::INT64: output->integer = static_cast<uint64_t>(value.GetReference<int64_t>()); break;
        case V::UINT: output->integer = value.GetReference<unsigned int>(); break;
        case V::UINT64: output->integer = value.GetReference<uint64_t>(); break;
        case V::FLOAT: output->x = value.GetReference<float>(); break;
        case V::DOUBLE: output->x = value.GetReference<double>(); break;
        case V::STRING: output->text = value.GetReference<Rml::String>().c_str(); break;
        case V::VECTOR2: {
            const auto& v = value.GetReference<Rml::Vector2f>();
            output->x = v.x; output->y = v.y;
            break;
        }
        case V::VECTOR3: {
            const auto& v = value.GetReference<Rml::Vector3f>();
            output->x = v.x; output->y = v.y; output->z = v.z;
            break;
        }
        case V::VECTOR4: {
            const auto& v = value.GetReference<Rml::Vector4f>();
            output->x = v.x; output->y = v.y; output->z = v.z; output->w = v.w;
            break;
        }
        case V::COLOURF: {
            const auto& c = value.GetReference<Rml::Colourf>();
            output->x = c.red; output->y = c.green; output->z = c.blue; output->w = c.alpha;
            break;
        }
        case V::COLOURB: {
            const auto& c = value.GetReference<Rml::Colourb>();
            output->x = c.red; output->y = c.green; output->z = c.blue; output->w = c.alpha;
            break;
        }
        default: return false;
    }
    return true;
    RMLUI_CATCH_RET(false)
}

bool RmlUi_DataTransform_SetTypedResult(void* result, const RmlUiVariantValue* value) {
    RMLUI_TRY
    if (!result || !value) return false;
    auto& output = *static_cast<Rml::Variant*>(result);
    using V = Rml::Variant;
    const float x = static_cast<float>(value->x), y = static_cast<float>(value->y);
    const float z = static_cast<float>(value->z), w = static_cast<float>(value->w);
    switch (value->type) {
        case V::NONE: output = V(); break;
        case V::BOOL: output = V(value->integer != 0); break;
        case V::BYTE: output = V(static_cast<Rml::byte>(value->integer)); break;
        case V::CHAR: output = V(static_cast<char>(value->integer)); break;
        case V::INT: output = V(static_cast<int>(value->integer)); break;
        case V::INT64: output = V(static_cast<int64_t>(value->integer)); break;
        case V::UINT: output = V(static_cast<unsigned int>(value->integer)); break;
        case V::UINT64: output = V(value->integer); break;
        case V::FLOAT: output = V(x); break;
        case V::DOUBLE: output = V(value->x); break;
        case V::STRING:
            if (!value->text) return false;
            output = V(Rml::String(value->text));
            break;
        case V::VECTOR2: output = V(Rml::Vector2f(x, y)); break;
        case V::VECTOR3: output = V(Rml::Vector3f(x, y, z)); break;
        case V::VECTOR4: output = V(Rml::Vector4f(x, y, z, w)); break;
        case V::COLOURF: output = V(Rml::Colourf(x, y, z, w)); break;
        case V::COLOURB: output = V(Rml::Colourb(static_cast<Rml::byte>(x), static_cast<Rml::byte>(y),
            static_cast<Rml::byte>(z), static_cast<Rml::byte>(w))); break;
        default: return false;
    }
    return true;
    RMLUI_CATCH_RET(false)
}

struct DataTransformArgumentTag {};

const char* RmlUi_DataTransform_GetArgument(const void* arguments, int index) {
    RMLUI_TRY
    if (!arguments || index < 0) return nullptr;
    const auto& values = *static_cast<const Rml::VariantList*>(arguments);
    if (static_cast<size_t>(index) >= values.size()) return nullptr;
    return to_cstr_unique<DataTransformArgumentTag>(values[index].Get<Rml::String>());
    RMLUI_CATCH_RET(nullptr)
}

void RmlUi_DataTransform_SetStringResult(void* result, const char* value) {
    RMLUI_TRY
    if (result && value) *static_cast<Rml::Variant*>(result) = Rml::Variant(Rml::String(value));
    RMLUI_CATCH_VOID
}

void* RmlUi_Context_CreateDataModelWithOptions(void* ctx, const char* name, bool allow_missing_variables) {
    return RmlUi_Context_CreateDataModelWithRegistry(ctx, name, allow_missing_variables, nullptr);
}

void* RmlUi_Context_CreateDataModelWithRegistry(void* ctx, const char* name, bool allow_missing_variables, void* registry) {
    if (!ctx || !name) return nullptr;
    RMLUI_TRY
    auto store = std::make_unique<DataModelStore>();
    if (registry) store->registry = *static_cast<DataTypeRegisterHandle*>(registry);
    auto* context = static_cast<Rml::Context*>(ctx);
    auto ctor = context->CreateDataModel(name, store->registry ? &store->registry->registry : nullptr, allow_missing_variables);
    if (!ctor) return nullptr;
    try {
        store->handle = ctor.GetModelHandle();
        g_constructors.emplace(store.get(), std::move(ctor));
    } catch (...) {
        context->RemoveDataModel(name);
        throw;
    }
    return store.release();
    RMLUI_CATCH_RET(nullptr)
}

void RmlUi_DataModel_BindString(void* h, const char* name, const char* v) {
    if (!h || !name) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto var = std::make_shared<DmVariant>(std::string(v ? v : ""));
    s->vars[name] = var;
    auto it = g_constructors.find(h);
    if (it == g_constructors.end()) return;
    it->second.BindFunc(name,
        [var](Rml::Variant& out) { if (auto* val = std::get_if<std::string>(var.get())) out = Rml::Variant(Rml::String(*val)); },
        [var](const Rml::Variant& in) { *var = std::string(in.Get<Rml::String>()); });
    RMLUI_CATCH_VOID
}
void RmlUi_DataModel_BindFloat(void* h, const char* name, float v) {
    if (!h || !name) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto var = std::make_shared<DmVariant>(v);
    s->vars[name] = var;
    auto it = g_constructors.find(h);
    if (it == g_constructors.end()) return;
    it->second.BindFunc(name,
        [var](Rml::Variant& out) { if (auto* val = std::get_if<float>(var.get())) out = Rml::Variant(*val); },
        [var](const Rml::Variant& in) { *var = in.Get<float>(); });
    RMLUI_CATCH_VOID
}
void RmlUi_DataModel_BindInt(void* h, const char* name, int v) {
    if (!h || !name) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto var = std::make_shared<DmVariant>(v);
    s->vars[name] = var;
    auto it = g_constructors.find(h);
    if (it == g_constructors.end()) return;
    it->second.BindFunc(name,
        [var](Rml::Variant& out) { if (auto* val = std::get_if<int>(var.get())) out = Rml::Variant(*val); },
        [var](const Rml::Variant& in) { *var = in.Get<int>(); });
    RMLUI_CATCH_VOID
}
void RmlUi_DataModel_BindBool(void* h, const char* name, bool v) {
    if (!h || !name) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto var = std::make_shared<DmVariant>(v);
    s->vars[name] = var;
    auto it = g_constructors.find(h);
    if (it == g_constructors.end()) return;
    it->second.BindFunc(name,
        [var](Rml::Variant& out) { if (auto* val = std::get_if<bool>(var.get())) out = Rml::Variant(*val); },
        [var](const Rml::Variant& in) { *var = in.Get<bool>(); });
    RMLUI_CATCH_VOID
}

void RmlUi_DataModel_SetString(void* h, const char* n, const char* v) {
    if (!h || !n) return;
    RMLUI_TRY
    auto& vars = static_cast<DataModelStore*>(h)->vars;
    auto it = vars.find(n);
    if (it != vars.end() && it->second) *it->second = std::string(v ? v : "");
    else vars[n] = std::make_shared<DmVariant>(std::string(v ? v : ""));
    RMLUI_CATCH_VOID
}
void RmlUi_DataModel_SetFloat(void* h, const char* n, float v) {
    if (!h || !n) return;
    RMLUI_TRY
    auto& vars = static_cast<DataModelStore*>(h)->vars;
    auto it = vars.find(n);
    if (it != vars.end() && it->second) *it->second = v;
    else vars[n] = std::make_shared<DmVariant>(v);
    RMLUI_CATCH_VOID
}
void RmlUi_DataModel_SetInt(void* h, const char* n, int v) {
    if (!h || !n) return;
    RMLUI_TRY
    auto& vars = static_cast<DataModelStore*>(h)->vars;
    auto it = vars.find(n);
    if (it != vars.end() && it->second) *it->second = v;
    else vars[n] = std::make_shared<DmVariant>(v);
    RMLUI_CATCH_VOID
}
void RmlUi_DataModel_SetBool(void* h, const char* n, bool v) {
    if (!h || !n) return;
    RMLUI_TRY
    auto& vars = static_cast<DataModelStore*>(h)->vars;
    auto it = vars.find(n);
    if (it != vars.end() && it->second) *it->second = v;
    else vars[n] = std::make_shared<DmVariant>(v);
    RMLUI_CATCH_VOID
}

const char* RmlUi_DataModel_GetString(void* h, const char* n) {
    RMLUI_TRY
    if (!h || !n) return nullptr;
    auto& vars = static_cast<DataModelStore*>(h)->vars;
    auto it = vars.find(n);
    if (it == vars.end() || !it->second) return nullptr;
    auto* val = std::get_if<std::string>(it->second.get());
    return val ? to_cstr_unique<DataModelStringTag>(*val) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
float RmlUi_DataModel_GetFloat(void* h, const char* n) {
    if (!h || !n) return 0.f;
    RMLUI_TRY
    auto& vars = static_cast<DataModelStore*>(h)->vars;
    auto it = vars.find(n);
    if (it == vars.end() || !it->second) return 0.f;
    auto* val = std::get_if<float>(it->second.get());
    return val ? *val : 0.f;
    RMLUI_CATCH_RET(0.f)
}
int RmlUi_DataModel_GetInt(void* h, const char* n) {
    if (!h || !n) return 0;
    RMLUI_TRY
    auto& vars = static_cast<DataModelStore*>(h)->vars;
    auto it = vars.find(n);
    if (it == vars.end() || !it->second) return 0;
    auto* val = std::get_if<int>(it->second.get());
    return val ? *val : 0;
    RMLUI_CATCH_RET(0)
}
bool RmlUi_DataModel_GetBool(void* h, const char* n) {
    if (!h || !n) return false;
    RMLUI_TRY
    auto& vars = static_cast<DataModelStore*>(h)->vars;
    auto it = vars.find(n);
    if (it == vars.end() || !it->second) return false;
    auto* val = std::get_if<bool>(it->second.get());
    return val ? *val : false;
    RMLUI_CATCH_RET(false)
}

// DataModel Dynamic Array binding
void RmlUi_DataModel_BindArray(void* h, const char* name) {
    if (!h || !name) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    s->string_arrays[name] = std::vector<std::string>();
    auto it = g_constructors.find(h);
    if (it == g_constructors.end()) return;
    it->second.RegisterArray<std::vector<std::string>>();
    it->second.Bind(name, &s->string_arrays[name]);
    RMLUI_CATCH_VOID
}

void RmlUi_DataModel_SetArraySize(void* h, const char* name, int size) {
    if (!h || !name || size < 0) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    s->string_arrays[name].resize(static_cast<size_t>(size));
    RMLUI_CATCH_VOID
}

int RmlUi_DataModel_GetArraySize(void* h, const char* name) {
    if (!h || !name) return 0;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto it = s->string_arrays.find(name);
    return (it != s->string_arrays.end()) ? static_cast<int>(it->second.size()) : 0;
    RMLUI_CATCH_RET(0)
}

void RmlUi_DataModel_SetArrayItemString(void* h, const char* name, int index, const char* value) {
    if (!h || !name || index < 0) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto& vec = s->string_arrays[name];
    if (static_cast<size_t>(index) >= vec.size()) vec.resize(index + 1);
    vec[index] = std::string(value ? value : "");
    RMLUI_CATCH_VOID
}

void RmlUi_DataModel_SetArrayItemFloat(void* h, const char* name, int index, float value) {
    if (!h || !name || index < 0) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto& vec = s->string_arrays[name];
    if (static_cast<size_t>(index) >= vec.size()) vec.resize(index + 1);
    vec[index] = FormatDataModelFloat(value);
    RMLUI_CATCH_VOID
}

void RmlUi_DataModel_SetArrayItemInt(void* h, const char* name, int index, int value) {
    if (!h || !name || index < 0) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto& vec = s->string_arrays[name];
    if (static_cast<size_t>(index) >= vec.size()) vec.resize(index + 1);
    vec[index] = std::to_string(value);
    RMLUI_CATCH_VOID
}

void RmlUi_DataModel_SetArrayItemBool(void* h, const char* name, int index, bool value) {
    if (!h || !name || index < 0) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto& vec = s->string_arrays[name];
    if (static_cast<size_t>(index) >= vec.size()) vec.resize(index + 1);
    vec[index] = value ? "true" : "false";
    RMLUI_CATCH_VOID
}

const char* RmlUi_DataModel_GetArrayItemString(void* h, const char* name, int index) {
    RMLUI_TRY
    if (!h || !name || index < 0) return nullptr;
    auto* s = static_cast<DataModelStore*>(h);
    auto it = s->string_arrays.find(name);
    if (it == s->string_arrays.end() || static_cast<size_t>(index) >= it->second.size()) return nullptr;
    return to_cstr_unique<DataModelArrayStringTag>(it->second[index]);
    RMLUI_CATCH_RET(nullptr)
}


void RmlUi_DataModel_SetArrayItemsInt(void* h, const char* name, const int* values, int count) {
    if (!h || !name || count < 0) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto& vec = s->string_arrays[name];
    vec.resize(count);
    for (int i = 0; i < count; i++) {
        vec[i] = std::to_string(values[i]);
    }
    RMLUI_CATCH_VOID
}

void RmlUi_DataModel_SetArrayItemsFloat(void* h, const char* name, const float* values, int count) {
    if (!h || !name || count < 0) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto& vec = s->string_arrays[name];
    vec.resize(count);
    for (int i = 0; i < count; i++) {
        vec[i] = FormatDataModelFloat(values[i]);
    }
    RMLUI_CATCH_VOID
}

void RmlUi_DataModel_SetArrayItemsBool(void* h, const char* name, const bool* values, int count) {
    if (!h || !name || count < 0) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto& vec = s->string_arrays[name];
    vec.resize(count);
    for (int i = 0; i < count; i++) {
        vec[i] = values[i] ? "true" : "false";
    }
    RMLUI_CATCH_VOID
}

void RmlUi_DataModel_SetArrayItemsString(void* h, const char* name, const char** values, int count) {
    if (!h || !name || count < 0 || (!values && count > 0)) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto& vec = s->string_arrays[name];
    vec.resize(count);
    for (int i = 0; i < count; i++) {
        vec[i] = (values && values[i]) ? values[i] : "";
    }
    RMLUI_CATCH_VOID
}

void RmlUi_DataModel_GetArrayItemsString(void* h, const char* name, const char** out_values, int count) {
    if (!h || !name || count <= 0 || !out_values) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    auto it = s->string_arrays.find(name);
    if (it == s->string_arrays.end()) return;
    const auto& vec = it->second;
    int limit = (count < static_cast<int>(vec.size())) ? count : static_cast<int>(vec.size());
    for (int i = 0; i < limit; i++) {
        out_values[i] = vec[i].c_str();
    }
    RMLUI_CATCH_VOID
}


void RmlUi_DataModel_DirtyVariable(void* h, const char* name) {
    RMLUI_TRY
    if (h && name) static_cast<DataModelStore*>(h)->handle.DirtyVariable(name);
    RMLUI_CATCH_VOID
}
void RmlUi_DataModel_DirtyAll(void* h) {
    if (!h) return;
    RMLUI_TRY
    auto* s = static_cast<DataModelStore*>(h);
    for (auto& kv : s->vars) s->handle.DirtyVariable(kv.first);
    for (auto& kv : s->string_arrays) s->handle.DirtyVariable(kv.first);
    RMLUI_CATCH_VOID
}
bool RmlUi_DataModel_BindCustomVariable(void* model, const char* name, int root_kind, RmlUiVariableCallback callback) {
    RMLUI_TRY
    const auto it = g_constructors.find(model);
    if (!name || !callback || !IsManagedVariableKind(root_kind) || it == g_constructors.end()) return false;
    auto& bindings = static_cast<DataModelStore*>(model)->custom_variables;
    bindings.reserve(bindings.size() + 1);
    auto binding = BindManagedVariable(it->second, name, root_kind, callback);
    if (!binding) return false;
    bindings.push_back(std::move(binding));
    return true;
    RMLUI_CATCH_RET(false)
}

bool RmlUi_DataModel_BindFunction(void* model, const char* name, RmlUiDataModelGetCallback getter, RmlUiDataModelSetCallback setter) {
    RMLUI_TRY
    const auto it = g_constructors.find(model);
    if (!name || !getter || it == g_constructors.end()) return false;
    Rml::DataSetFunc set_function;
    if (setter)
        set_function = [setter](const Rml::Variant& value) { setter(&value); };
    return it->second.BindFunc(name, [getter](Rml::Variant& value) { getter(&value); }, std::move(set_function));
    RMLUI_CATCH_RET(false)
}

bool RmlUi_DataModel_BindEventWithArguments(void* model, const char* name, RmlUiDataModelEventWithArgumentsCallback callback) {
    RMLUI_TRY
    const auto it = g_constructors.find(model);
    if (!name || !callback || it == g_constructors.end()) return false;
    return it->second.BindEventCallback(name, [callback](Rml::DataModelHandle, Rml::Event& event, const Rml::VariantList& arguments) {
        callback(&event, &arguments, static_cast<int>(arguments.size()));
    });
    RMLUI_CATCH_RET(false)
}

bool RmlUi_DataModel_BindEventCallback(void* model_handle, const char* name, DataModelEventCallback callback) {
    if (!model_handle || !name || !callback) return false;
    RMLUI_TRY
    auto* store = static_cast<DataModelStore*>(model_handle);
    auto it = g_constructors.find(store);
    if (it == g_constructors.end()) return false;
    return it->second.BindEventCallback(name, [callback](Rml::DataModelHandle, Rml::Event& event, const Rml::VariantList&) {
        callback(static_cast<void*>(&event));
    });
    RMLUI_CATCH_RET(false)
}
void RmlUi_DataModel_Destroy(void* h) {
    if (!h) return;
    RMLUI_TRY
    auto it = g_constructors.find(h);
    if (it != g_constructors.end()) {
        g_constructors.erase(it);
    }
    auto* store = static_cast<DataModelStore*>(h);
    delete store;
    RMLUI_CATCH_VOID
}

bool RmlUi_Context_RemoveDataModel(void* ctx, const char* name) {
    RMLUI_TRY
    return ctx && name && static_cast<Rml::Context*>(ctx)->RemoveDataModel(name);
    RMLUI_CATCH_RET(false)
}

// ── Decorators ───────────────────────────────────────────────────────────────

bool RmlUi_RegisterDecoratorInstancer(const char* name, DecoratorInstanceCallback inst_cb, DecoratorReleaseCallback rel_cb, DecoratorRenderCallback rnd_cb) {
    if (!name) return false;
    RMLUI_TRY
    if (!g_initialised && !RmlUi_Initialise()) return false;
    auto instancer = std::make_unique<ManagedDecoratorInstancer>(inst_cb, rel_cb, rnd_cb);
    auto* registered = instancer.get();
    g_decoratorInstancers.push_back(std::move(instancer));
    try {
        Rml::Factory::RegisterDecoratorInstancer(name, registered);
    } catch (...) {
        g_decoratorInstancers.pop_back();
        throw;
    }
    return true;
    RMLUI_CATCH_RET(false)
}

// ── Form Controls C API ──────────────────────────────────────────────────────

const char* RmlUi_ElementInput_GetValue(void* element) {
    RMLUI_TRY
    if (!element) return "";
    auto* input = dynamic_cast<Rml::ElementFormControlInput*>(static_cast<Rml::Element*>(element));
    if (!input) return "";
    return to_cstr_unique<InputValTag>(input->GetValue());
    RMLUI_CATCH_RET("")
}

void RmlUi_ElementInput_SetValue(void* element, const char* value) {
    if (!element || !value) return;
    RMLUI_TRY
    auto* input = dynamic_cast<Rml::ElementFormControlInput*>(static_cast<Rml::Element*>(element));
    if (input) input->SetValue(value);
    RMLUI_CATCH_VOID
}

bool RmlUi_ElementInput_IsChecked(void* element) {
    if (!element) return false;
    RMLUI_TRY
    auto* input = dynamic_cast<Rml::ElementFormControlInput*>(static_cast<Rml::Element*>(element));
    return input && input->HasAttribute("checked");
    RMLUI_CATCH_RET(false)
}

void RmlUi_ElementInput_SetChecked(void* element, bool checked) {
    if (!element) return;
    RMLUI_TRY
    auto* input = dynamic_cast<Rml::ElementFormControlInput*>(static_cast<Rml::Element*>(element));
    if (input) {
        if (checked) input->SetAttribute("checked", "");
        else input->RemoveAttribute("checked");
    }
    RMLUI_CATCH_VOID
}

bool RmlUi_ElementInput_IsSubmitted(void* element) {
    if (!element) return false;
    RMLUI_TRY
    auto* input = dynamic_cast<Rml::ElementFormControlInput*>(static_cast<Rml::Element*>(element));
    return input && input->IsSubmitted();
    RMLUI_CATCH_RET(false)
}

void RmlUi_ElementInput_Select(void* element) {
    if (!element) return;
    RMLUI_TRY
    auto* input = dynamic_cast<Rml::ElementFormControlInput*>(static_cast<Rml::Element*>(element));
    if (input) input->Select();
    RMLUI_CATCH_VOID
}

void RmlUi_ElementInput_GetSelection(void* element, int* selection_start, int* selection_end, const char** selected_text) {
    RMLUI_TRY
    if (!element) {
        if (selection_start) *selection_start = 0;
        if (selection_end) *selection_end = 0;
        if (selected_text) *selected_text = "";
        return;
    }
    auto* input = dynamic_cast<Rml::ElementFormControlInput*>(static_cast<Rml::Element*>(element));
    if (input) {
        Rml::String sel_text;
        input->GetSelection(selection_start, selection_end, &sel_text);
        if (selected_text) {
            *selected_text = to_cstr_unique<InputSelTextTag>(sel_text);
        }
    } else {
        if (selection_start) *selection_start = 0;
        if (selection_end) *selection_end = 0;
        if (selected_text) *selected_text = "";
    }
    RMLUI_CATCH_VOID
}

void RmlUi_ElementInput_SetSelectionRange(void* element, int selection_start, int selection_end) {
    if (!element) return;
    RMLUI_TRY
    auto* input = dynamic_cast<Rml::ElementFormControlInput*>(static_cast<Rml::Element*>(element));
    if (input) input->SetSelectionRange(selection_start, selection_end);
    RMLUI_CATCH_VOID
}
void RmlUi_ElementInput_SetCompositionRange(void* element, int range_start, int range_end) {
    if (!element) return;
    RMLUI_TRY
    auto* input = dynamic_cast<Rml::ElementFormControlInput*>(static_cast<Rml::Element*>(element));
    if (input) input->SetCompositionRange(range_start, range_end);
    RMLUI_CATCH_VOID
}


int RmlUi_ElementSelect_GetNumOptions(void* element) {
    if (!element) return 0;
    RMLUI_TRY
    auto* select = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    return select ? select->GetNumOptions() : 0;
    RMLUI_CATCH_RET(0)
}

void* RmlUi_ElementSelect_GetOption(void* element, int index) {
    if (!element) return nullptr;
    RMLUI_TRY
    auto* select = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    return select ? select->GetOption(index) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

void RmlUi_ElementSelect_Remove(void* element, int index) {
    if (!element) return;
    RMLUI_TRY
    auto* select = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    if (select) select->Remove(index);
    RMLUI_CATCH_VOID
}

void RmlUi_ElementSelect_RemoveOption(void* element, int index) {
    RMLUI_TRY
    RmlUi_ElementSelect_Remove(element, index);
    RMLUI_CATCH_VOID
}

void RmlUi_ElementSelect_RemoveAll(void* element) {
    if (!element) return;
    RMLUI_TRY
    auto* select = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    if (select) select->RemoveAll();
    RMLUI_CATCH_VOID
}

void RmlUi_ElementSelect_RemoveAllOptions(void* element) {
    RMLUI_TRY
    RmlUi_ElementSelect_RemoveAll(element);
    RMLUI_CATCH_VOID
}

void RmlUi_ElementSelect_ShowSelectBox(void* element) {
    if (!element) return;
    RMLUI_TRY
    auto* select = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    if (select) select->ShowSelectBox();
    RMLUI_CATCH_VOID
}

void RmlUi_ElementSelect_HideSelectBox(void* element) {
    if (!element) return;
    RMLUI_TRY
    auto* select = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    if (select) select->HideSelectBox();
    RMLUI_CATCH_VOID
}
void RmlUi_ElementSelect_CancelSelectBox(void* element) {
    if (!element) return;
    RMLUI_TRY
    auto* sel = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    if (sel) sel->CancelSelectBox();
    RMLUI_CATCH_VOID
}


bool RmlUi_ElementSelect_IsSelectBoxVisible(void* element) {
    if (!element) return false;
    RMLUI_TRY
    auto* select = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    return select ? select->IsSelectBoxVisible() : false;
    RMLUI_CATCH_RET(false)
}

const char* RmlUi_ElementText_GetText(void* element) {
    RMLUI_TRY
    if (!element) return "";
    auto* text = dynamic_cast<Rml::ElementText*>(static_cast<Rml::Element*>(element));
    return text ? to_cstr_unique<TextValTag>(text->GetText()) : "";
    RMLUI_CATCH_RET("")
}

void RmlUi_ElementText_SetText(void* element, const char* text) {
    if (!element || !text) return;
    RMLUI_TRY
    auto* text_el = dynamic_cast<Rml::ElementText*>(static_cast<Rml::Element*>(element));
    if (text_el) text_el->SetText(text);
    RMLUI_CATCH_VOID
}

void RmlUi_ElementText_ClearLines(void* element) {
    if (!element) return;
    RMLUI_TRY
    auto* text_el = dynamic_cast<Rml::ElementText*>(static_cast<Rml::Element*>(element));
    if (text_el) text_el->ClearLines();
    RMLUI_CATCH_VOID
}

void RmlUi_ElementText_SuppressAutoLayout(void* element) {
    if (!element) return;
    RMLUI_TRY
    auto* text_el = dynamic_cast<Rml::ElementText*>(static_cast<Rml::Element*>(element));
    if (text_el) text_el->SuppressAutoLayout();
    RMLUI_CATCH_VOID
}

int RmlUi_ElementSelect_GetSelection(void* element) {
    if (!element) return -1;
    RMLUI_TRY
    auto* select = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    return select ? select->GetSelection() : -1;
    RMLUI_CATCH_RET(0)
}

void RmlUi_ElementSelect_SetSelection(void* element, int selection) {
    if (!element) return;
    RMLUI_TRY
    auto* select = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    if (select) select->SetSelection(selection);
    RMLUI_CATCH_VOID
}

void RmlUi_ElementSelect_SetValue(void* element, const char* value) {
    if (!element || !value) return;
    RMLUI_TRY
    auto* select = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    if (select) select->SetValue(value);
    RMLUI_CATCH_VOID
}

int RmlUi_ElementSelect_Add(void* element, const char* rml, const char* value, int before, bool selectable) {
    if (!element) return -1;
    RMLUI_TRY
    auto* sel = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    if (!sel) return -1;
    return sel->Add(rml ? rml : "", value ? value : "", before, selectable);
    RMLUI_CATCH_RET(0)
}

int RmlUi_ElementSelect_AddOption(void* element, const char* rml, const char* value, bool select) {
    RMLUI_TRY
    return RmlUi_ElementSelect_Add(element, rml, value, -1, select);
    RMLUI_CATCH_RET(0)
}

int RmlUi_ElementSelect_AddElement(void* element, void* option_element, int before) {
    if (!element || !option_element) return -1;
    RMLUI_TRY
    auto* sel = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    auto* opt = static_cast<Rml::Element*>(option_element);
    if (!sel || !opt) return -1;
    Rml::ElementPtr owned_opt;
    if (opt->GetParentNode()) {
        owned_opt = opt->GetParentNode()->RemoveChild(opt);
    } else {
        owned_opt = Rml::ElementPtr(opt);
    }
    return owned_opt ? sel->Add(std::move(owned_opt), before) : -1;
    RMLUI_CATCH_RET(0)
}

const char* RmlUi_ElementFormControl_GetName(void* element) {
    RMLUI_TRY
    if (!element) return "";
    auto* form_control = dynamic_cast<Rml::ElementFormControl*>(static_cast<Rml::Element*>(element));
    if (!form_control) return "";
    return to_cstr_unique<FormControlNameTag>(form_control->GetName());
    RMLUI_CATCH_RET("")
}

void RmlUi_ElementFormControl_SetName(void* element, const char* name) {
    if (!element || !name) return;
    RMLUI_TRY
    auto* form_control = dynamic_cast<Rml::ElementFormControl*>(static_cast<Rml::Element*>(element));
    if (form_control) form_control->SetName(name);
    RMLUI_CATCH_VOID
}

const char* RmlUi_ElementFormControl_GetValue(void* element) {
    RMLUI_TRY
    if (!element) return "";
    auto* form_control = dynamic_cast<Rml::ElementFormControl*>(static_cast<Rml::Element*>(element));
    if (!form_control) return "";
    return to_cstr_unique<FormControlValTag>(form_control->GetValue());
    RMLUI_CATCH_RET("")
}

void RmlUi_ElementFormControl_SetValue(void* element, const char* value) {
    if (!element || !value) return;
    RMLUI_TRY
    auto* form_control = dynamic_cast<Rml::ElementFormControl*>(static_cast<Rml::Element*>(element));
    if (form_control) form_control->SetValue(value);
    RMLUI_CATCH_VOID
}

bool RmlUi_ElementFormControl_IsDisabled(void* element) {
    if (!element) return false;
    RMLUI_TRY
    auto* form_control = dynamic_cast<Rml::ElementFormControl*>(static_cast<Rml::Element*>(element));
    return form_control ? form_control->IsDisabled() : false;
    RMLUI_CATCH_RET(false)
}

void RmlUi_ElementFormControl_SetDisabled(void* element, bool disable) {
    if (!element) return;
    RMLUI_TRY
    auto* form_control = dynamic_cast<Rml::ElementFormControl*>(static_cast<Rml::Element*>(element));
    if (form_control) form_control->SetDisabled(disable);
    RMLUI_CATCH_VOID
}

bool RmlUi_ElementFormControl_IsSubmitted(void* element) {
    if (!element) return false;
    RMLUI_TRY
    auto* form_control = dynamic_cast<Rml::ElementFormControl*>(static_cast<Rml::Element*>(element));
    return form_control ? form_control->IsSubmitted() : false;
    RMLUI_CATCH_RET(false)
}

void RmlUi_ElementForm_Submit(void* element, const char* name, const char* submit_value) {
    if (!element) return;
    RMLUI_TRY
    auto* form = dynamic_cast<Rml::ElementForm*>(static_cast<Rml::Element*>(element));
    if (form) form->Submit(name ? name : "", submit_value ? submit_value : "");
    RMLUI_CATCH_VOID
}

void RmlUi_ElementTabSet_SetNumTabs(void* element, int num_tabs) {
    RMLUI_TRY
    // TabSet manages tabs dynamically as elements are added
    RMLUI_CATCH_VOID
}

void RmlUi_ElementTabSet_SetActiveTab(void* element, int tab_index) {
    if (!element) return;
    RMLUI_TRY
    auto* tabset = dynamic_cast<Rml::ElementTabSet*>(static_cast<Rml::Element*>(element));
    if (tabset) tabset->SetActiveTab(tab_index);
    RMLUI_CATCH_VOID
}

int RmlUi_ElementTabSet_GetActiveTab(void* element) {
    if (!element) return -1;
    RMLUI_TRY
    auto* tabset = dynamic_cast<Rml::ElementTabSet*>(static_cast<Rml::Element*>(element));
    return tabset ? tabset->GetActiveTab() : -1;
    RMLUI_CATCH_RET(0)
}

int RmlUi_ElementTabSet_GetNumTabs(void* element) {
    if (!element) return 0;
    RMLUI_TRY
    auto* tabset = dynamic_cast<Rml::ElementTabSet*>(static_cast<Rml::Element*>(element));
    return tabset ? tabset->GetNumTabs() : 0;
    RMLUI_CATCH_RET(0)
}

void RmlUi_ElementTabSet_SetTab(void* element, int tab_index, const char* rml) {
    if (!element || !rml) return;
    RMLUI_TRY
    auto* tabset = dynamic_cast<Rml::ElementTabSet*>(static_cast<Rml::Element*>(element));
    if (tabset) tabset->SetTab(tab_index, rml);
    RMLUI_CATCH_VOID
}

void RmlUi_ElementTabSet_SetPanel(void* element, int tab_index, const char* rml) {
    if (!element || !rml) return;
    RMLUI_TRY
    auto* tabset = dynamic_cast<Rml::ElementTabSet*>(static_cast<Rml::Element*>(element));
    if (tabset) tabset->SetPanel(tab_index, rml);
    RMLUI_CATCH_VOID
}

void RmlUi_ElementTabSet_RemoveTab(void* element, int tab_index) {
    if (!element) return;
    RMLUI_TRY
    auto* tabset = dynamic_cast<Rml::ElementTabSet*>(static_cast<Rml::Element*>(element));
    if (tabset) tabset->RemoveTab(tab_index);
    RMLUI_CATCH_VOID
}

const char* RmlUi_ElementSelect_GetValue(void* element) {
    RMLUI_TRY
    if (!element) return "";
    auto* select = dynamic_cast<Rml::ElementFormControlSelect*>(static_cast<Rml::Element*>(element));
    return select ? to_cstr_unique<SelectValTag>(select->GetValue()) : "";
    RMLUI_CATCH_RET("")
}

const char* RmlUi_ElementTextArea_GetValue(void* element) {
    RMLUI_TRY
    if (!element) return "";
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    return ta ? to_cstr_unique<TextAreaValTag>(ta->GetValue()) : "";
    RMLUI_CATCH_RET("")
}

void RmlUi_ElementTextArea_SetValue(void* element, const char* value) {
    if (!element || !value) return;
    RMLUI_TRY
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    if (ta) ta->SetValue(value);
    RMLUI_CATCH_VOID
}

int RmlUi_ElementTextArea_GetNumColumns(void* element) {
    if (!element) return 0;
    RMLUI_TRY
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    return ta ? ta->GetNumColumns() : 0;
    RMLUI_CATCH_RET(0)
}

void RmlUi_ElementTextArea_SetNumColumns(void* element, int num_columns) {
    if (!element) return;
    RMLUI_TRY
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    if (ta) ta->SetNumColumns(num_columns);
    RMLUI_CATCH_VOID
}

int RmlUi_ElementTextArea_GetNumRows(void* element) {
    if (!element) return 0;
    RMLUI_TRY
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    return ta ? ta->GetNumRows() : 0;
    RMLUI_CATCH_RET(0)
}

void RmlUi_ElementTextArea_SetNumRows(void* element, int num_rows) {
    if (!element) return;
    RMLUI_TRY
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    if (ta) ta->SetNumRows(num_rows);
    RMLUI_CATCH_VOID
}

int RmlUi_ElementTextArea_GetMaxLength(void* element) {
    if (!element) return -1;
    RMLUI_TRY
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    return ta ? ta->GetMaxLength() : -1;
    RMLUI_CATCH_RET(0)
}

void RmlUi_ElementTextArea_SetMaxLength(void* element, int max_length) {
    if (!element) return;
    RMLUI_TRY
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    if (ta) ta->SetMaxLength(max_length);
    RMLUI_CATCH_VOID
}

bool RmlUi_ElementTextArea_GetWordWrap(void* element) {
    if (!element) return false;
    RMLUI_TRY
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    return ta && ta->GetWordWrap();
    RMLUI_CATCH_RET(false)
}

void RmlUi_ElementTextArea_SetWordWrap(void* element, bool word_wrap) {
    if (!element) return;
    RMLUI_TRY
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    if (ta) ta->SetWordWrap(word_wrap);
    RMLUI_CATCH_VOID
}

void RmlUi_ElementTextArea_Select(void* element) {
    if (!element) return;
    RMLUI_TRY
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    if (ta) ta->Select();
    RMLUI_CATCH_VOID
}

void RmlUi_ElementTextArea_GetSelection(void* element, int* selection_start, int* selection_end, const char** selected_text) {
    RMLUI_TRY
    if (!element) {
        if (selection_start) *selection_start = 0;
        if (selection_end) *selection_end = 0;
        if (selected_text) *selected_text = "";
        return;
    }
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    if (ta) {
        Rml::String sel_text;
        ta->GetSelection(selection_start, selection_end, &sel_text);
        if (selected_text) {
            *selected_text = to_cstr_unique<TextAreaSelTextTag>(sel_text);
        }
    } else {
        if (selection_start) *selection_start = 0;
        if (selection_end) *selection_end = 0;
        if (selected_text) *selected_text = "";
    }
    RMLUI_CATCH_VOID
}

void RmlUi_ElementTextArea_SetSelectionRange(void* element, int selection_start, int selection_end) {
    if (!element) return;
    RMLUI_TRY
    auto* ta = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    if (ta) ta->SetSelectionRange(selection_start, selection_end);
    RMLUI_CATCH_VOID
}
void RmlUi_ElementTextArea_SetCompositionRange(void* element, int range_start, int range_end) {
    if (!element) return;
    RMLUI_TRY
    auto* text = dynamic_cast<Rml::ElementFormControlTextArea*>(static_cast<Rml::Element*>(element));
    if (text) text->SetCompositionRange(range_start, range_end);
    RMLUI_CATCH_VOID
}


float RmlUi_ElementProgress_GetValue(void* element) {
    if (!element) return 0.0f;
    RMLUI_TRY
    auto* prog = dynamic_cast<Rml::ElementProgress*>(static_cast<Rml::Element*>(element));
    return prog ? prog->GetValue() : 0.0f;
    RMLUI_CATCH_RET(0.f)
}

void RmlUi_ElementProgress_SetValue(void* element, float value) {
    if (!element) return;
    RMLUI_TRY
    auto* prog = dynamic_cast<Rml::ElementProgress*>(static_cast<Rml::Element*>(element));
    if (prog) prog->SetValue(value);
    RMLUI_CATCH_VOID
}

float RmlUi_ElementProgress_GetMax(void* element) {
    if (!element) return 1.0f;
    RMLUI_TRY
    auto* prog = dynamic_cast<Rml::ElementProgress*>(static_cast<Rml::Element*>(element));
    return prog ? prog->GetMax() : 1.0f;
    RMLUI_CATCH_RET(0.f)
}

void RmlUi_ElementProgress_SetMax(void* element, float max_value) {
    if (!element) return;
    RMLUI_TRY
    auto* prog = dynamic_cast<Rml::ElementProgress*>(static_cast<Rml::Element*>(element));
    if (prog) prog->SetMax(max_value);
    RMLUI_CATCH_VOID
}

// ── Debugger ─────────────────────────────────────────────────────────────────

bool RmlUi_Debugger_Initialise(void* ctx) {
    RMLUI_TRY
    auto* context = static_cast<Rml::Context*>(ctx);
    if (!context || !Rml::Debugger::Initialise(context)) return false;
    g_debuggerTarget = context;
    return true;
    RMLUI_CATCH_RET(false)
}
void RmlUi_Debugger_Shutdown() {
    RMLUI_TRY
    g_debuggerTarget = nullptr;
    Rml::Debugger::Shutdown();
    RMLUI_CATCH_VOID
}
void RmlUi_Debugger_SetContext(void* ctx) {
    if (ctx) RmlUi_Debugger_TrySetContext(ctx);
}
bool RmlUi_Debugger_TrySetContext(void* ctx) {
    RMLUI_TRY
    auto* previous = g_debuggerTarget;
    auto* context = static_cast<Rml::Context*>(ctx);
    if (!Rml::Debugger::SetContext(context)) return false;
    g_debuggerTarget = context;
    // SetContext queues the old hook for destruction. Release it before debugger shutdown frees its instancer.
    if (previous) previous->Update();
    return true;
    RMLUI_CATCH_RET(false)
}
void RmlUi_Debugger_SetVisible(bool v) {
    RMLUI_TRY
    Rml::Debugger::SetVisible(v);
    RMLUI_CATCH_VOID
}
bool RmlUi_Debugger_IsVisible()        {
    RMLUI_TRY
    return Rml::Debugger::IsVisible();
    RMLUI_CATCH_RET(false)
}

// ── Plugins ──────────────────────────────────────────────────────────────────

void RmlUi_Lottie_Initialise() {
    RMLUI_TRY
#if defined(RMLUI_WRAPPER_HAS_LOTTIE)
    Rml::Lottie::Initialise();
#endif
    RMLUI_CATCH_VOID
}

void RmlUi_SVG_Initialise() {
    RMLUI_TRY
#if defined(RMLUI_WRAPPER_HAS_SVG)
    Rml::SVG::Initialise();
#endif
    RMLUI_CATCH_VOID
}

void RmlUi_Lua_Initialise() {
    RMLUI_TRY
#if defined(RMLUI_WRAPPER_HAS_LUA)
    Rml::Lua::Initialise();
#endif
    RMLUI_CATCH_VOID
}



bool RmlUi_ElementProgress_GetIntrinsicDimensions(void* element, float* dim_x, float* dim_y, float* ratio) {
    if (!element || !dim_x || !dim_y || !ratio) return false;
    RMLUI_TRY
    Rml::Vector2f dim;
    bool res = static_cast<Rml::ElementProgress*>(element)->GetIntrinsicDimensions(dim, *ratio);
    *dim_x = dim.x;
    *dim_y = dim.y;
    return res;
    RMLUI_CATCH_RET(false)
}
bool RmlUi_ElementTextArea_GetIntrinsicDimensions(void* element, float* dim_x, float* dim_y, float* ratio) {
    if (!element || !dim_x || !dim_y || !ratio) return false;
    RMLUI_TRY
    Rml::Vector2f dim;
    bool res = static_cast<Rml::ElementFormControlTextArea*>(element)->GetIntrinsicDimensions(dim, *ratio);
    *dim_x = dim.x;
    *dim_y = dim.y;
    return res;
    RMLUI_CATCH_RET(false)
}
void RmlUi_ElementTabSet_ProcessDefaultAction(void* element, void* event) {
    RMLUI_TRY
    if (element && event) static_cast<Rml::ElementTabSet*>(element)->ProcessDefaultAction(*static_cast<Rml::Event*>(event));
    RMLUI_CATCH_VOID
}
void RmlUi_ElementText_AddLine(void* element, float x, float y, const char* line) {
    RMLUI_TRY
    if (element && line) static_cast<Rml::ElementText*>(element)->AddLine(Rml::Vector2f(x, y), line);
    RMLUI_CATCH_VOID
}
void* RmlUi_Element_GetStyleSheet(void* element) {
    RMLUI_TRY
    return element ? (void*)static_cast<Rml::Element*>(element)->GetStyleSheet() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_Element_GetRelativeOffset(void* element, float* offset_x, float* offset_y) {
    if (!element || !offset_x || !offset_y) return;
    RMLUI_TRY
    auto o = static_cast<Rml::Element*>(element)->GetRelativeOffset();
    *offset_x = o.x; *offset_y = o.y;
    RMLUI_CATCH_VOID
}
void RmlUi_Element_GetAbsoluteOffset(void* element, float* offset_x, float* offset_y) {
    if (!element || !offset_x || !offset_y) return;
    RMLUI_TRY
    auto o = static_cast<Rml::Element*>(element)->GetAbsoluteOffset();
    *offset_x = o.x; *offset_y = o.y;
    RMLUI_CATCH_VOID
}
void RmlUi_Element_SetClipArea(void* element, int clip_area) {
    RMLUI_TRY
    if (element) static_cast<Rml::Element*>(element)->SetClipArea(static_cast<Rml::BoxArea>(clip_area));
    RMLUI_CATCH_VOID
}
int RmlUi_Element_GetClipArea(void* element) {
    RMLUI_TRY
    return element ? static_cast<int>(static_cast<Rml::Element*>(element)->GetClipArea()) : 0;
    RMLUI_CATCH_RET(0)
}
void* RmlUi_Element_GetFocusLeafNode(void* element) {
    RMLUI_TRY
    return element ? static_cast<Rml::Element*>(element)->GetFocusLeafNode() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

struct EventDispatcherSummaryTag {};

void RmlUi_Element_SetScrollableOverflowRectangle(void* element, float x, float y, bool clamp_scroll_offset) {
    RMLUI_TRY
    if (element) static_cast<Rml::Element*>(element)->SetScrollableOverflowRectangle(Rml::Vector2f(x, y), clamp_scroll_offset);
    RMLUI_CATCH_VOID
}

int RmlUi_Element_GetNumBoxes(void* element) {
    RMLUI_TRY
    return element ? static_cast<Rml::Element*>(element)->GetNumBoxes() : 0;
    RMLUI_CATCH_RET(0)
}

bool RmlUi_Element_GetIntrinsicDimensions(void* element, float* out_width, float* out_height, float* out_ratio) {
    if (!element || !out_width || !out_height || !out_ratio) return false;
    RMLUI_TRY
    Rml::Vector2f dim;
    float ratio = 0.0f;
    bool res = static_cast<Rml::Element*>(element)->GetIntrinsicDimensions(dim, ratio);
    *out_width = dim.x;
    *out_height = dim.y;
    *out_ratio = ratio;
    return res;
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_IsReplaced(void* element) {
    RMLUI_TRY
    return element ? static_cast<Rml::Element*>(element)->IsReplaced() : false;
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_IsPointWithinElement(void* element, float x, float y) {
    RMLUI_TRY
    return element ? static_cast<Rml::Element*>(element)->IsPointWithinElement(Rml::Vector2f(x, y)) : false;
    RMLUI_CATCH_RET(false)
}

uint64_t RmlUi_Element_GetFontFaceHandle(void* element) {
    RMLUI_TRY
    return element ? static_cast<uint64_t>(static_cast<Rml::Element*>(element)->GetFontFaceHandle()) : 0;
    RMLUI_CATCH_RET(0)
}

void RmlUi_Element_GetContainingBlock(void* element, float* out_width, float* out_height) {
    if (!element || !out_width || !out_height) return;
    RMLUI_TRY
    auto cb = static_cast<Rml::Element*>(element)->GetContainingBlock();
    *out_width = cb.x;
    *out_height = cb.y;
    RMLUI_CATCH_VOID
}

int RmlUi_Element_GetPosition(void* element) {
    RMLUI_TRY
    return element ? static_cast<int>(static_cast<Rml::Element*>(element)->GetPosition()) : 0;
    RMLUI_CATCH_RET(0)
}

int RmlUi_Element_GetFloat(void* element) {
    RMLUI_TRY
    return element ? static_cast<int>(static_cast<Rml::Element*>(element)->GetFloat()) : 0;
    RMLUI_CATCH_RET(0)
}

int RmlUi_Element_GetDisplay(void* element) {
    RMLUI_TRY
    return element ? static_cast<int>(static_cast<Rml::Element*>(element)->GetDisplay()) : 0;
    RMLUI_CATCH_RET(0)
}

bool RmlUi_Element_Project(void* element, float* io_x, float* io_y) {
    if (!element || !io_x || !io_y) return false;
    RMLUI_TRY
    Rml::Vector2f pt(*io_x, *io_y);
    bool res = static_cast<Rml::Element*>(element)->Project(pt);
    *io_x = pt.x;
    *io_y = pt.y;
    return res;
    RMLUI_CATCH_RET(false)
}

bool RmlUi_Element_ArePseudoClassesSet(void* element, const char* pseudo_classes) {
    if (!element || !pseudo_classes) return false;
    RMLUI_TRY
    Rml::StringList list;
    Rml::StringUtilities::ExpandString(list, pseudo_classes, ' ');
    return static_cast<Rml::Element*>(element)->ArePseudoClassesSet(list);
    RMLUI_CATCH_RET(false)
}

void* RmlUi_Element_GetContext(void* element) {
    RMLUI_TRY
    return element ? static_cast<Rml::Element*>(element)->GetContext() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

void* RmlUi_Element_GetRenderManager(void* element) {
    RMLUI_TRY
    return element ? static_cast<Rml::Element*>(element)->GetRenderManager() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

void* RmlUi_Element_GetOffsetParent(void* element) {
    RMLUI_TRY
    return element ? static_cast<Rml::Element*>(element)->GetOffsetParent() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

const char* RmlUi_Element_GetEventDispatcherSummary(void* element) {
    RMLUI_TRY
    if (!element) return "";
    return to_cstr_unique<EventDispatcherSummaryTag>(static_cast<Rml::Element*>(element)->GetEventDispatcherSummary());
    RMLUI_CATCH_RET("")
}

void* RmlUi_Element_GetClosestScrollableContainer(void* element, float scroll_x, float scroll_y) {
    RMLUI_TRY
    using namespace Rml::Style;
    for (auto* candidate = static_cast<Rml::Element*>(element); candidate; candidate = candidate->GetParentNode()) {
        const auto& values = candidate->GetComputedValues();
        const auto overflow_x = values.overflow_x();
        const auto overflow_y = values.overflow_y();
        const bool scrollable_x = scroll_x != 0 && (overflow_x == Overflow::Auto || overflow_x == Overflow::Scroll)
            && candidate->GetScrollWidth() > candidate->GetClientWidth();
        const bool scrollable_y = scroll_y != 0 && (overflow_y == Overflow::Auto || overflow_y == Overflow::Scroll)
            && candidate->GetScrollHeight() > candidate->GetClientHeight();
        if (scrollable_x || scrollable_y || values.overscroll_behavior() == OverscrollBehavior::Contain)
            return candidate;
    }
    return nullptr;
    RMLUI_CATCH_RET(nullptr)
}

void* RmlUi_Element_GetDataModel(void* element) {
    RMLUI_TRY
    return element ? static_cast<Rml::Element*>(element)->GetDataModel() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}

void RmlUi_Element_ProcessDefaultAction(void* element, void* event) {
    RMLUI_TRY
    if (element && event) static_cast<Rml::Element*>(element)->ProcessDefaultAction(*static_cast<Rml::Event*>(event));
    RMLUI_CATCH_VOID
}


struct DataModelNameTag {};
struct ElementTextGenLineTag {};

int RmlUi_Context_GetNumDataModels(void* context) {
    if (!context) return 0;
    RMLUI_TRY
    return static_cast<int>(static_cast<Rml::Context*>(context)->GetDataModels().size());
    RMLUI_CATCH_RET(0)
}
void RmlUi_Context_GetDataModels(void* context, const char** out_names, void** out_constructors, int max_count) {
    if (!context || max_count <= 0) return;
    RMLUI_TRY
    // The upstream map is returned by value. Keep its entries alive until the
    // next enumeration on this thread. Model removal still invalidates constructors.
    static thread_local decltype(static_cast<Rml::Context*>(context)->GetDataModels()) models;
    models = static_cast<Rml::Context*>(context)->GetDataModels();
    int i = 0;
    for (const auto& pair : models) {
        if (i >= max_count) break;
        if (out_names) {
            out_names[i] = pair.first.c_str();
        }
        if (out_constructors) {
            out_constructors[i] = (void*)&pair.second;
        }
        i++;
    }
    RMLUI_CATCH_VOID
}
void RmlUi_Element_SetBox(void* element, void* box) {
    RMLUI_TRY
    if (element && box) static_cast<Rml::Element*>(element)->SetBox(*static_cast<Rml::Box*>(box));
    RMLUI_CATCH_VOID
}
void RmlUi_Element_AddBox(void* element, void* box, float offset_x, float offset_y) {
    RMLUI_TRY
    if (element && box) static_cast<Rml::Element*>(element)->AddBox(*static_cast<Rml::Box*>(box), Rml::Vector2f(offset_x, offset_y));
    RMLUI_CATCH_VOID
}
void* RmlUi_Element_GetBox(void* element) {
    RMLUI_TRY
    return element ? (void*)&static_cast<Rml::Element*>(element)->GetBox() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetBoxByIndex(void* element, int index, float* offset_x, float* offset_y) {
    if (!element) return nullptr;
    RMLUI_TRY
    Rml::Vector2f offset;
    const Rml::Box& box = static_cast<Rml::Element*>(element)->GetBox(index, offset);
    if (offset_x) *offset_x = offset.x;
    if (offset_y) *offset_y = offset.y;
    return (void*)&box;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetRenderBox(void* element, int fill_area, int index) {
    if (!element) return nullptr;
    RMLUI_TRY
    return new Rml::RenderBox(static_cast<Rml::Element*>(element)->GetRenderBox((Rml::BoxArea)fill_area, index));
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetLocalProperty(void* element, const char* name) {
    RMLUI_TRY
    return element ? (void*)static_cast<Rml::Element*>(element)->GetLocalProperty(name) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetLocalPropertyById(void* element, int id) {
    RMLUI_TRY
    return element ? (void*)static_cast<Rml::Element*>(element)->GetLocalProperty((Rml::PropertyId)id) : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetLocalStyleProperties(void* element) {
    RMLUI_TRY
    return element ? (void*)&static_cast<Rml::Element*>(element)->GetLocalStyleProperties() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
float RmlUi_Element_ResolveLength(void* element, float value, int unit) {
    RMLUI_TRY
    return element ? static_cast<Rml::Element*>(element)->ResolveLength(Rml::NumericValue(value, (Rml::Unit)unit)) : 0.0f;
    RMLUI_CATCH_RET(0.f)
}
float RmlUi_Element_ResolveNumericValue(void* element, float value, int unit, float base_value) {
    RMLUI_TRY
    return element ? static_cast<Rml::Element*>(element)->ResolveNumericValue(Rml::NumericValue(value, (Rml::Unit)unit), base_value) : 0.0f;
    RMLUI_CATCH_RET(0.f)
}
void* RmlUi_Element_IterateLocalProperties(void* element, void* filter_inherited_by) {
    if (!element) return nullptr;
    RMLUI_TRY
    return new Rml::PropertiesIteratorView(static_cast<Rml::Element*>(element)->IterateLocalProperties(static_cast<Rml::Element*>(filter_inherited_by)));
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_Element_SetAttributes(void* element, void* attributes) {
    RMLUI_TRY
    if (element && attributes) static_cast<Rml::Element*>(element)->SetAttributes(*static_cast<Rml::Dictionary*>(attributes));
    RMLUI_CATCH_VOID
}
void* RmlUi_Element_GetStyle(void* element) {
    RMLUI_TRY
    return element ? (void*)static_cast<Rml::Element*>(element)->GetStyle() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetEventDispatcher(void* element) {
    RMLUI_TRY
    return element ? (void*)static_cast<Rml::Element*>(element)->GetEventDispatcher() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetElementBackgroundBorder(void* element) {
    RMLUI_TRY
    return element ? (void*)static_cast<Rml::Element*>(element)->GetElementBackgroundBorder() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetElementScroll(void* element) {
    RMLUI_TRY
    return element ? (void*)static_cast<Rml::Element*>(element)->GetElementScroll() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void* RmlUi_Element_GetTransformState(void* element) {
    RMLUI_TRY
    return element ? (void*)static_cast<Rml::Element*>(element)->GetTransformState() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
void RmlUi_Element_SetInstancer(void* element, void* instancer) {
    RMLUI_TRY
    if (element) static_cast<Rml::Element*>(element)->SetInstancer(static_cast<Rml::ElementInstancer*>(instancer));
    RMLUI_CATCH_VOID
}
void* RmlUi_Element_GetComputedValues(void* element) {
    RMLUI_TRY
    return element ? (void*)&static_cast<Rml::Element*>(element)->GetComputedValues() : nullptr;
    RMLUI_CATCH_RET(nullptr)
}
int RmlUi_ElementText_GetNumLines(void* element) {
    RMLUI_TRY
    return element ? static_cast<int>(static_cast<Rml::ElementText*>(element)->GetLines().size()) : 0;
    RMLUI_CATCH_RET(0)
}

struct ElementTextLineTag {};

const char* RmlUi_ElementText_GetLine(void* element, int index, float* x, float* y, int* width) {
    RMLUI_TRY
    if (!element || index < 0 || !x || !y || !width) return nullptr;
    const auto& lines = static_cast<Rml::ElementText*>(element)->GetLines();
    if (static_cast<size_t>(index) >= lines.size()) return nullptr;
    const auto& line = lines[index];
    *x = line.position.x;
    *y = line.position.y;
    *width = line.width;
    return to_cstr_unique<ElementTextLineTag>(line.text);
    RMLUI_CATCH_RET(nullptr)
}

bool RmlUi_ElementText_GenerateLine(void* element, const char** out_line, int* line_length, float* line_width, int line_begin, float maximum_line_width, float right_spacing_width, bool trim_whitespace_prefix, bool decode_escape_characters, bool allow_empty) {
    if (!element || !line_length || !line_width) return false;
    RMLUI_TRY
    Rml::String line;
    int len = *line_length;
    float w = *line_width;
    bool res = static_cast<Rml::ElementText*>(element)->GenerateLine(line, len, w, line_begin, maximum_line_width, right_spacing_width, trim_whitespace_prefix, decode_escape_characters, allow_empty);
    *line_length = len;
    *line_width = w;
    if (out_line) *out_line = to_cstr_unique<ElementTextGenLineTag>(line);
    return res;
    RMLUI_CATCH_RET(false)
}


RMLUI_API void RmlUi_RenderBox_Free(void* render_box) {
    RMLUI_TRY
    if (render_box) delete static_cast<Rml::RenderBox*>(render_box);
    RMLUI_CATCH_VOID
}

RMLUI_API void RmlUi_PropertiesIteratorView_Free(void* iterator_view) {
    RMLUI_TRY
    if (iterator_view) delete static_cast<Rml::PropertiesIteratorView*>(iterator_view);
    RMLUI_CATCH_VOID
}

} // extern "C"
