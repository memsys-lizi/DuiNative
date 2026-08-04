#include "duinative.h"

#include "imgui.h"
#include "yoga/Yoga.h"

#include <cmath>
#include <cstring>
#include <new>
#include <string>

#if defined(_WIN32)
#include <windows.h>
#include <shobjidl.h>
#endif

struct DuiNativeContext {
    ImGuiContext* imgui;
    bool key_capture_active;
    bool key_capture_has_result;
    std::string key_capture_result;
};

struct DuiLayoutNode {
    YGNodeRef yoga;
};

namespace {
ImDrawData* draw_data() {
    return ImGui::GetCurrentContext() == nullptr ? nullptr : ImGui::GetDrawData();
}

ImDrawList* draw_list(int32_t index) {
    auto* data = draw_data();
    if (data == nullptr || index < 0 || index >= data->CmdListsCount) {
        return nullptr;
    }
    return data->CmdLists[index];
}

YGEdge yoga_edge(int32_t edge) {
    if (edge < static_cast<int32_t>(YGEdgeLeft) || edge > static_cast<int32_t>(YGEdgeAll)) {
        return YGEdgeAll;
    }
    return static_cast<YGEdge>(edge);
}

#if defined(_WIN32)
std::wstring utf8_to_wide(const char* value) {
    if (value == nullptr || value[0] == '\0') return std::wstring();
    const auto length = MultiByteToWideChar(CP_UTF8, 0, value, -1, nullptr, 0);
    if (length <= 1) return std::wstring();
    std::wstring result(static_cast<size_t>(length), L'\0');
    MultiByteToWideChar(CP_UTF8, 0, value, -1, result.data(), length);
    result.resize(static_cast<size_t>(length - 1));
    return result;
}
#endif
}

uint32_t dui_native_abi_version() {
    return 1;
}

const char* dui_native_imgui_version() {
    return IMGUI_VERSION;
}

DuiNativeContext* dui_context_create() {
    auto* context = new (std::nothrow) DuiNativeContext{};
    if (context == nullptr) {
        return nullptr;
    }
    IMGUI_CHECKVERSION();
    context->imgui = ImGui::CreateContext();
    if (context->imgui == nullptr) {
        delete context;
        return nullptr;
    }
    ImGui::SetCurrentContext(context->imgui);
    auto& io = ImGui::GetIO();
    io.ConfigFlags |= ImGuiConfigFlags_NavEnableKeyboard;
#ifdef IMGUI_HAS_DOCK
    io.ConfigFlags |= ImGuiConfigFlags_DockingEnable;
#endif
    io.IniFilename = nullptr;
    io.LogFilename = nullptr;
    io.Fonts->AddFontDefault();
    return context;
}

void dui_context_destroy(DuiNativeContext* context) {
    if (context == nullptr) {
        return;
    }
    ImGui::DestroyContext(context->imgui);
    context->imgui = nullptr;
    delete context;
}

void dui_context_set_current(DuiNativeContext* context) {
    ImGui::SetCurrentContext(context == nullptr ? nullptr : context->imgui);
}

void dui_begin_frame(float width, float height, float delta_time, float scale) {
    auto& io = ImGui::GetIO();
    io.DisplaySize = ImVec2(width, height);
    io.DisplayFramebufferScale = ImVec2(scale, scale);
    io.DeltaTime = delta_time > 0.0F ? delta_time : 1.0F / 60.0F;
    ImGui::NewFrame();
}

void dui_end_frame() {
    ImGui::Render();
}

void dui_input_mouse_position(float x, float y) {
    ImGui::GetIO().AddMousePosEvent(x, y);
}

void dui_input_mouse_button(int32_t button, uint8_t down) {
    ImGui::GetIO().AddMouseButtonEvent(button, down != 0);
}

void dui_input_mouse_wheel(float horizontal, float vertical) {
    ImGui::GetIO().AddMouseWheelEvent(horizontal, vertical);
}

void dui_input_key(int32_t imgui_key, uint8_t down) {
    ImGui::GetIO().AddKeyEvent(static_cast<ImGuiKey>(imgui_key), down != 0);
}

void dui_input_text_utf8(const char* text) {
    if (text != nullptr) {
        ImGui::GetIO().AddInputCharactersUTF8(text);
    }
}

void dui_input_reset() {
    auto& io = ImGui::GetIO();
    io.ClearInputKeys();
    io.ClearInputMouse();
}

void dui_key_capture_begin(DuiNativeContext* context) {
    if (context == nullptr) return;
    context->key_capture_result.clear();
    context->key_capture_has_result = false;
    context->key_capture_active = true;
}

void dui_key_capture_cancel(DuiNativeContext* context) {
    if (context == nullptr) return;
    context->key_capture_active = false;
    context->key_capture_has_result = false;
    context->key_capture_result.clear();
}

uint8_t dui_key_capture_active(const DuiNativeContext* context) {
    return context != nullptr && context->key_capture_active ? 1 : 0;
}

void dui_key_capture_submit(DuiNativeContext* context, const char* gesture) {
    if (context == nullptr || !context->key_capture_active || gesture == nullptr || gesture[0] == '\0') return;
    context->key_capture_result = gesture;
    context->key_capture_has_result = true;
    context->key_capture_active = false;
}

const char* dui_key_capture_take(DuiNativeContext* context) {
    if (context == nullptr || !context->key_capture_has_result) return nullptr;
    context->key_capture_has_result = false;
    return context->key_capture_result.c_str();
}

uint8_t dui_file_dialog_available() {
#if defined(_WIN32)
    return 1;
#else
    return 0;
#endif
}

uint8_t dui_open_file_dialog(const char* title, char* output, size_t output_capacity) {
    if (output == nullptr || output_capacity < 2) return 0;
    output[0] = '\0';
#if defined(_WIN32)
    const auto initialized = CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED | COINIT_DISABLE_OLE1DDE);
    const auto should_uninitialize = SUCCEEDED(initialized);
    IFileOpenDialog* dialog = nullptr;
    auto result = CoCreateInstance(
        CLSID_FileOpenDialog,
        nullptr,
        CLSCTX_INPROC_SERVER,
        IID_PPV_ARGS(&dialog));
    if (FAILED(result) || dialog == nullptr) {
        if (should_uninitialize) CoUninitialize();
        return 0;
    }
    const auto wide_title = utf8_to_wide(title);
    if (!wide_title.empty()) dialog->SetTitle(wide_title.c_str());
    result = dialog->Show(nullptr);
    if (SUCCEEDED(result)) {
        IShellItem* item = nullptr;
        result = dialog->GetResult(&item);
        if (SUCCEEDED(result) && item != nullptr) {
            PWSTR path = nullptr;
            result = item->GetDisplayName(SIGDN_FILESYSPATH, &path);
            if (SUCCEEDED(result) && path != nullptr) {
                const auto bytes = WideCharToMultiByte(CP_UTF8, 0, path, -1, nullptr, 0, nullptr, nullptr);
                if (bytes > 0 && static_cast<size_t>(bytes) <= output_capacity) {
                    WideCharToMultiByte(
                        CP_UTF8, 0, path, -1, output, static_cast<int>(output_capacity), nullptr, nullptr);
                } else {
                    result = HRESULT_FROM_WIN32(ERROR_INSUFFICIENT_BUFFER);
                }
                CoTaskMemFree(path);
            }
            item->Release();
        }
    }
    dialog->Release();
    if (should_uninitialize) CoUninitialize();
    return SUCCEEDED(result) && output[0] != '\0' ? 1 : 0;
#else
    (void)title;
    return 0;
#endif
}

uint8_t dui_wants_capture_mouse() {
    return ImGui::GetIO().WantCaptureMouse ? 1 : 0;
}

uint8_t dui_wants_capture_keyboard() {
    return ImGui::GetIO().WantCaptureKeyboard ? 1 : 0;
}

uint8_t dui_surface_begin(const char* stable_id, float x, float y, float width, float height) {
    ImGui::SetNextWindowPos(ImVec2(x, y));
    ImGui::SetNextWindowSize(ImVec2(width, height));
    constexpr auto flags =
        ImGuiWindowFlags_NoDecoration |
        ImGuiWindowFlags_NoMove |
        ImGuiWindowFlags_NoSavedSettings |
        ImGuiWindowFlags_NoBringToFrontOnFocus |
        ImGuiWindowFlags_NoBackground;
    return ImGui::Begin(stable_id == nullptr ? "##DuiNative" : stable_id, nullptr, flags) ? 1 : 0;
}

void dui_surface_end() {
    ImGui::End();
}

uint8_t dui_virtual_list_begin(
    const char* stable_id,
    float x,
    float y,
    float width,
    float height,
    float content_height,
    float* content_x,
    float* content_y,
    float* scroll_y) {
    ImGui::SetCursorScreenPos(ImVec2(x, y));
    ImGui::SetNextWindowContentSize(ImVec2(0.0F, content_height));
    ImGui::PushStyleVar(ImGuiStyleVar_WindowPadding, ImVec2(0.0F, 0.0F));
    const auto visible = ImGui::BeginChild(
        stable_id == nullptr ? "##DuiNative.VirtualList" : stable_id,
        ImVec2(width, height),
        ImGuiChildFlags_None,
        ImGuiWindowFlags_NoBackground);
    ImGui::PopStyleVar();
    const auto origin = ImGui::GetCursorScreenPos();
    if (content_x != nullptr) *content_x = origin.x;
    if (content_y != nullptr) *content_y = origin.y;
    if (scroll_y != nullptr) *scroll_y = ImGui::GetScrollY();
    return visible ? 1 : 0;
}

void dui_virtual_list_end() {
    ImGui::EndChild();
}

void dui_virtual_list_scroll_to_bottom() {
    ImGui::SetScrollY(ImGui::GetScrollMaxY());
}

void dui_set_cursor(float x, float y) {
    ImGui::SetCursorScreenPos(ImVec2(x, y));
}

void dui_push_id(int32_t id) {
    ImGui::PushID(id);
}

void dui_pop_id() {
    ImGui::PopID();
}

uint8_t dui_invisible_button(const char* stable_id, float width, float height) {
    return ImGui::InvisibleButton(stable_id, ImVec2(width, height)) ? 1 : 0;
}

uint8_t dui_input_text(
    const char* stable_id,
    float x,
    float y,
    float width,
    char* buffer,
    size_t capacity) {
    if (buffer == nullptr || capacity == 0) return 0;
    ImGui::SetCursorScreenPos(ImVec2(x, y));
    ImGui::SetNextItemWidth(width);
    return ImGui::InputText(
        stable_id == nullptr ? "##DuiNative.Input" : stable_id,
        buffer,
        capacity,
        ImGuiInputTextFlags_None) ? 1 : 0;
}

uint8_t dui_input_text_commit(
    const char* stable_id,
    float x,
    float y,
    float width,
    char* buffer,
    size_t capacity,
    uint8_t request_focus) {
    if (buffer == nullptr || capacity == 0) return 4;
    ImGui::SetCursorScreenPos(ImVec2(x, y));
    ImGui::SetNextItemWidth(width);
    if (request_focus != 0) ImGui::SetKeyboardFocusHere();
    const auto submitted = ImGui::InputText(
        stable_id == nullptr ? "##DuiNative.CommitInput" : stable_id,
        buffer,
        capacity,
        ImGuiInputTextFlags_EnterReturnsTrue | ImGuiInputTextFlags_AutoSelectAll);
    const auto active = ImGui::IsItemActive();
    const auto deactivated = ImGui::IsItemDeactivated();
    const auto edited = ImGui::IsItemDeactivatedAfterEdit();
    return static_cast<uint8_t>((submitted || edited ? 1 : 0) | (active ? 2 : 0) | (deactivated ? 4 : 0));
}

void dui_begin_disabled(uint8_t disabled) {
    ImGui::BeginDisabled(disabled != 0);
}

void dui_end_disabled() {
    ImGui::EndDisabled();
}

uint8_t dui_item_hovered() {
    return ImGui::IsItemHovered() ? 1 : 0;
}

uint8_t dui_item_active() {
    return ImGui::IsItemActive() ? 1 : 0;
}

uint8_t dui_mouse_hovering_rect(float x1, float y1, float x2, float y2) {
    return ImGui::IsMouseHoveringRect(ImVec2(x1, y1), ImVec2(x2, y2), true) ? 1 : 0;
}

uint8_t dui_mouse_clicked(int32_t button) {
    if (button < 0 || button >= ImGuiMouseButton_COUNT) return 0;
    return ImGui::IsMouseClicked(button, false) ? 1 : 0;
}

uint8_t dui_mouse_double_clicked(int32_t button) {
    if (button < 0 || button >= ImGuiMouseButton_COUNT) return 0;
    return ImGui::IsMouseDoubleClicked(button) ? 1 : 0;
}

uint8_t dui_key_pressed(int32_t imgui_key, uint8_t repeat) {
    if (imgui_key < ImGuiKey_NamedKey_BEGIN || imgui_key >= ImGuiKey_NamedKey_END) return 0;
    return ImGui::IsKeyPressed(static_cast<ImGuiKey>(imgui_key), repeat != 0) ? 1 : 0;
}

void dui_mouse_position(float* x, float* y) {
    const auto position = ImGui::GetMousePos();
    if (x != nullptr) *x = position.x;
    if (y != nullptr) *y = position.y;
}

void dui_mouse_delta(float* x, float* y) {
    const auto delta = ImGui::GetIO().MouseDelta;
    if (x != nullptr) *x = delta.x;
    if (y != nullptr) *y = delta.y;
}

uint8_t dui_clipboard_available() {
#if defined(_WIN32)
    return 1;
#else
    return 0;
#endif
}

uint8_t dui_clipboard_set_text(const char* text) {
#if defined(_WIN32)
    const auto wide = utf8_to_wide(text == nullptr ? "" : text);
    if (!OpenClipboard(nullptr)) return 0;
    if (!EmptyClipboard()) { CloseClipboard(); return 0; }
    const auto bytes = (wide.size() + 1) * sizeof(wchar_t);
    auto memory = GlobalAlloc(GMEM_MOVEABLE, bytes);
    if (memory == nullptr) { CloseClipboard(); return 0; }
    auto* destination = static_cast<wchar_t*>(GlobalLock(memory));
    if (destination == nullptr) { GlobalFree(memory); CloseClipboard(); return 0; }
    std::memcpy(destination, wide.c_str(), bytes);
    GlobalUnlock(memory);
    if (SetClipboardData(CF_UNICODETEXT, memory) == nullptr) {
        GlobalFree(memory);
        CloseClipboard();
        return 0;
    }
    CloseClipboard();
    return 1;
#else
    (void)text;
    return 0;
#endif
}

void dui_text_size(const char* text, float* width, float* height) {
    const auto size = ImGui::CalcTextSize(text == nullptr ? "" : text);
    if (width != nullptr) *width = size.x;
    if (height != nullptr) *height = size.y;
}

void dui_draw_push_clip(float x1, float y1, float x2, float y2) {
    ImGui::GetWindowDrawList()->PushClipRect(ImVec2(x1, y1), ImVec2(x2, y2), true);
}

void dui_draw_pop_clip() {
    ImGui::GetWindowDrawList()->PopClipRect();
}

void dui_draw_rect_filled(
    float x1, float y1, float x2, float y2, uint32_t color, float rounding) {
    ImGui::GetWindowDrawList()->AddRectFilled(
        ImVec2(x1, y1), ImVec2(x2, y2), color, rounding);
}

void dui_draw_rect(
    float x1, float y1, float x2, float y2, uint32_t color, float rounding, float thickness) {
    ImGui::GetWindowDrawList()->AddRect(
        ImVec2(x1, y1), ImVec2(x2, y2), color, rounding, thickness, ImDrawFlags_None);
}

void dui_draw_line(
    float x1, float y1, float x2, float y2, uint32_t color, float thickness) {
    ImGui::GetWindowDrawList()->AddLine(ImVec2(x1, y1), ImVec2(x2, y2), color, thickness);
}

void dui_draw_text(float x, float y, uint32_t color, const char* text) {
    ImGui::GetWindowDrawList()->AddText(ImVec2(x, y), color, text == nullptr ? "" : text);
}

uint8_t dui_slider_float(
    const char* stable_id,
    float x,
    float y,
    float width,
    float minimum,
    float maximum,
    float* value) {
    if (value == nullptr) return 0;
    ImGui::SetCursorScreenPos(ImVec2(x, y));
    ImGui::SetNextItemWidth(width);
    return ImGui::SliderFloat(stable_id, value, minimum, maximum, "%.3f") ? 1 : 0;
}

uint8_t dui_input_float(
    const char* stable_id,
    float x,
    float y,
    float width,
    float step,
    float* value) {
    if (value == nullptr) return 0;
    ImGui::SetCursorScreenPos(ImVec2(x, y));
    ImGui::SetNextItemWidth(width);
    return ImGui::InputFloat(
        stable_id == nullptr ? "##DuiNative.NumberInput" : stable_id,
        value,
        step,
        step > 0.0F ? step * 10.0F : 0.0F,
        "%.3f") ? 1 : 0;
}

uint8_t dui_combo_begin(
    const char* stable_id,
    float x,
    float y,
    float width,
    const char* preview) {
    ImGui::SetCursorScreenPos(ImVec2(x, y));
    ImGui::SetNextItemWidth(width);
    return ImGui::BeginCombo(
        stable_id == nullptr ? "##DuiNative.Select" : stable_id,
        preview == nullptr ? "" : preview) ? 1 : 0;
}

uint8_t dui_combo_item(
    const char* label,
    int32_t index,
    uint8_t selected,
    uint8_t keep_popup_open) {
    ImGui::PushID(index);
    const auto flags = keep_popup_open != 0
        ? ImGuiSelectableFlags_DontClosePopups
        : ImGuiSelectableFlags_None;
    const auto chosen = ImGui::Selectable(label == nullptr ? "" : label, selected != 0, flags);
    if (selected != 0) ImGui::SetItemDefaultFocus();
    ImGui::PopID();
    return chosen ? 1 : 0;
}

void dui_combo_separator() {
    ImGui::Separator();
}

void dui_combo_end() {
    ImGui::EndCombo();
}

uint8_t dui_drag_float_range2(
    const char* stable_id,
    float x,
    float y,
    float width,
    float speed,
    float minimum,
    float maximum,
    float* lower,
    float* upper) {
    if (lower == nullptr || upper == nullptr) return 0;
    ImGui::SetCursorScreenPos(ImVec2(x, y));
    ImGui::SetNextItemWidth(width);
    return ImGui::DragFloatRange2(
        stable_id == nullptr ? "##DuiNative.RangeSlider" : stable_id,
        lower,
        upper,
        speed,
        minimum,
        maximum,
        "%.3f",
        "%.3f") ? 1 : 0;
}

uint8_t dui_color_edit4(
    const char* stable_id,
    float x,
    float y,
    float width,
    float* red,
    float* green,
    float* blue,
    float* alpha) {
    if (red == nullptr || green == nullptr || blue == nullptr || alpha == nullptr) return 0;
    float color[4] = {*red, *green, *blue, *alpha};
    ImGui::SetCursorScreenPos(ImVec2(x, y));
    ImGui::SetNextItemWidth(width);
    const auto changed = ImGui::ColorEdit4(
        stable_id == nullptr ? "##DuiNative.ColorPicker" : stable_id,
        color,
        ImGuiColorEditFlags_AlphaBar | ImGuiColorEditFlags_AlphaPreviewHalf);
    if (changed) {
        *red = color[0];
        *green = color[1];
        *blue = color[2];
        *alpha = color[3];
    }
    return changed ? 1 : 0;
}

void dui_draw_spinner(
    float center_x,
    float center_y,
    float radius,
    float thickness,
    float time,
    uint32_t color) {
    auto* list = ImGui::GetWindowDrawList();
    constexpr int segments = 30;
    constexpr float pi = 3.14159265358979323846F;
    const auto start = static_cast<int>(std::abs(std::sin(time * 1.8F)) * (segments - 5));
    const auto minimum = pi * 2.0F * static_cast<float>(start) / static_cast<float>(segments);
    const auto maximum = pi * 2.0F * static_cast<float>(segments - 3) / static_cast<float>(segments);
    list->PathClear();
    for (int segment = 0; segment < segments; segment++) {
        const auto angle = minimum +
            (static_cast<float>(segment) / static_cast<float>(segments)) * (maximum - minimum) +
            time * 5.0F;
        list->PathLineTo(ImVec2(
            center_x + std::cos(angle) * radius,
            center_y + std::sin(angle) * radius));
    }
    list->PathStroke(color, ImDrawFlags_None, thickness);
}

const uint8_t* dui_font_atlas_rgba32(int32_t* width, int32_t* height, int32_t* bytes_per_pixel) {
    unsigned char* pixels = nullptr;
    ImGui::GetIO().Fonts->GetTexDataAsRGBA32(&pixels, width, height, bytes_per_pixel);
    return pixels;
}

void dui_font_atlas_set_texture(uint64_t texture_id) {
    ImGui::GetIO().Fonts->SetTexID(static_cast<ImTextureID>(texture_id));
}

uint8_t dui_font_load_file(const char* path, float size_pixels, uint8_t chinese_full) {
    if (path == nullptr || path[0] == '\0' || size_pixels <= 0.0F) return 0;
    auto& io = ImGui::GetIO();
    io.Fonts->Clear();
    const ImWchar* ranges = chinese_full != 0 ? io.Fonts->GetGlyphRangesChineseFull() : nullptr;
    ImFont* font = io.Fonts->AddFontFromFileTTF(path, size_pixels, nullptr, ranges);
    if (font == nullptr) {
        io.Fonts->AddFontDefault();
        return 0;
    }
    io.FontDefault = font;
    return 1;
}

int32_t dui_draw_list_count() {
    auto* data = draw_data();
    return data == nullptr ? 0 : data->CmdListsCount;
}

const DuiNativeDrawVert* dui_draw_vertices(int32_t list, int32_t* count) {
    auto* value = draw_list(list);
    if (value == nullptr) {
        if (count != nullptr) *count = 0;
        return nullptr;
    }
    if (count != nullptr) *count = value->VtxBuffer.Size;
    static_assert(sizeof(DuiNativeDrawVert) == sizeof(ImDrawVert));
    return reinterpret_cast<const DuiNativeDrawVert*>(value->VtxBuffer.Data);
}

const void* dui_draw_indices(int32_t list, int32_t* count, int32_t* index_size) {
    auto* value = draw_list(list);
    if (value == nullptr) {
        if (count != nullptr) *count = 0;
        if (index_size != nullptr) *index_size = static_cast<int32_t>(sizeof(ImDrawIdx));
        return nullptr;
    }
    if (count != nullptr) *count = value->IdxBuffer.Size;
    if (index_size != nullptr) *index_size = static_cast<int32_t>(sizeof(ImDrawIdx));
    return value->IdxBuffer.Data;
}

int32_t dui_draw_command_count(int32_t list) {
    auto* value = draw_list(list);
    return value == nullptr ? 0 : value->CmdBuffer.Size;
}

uint8_t dui_draw_command(int32_t list, int32_t command, DuiNativeDrawCommand* output) {
    auto* value = draw_list(list);
    if (value == nullptr || output == nullptr || command < 0 || command >= value->CmdBuffer.Size) {
        return 0;
    }
    const auto& source = value->CmdBuffer[command];
    output->clip_x = source.ClipRect.x;
    output->clip_y = source.ClipRect.y;
    output->clip_z = source.ClipRect.z;
    output->clip_w = source.ClipRect.w;
    output->texture_id = static_cast<uint64_t>(source.GetTexID());
    output->element_count = source.ElemCount;
    output->index_offset = source.IdxOffset;
    output->vertex_offset = source.VtxOffset;
    output->has_user_callback = source.UserCallback == nullptr ? 0 : 1;
    return 1;
}

DuiLayoutNode* dui_layout_node_create() {
    auto* node = new (std::nothrow) DuiLayoutNode{};
    if (node != nullptr) {
        node->yoga = YGNodeNew();
    }
    return node;
}

void dui_layout_node_destroy(DuiLayoutNode* node) {
    if (node != nullptr) {
        YGNodeFree(node->yoga);
        delete node;
    }
}

void dui_layout_node_insert_child(DuiLayoutNode* node, DuiLayoutNode* child, size_t index) {
    if (node != nullptr && child != nullptr) YGNodeInsertChild(node->yoga, child->yoga, index);
}

void dui_layout_node_remove_child(DuiLayoutNode* node, DuiLayoutNode* child) {
    if (node != nullptr && child != nullptr) YGNodeRemoveChild(node->yoga, child->yoga);
}

void dui_layout_set_width(DuiLayoutNode* node, float value) {
    if (node != nullptr) YGNodeStyleSetWidth(node->yoga, value);
}

void dui_layout_set_height(DuiLayoutNode* node, float value) {
    if (node != nullptr) YGNodeStyleSetHeight(node->yoga, value);
}

void dui_layout_set_width_percent(DuiLayoutNode* node, float value) {
    if (node != nullptr) YGNodeStyleSetWidthPercent(node->yoga, value);
}

void dui_layout_set_height_percent(DuiLayoutNode* node, float value) {
    if (node != nullptr) YGNodeStyleSetHeightPercent(node->yoga, value);
}

void dui_layout_set_flex_direction(DuiLayoutNode* node, int32_t direction) {
    if (node != nullptr) {
        YGNodeStyleSetFlexDirection(node->yoga, static_cast<YGFlexDirection>(direction));
    }
}

void dui_layout_set_flex_grow(DuiLayoutNode* node, float value) {
    if (node != nullptr) YGNodeStyleSetFlexGrow(node->yoga, value);
}

void dui_layout_set_position_type(DuiLayoutNode* node, int32_t value) {
    if (node != nullptr) {
        YGNodeStyleSetPositionType(node->yoga, static_cast<YGPositionType>(value));
    }
}

void dui_layout_set_align_items(DuiLayoutNode* node, int32_t value) {
    if (node != nullptr) YGNodeStyleSetAlignItems(node->yoga, static_cast<YGAlign>(value));
}

void dui_layout_set_justify_content(DuiLayoutNode* node, int32_t value) {
    if (node != nullptr) YGNodeStyleSetJustifyContent(node->yoga, static_cast<YGJustify>(value));
}

void dui_layout_set_display(DuiLayoutNode* node, int32_t visible) {
    if (node != nullptr) YGNodeStyleSetDisplay(node->yoga, visible != 0 ? YGDisplayFlex : YGDisplayNone);
}

void dui_layout_set_gap(DuiLayoutNode* node, float value) {
    if (node != nullptr) YGNodeStyleSetGap(node->yoga, YGGutterAll, value);
}

void dui_layout_set_padding(DuiLayoutNode* node, int32_t edge, float value) {
    if (node != nullptr) YGNodeStyleSetPadding(node->yoga, yoga_edge(edge), value);
}

void dui_layout_set_margin(DuiLayoutNode* node, int32_t edge, float value) {
    if (node != nullptr) YGNodeStyleSetMargin(node->yoga, yoga_edge(edge), value);
}

void dui_layout_calculate(
    DuiLayoutNode* node,
    float available_width,
    float available_height,
    DuiLayoutDirection direction) {
    if (node != nullptr) {
        YGNodeCalculateLayout(
            node->yoga,
            available_width,
            available_height,
            direction == DUI_LAYOUT_RIGHT_TO_LEFT ? YGDirectionRTL : YGDirectionLTR);
    }
}

float dui_layout_left(const DuiLayoutNode* node) {
    return node == nullptr ? 0.0F : YGNodeLayoutGetLeft(node->yoga);
}

float dui_layout_top(const DuiLayoutNode* node) {
    return node == nullptr ? 0.0F : YGNodeLayoutGetTop(node->yoga);
}

float dui_layout_width(const DuiLayoutNode* node) {
    return node == nullptr ? 0.0F : YGNodeLayoutGetWidth(node->yoga);
}

float dui_layout_height(const DuiLayoutNode* node) {
    return node == nullptr ? 0.0F : YGNodeLayoutGetHeight(node->yoga);
}

uint8_t dui_layout_had_overflow(const DuiLayoutNode* node) {
    return node != nullptr && YGNodeLayoutGetHadOverflow(node->yoga) ? 1 : 0;
}
