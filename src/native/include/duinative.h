#pragma once

#include <stddef.h>
#include <stdint.h>

#if defined(_WIN32)
#  if defined(DUINATIVE_BUILD)
#    define DUINATIVE_API __declspec(dllexport)
#  else
#    define DUINATIVE_API __declspec(dllimport)
#  endif
#else
#  define DUINATIVE_API __attribute__((visibility("default")))
#endif

#ifdef __cplusplus
extern "C" {
#endif

typedef struct DuiNativeContext DuiNativeContext;
typedef struct DuiLayoutNode DuiLayoutNode;

typedef struct DuiNativeDrawVert {
    float position_x;
    float position_y;
    float uv_x;
    float uv_y;
    uint32_t color;
} DuiNativeDrawVert;

typedef struct DuiNativeDrawCommand {
    float clip_x;
    float clip_y;
    float clip_z;
    float clip_w;
    uint64_t texture_id;
    uint32_t element_count;
    uint32_t index_offset;
    uint32_t vertex_offset;
    uint8_t has_user_callback;
} DuiNativeDrawCommand;

typedef enum DuiLayoutDirection {
    DUI_LAYOUT_LEFT_TO_RIGHT = 0,
    DUI_LAYOUT_RIGHT_TO_LEFT = 1
} DuiLayoutDirection;

DUINATIVE_API uint32_t dui_native_abi_version(void);
DUINATIVE_API const char* dui_native_imgui_version(void);

DUINATIVE_API DuiNativeContext* dui_context_create(void);
DUINATIVE_API void dui_context_destroy(DuiNativeContext* context);
DUINATIVE_API void dui_context_set_current(DuiNativeContext* context);
DUINATIVE_API void dui_begin_frame(float width, float height, float delta_time, float scale);
DUINATIVE_API void dui_end_frame(void);
DUINATIVE_API void dui_input_mouse_position(float x, float y);
DUINATIVE_API void dui_input_mouse_button(int32_t button, uint8_t down);
DUINATIVE_API void dui_input_mouse_wheel(float horizontal, float vertical);
DUINATIVE_API void dui_input_key(int32_t imgui_key, uint8_t down);
DUINATIVE_API void dui_input_text_utf8(const char* text);
DUINATIVE_API void dui_input_reset(void);
DUINATIVE_API void dui_key_capture_begin(DuiNativeContext* context);
DUINATIVE_API void dui_key_capture_cancel(DuiNativeContext* context);
DUINATIVE_API uint8_t dui_key_capture_active(const DuiNativeContext* context);
DUINATIVE_API void dui_key_capture_submit(DuiNativeContext* context, const char* gesture);
DUINATIVE_API const char* dui_key_capture_take(DuiNativeContext* context);
DUINATIVE_API uint8_t dui_file_dialog_available(void);
DUINATIVE_API uint8_t dui_open_file_dialog(
    const char* title,
    char* output,
    size_t output_capacity);
DUINATIVE_API uint8_t dui_wants_capture_mouse(void);
DUINATIVE_API uint8_t dui_wants_capture_keyboard(void);
DUINATIVE_API uint8_t dui_surface_begin(const char* stable_id, float x, float y, float width, float height);
DUINATIVE_API void dui_surface_end(void);
DUINATIVE_API uint8_t dui_virtual_list_begin(
    const char* stable_id,
    float x,
    float y,
    float width,
    float height,
    float content_height,
    float* content_x,
    float* content_y,
    float* scroll_y);
DUINATIVE_API void dui_virtual_list_end(void);
DUINATIVE_API void dui_virtual_list_scroll_to_bottom(void);
DUINATIVE_API void dui_set_cursor(float x, float y);
DUINATIVE_API void dui_push_id(int32_t id);
DUINATIVE_API void dui_pop_id(void);
DUINATIVE_API uint8_t dui_invisible_button(const char* stable_id, float width, float height);
DUINATIVE_API uint8_t dui_input_text(
    const char* stable_id,
    float x,
    float y,
    float width,
    char* buffer,
    size_t capacity);
DUINATIVE_API uint8_t dui_input_text_commit(
    const char* stable_id,
    float x,
    float y,
    float width,
    char* buffer,
    size_t capacity,
    uint8_t request_focus);
DUINATIVE_API void dui_begin_disabled(uint8_t disabled);
DUINATIVE_API void dui_end_disabled(void);
DUINATIVE_API uint8_t dui_item_hovered(void);
DUINATIVE_API uint8_t dui_item_active(void);
DUINATIVE_API uint8_t dui_mouse_hovering_rect(float x1, float y1, float x2, float y2);
DUINATIVE_API uint8_t dui_mouse_clicked(int32_t button);
DUINATIVE_API uint8_t dui_mouse_double_clicked(int32_t button);
DUINATIVE_API uint8_t dui_key_pressed(int32_t imgui_key, uint8_t repeat);
DUINATIVE_API void dui_mouse_position(float* x, float* y);
DUINATIVE_API void dui_mouse_delta(float* x, float* y);
DUINATIVE_API uint8_t dui_clipboard_available(void);
DUINATIVE_API uint8_t dui_clipboard_set_text(const char* text);
DUINATIVE_API void dui_text_size(const char* text, float* width, float* height);
DUINATIVE_API void dui_draw_push_clip(float x1, float y1, float x2, float y2);
DUINATIVE_API void dui_draw_pop_clip(void);
DUINATIVE_API void dui_draw_rect_filled(
    float x1, float y1, float x2, float y2, uint32_t color, float rounding);
DUINATIVE_API void dui_draw_rect(
    float x1, float y1, float x2, float y2, uint32_t color, float rounding, float thickness);
DUINATIVE_API void dui_draw_line(
    float x1, float y1, float x2, float y2, uint32_t color, float thickness);
DUINATIVE_API void dui_draw_text(float x, float y, uint32_t color, const char* text);
DUINATIVE_API uint8_t dui_slider_float(
    const char* stable_id,
    float x,
    float y,
    float width,
    float minimum,
    float maximum,
    float* value);
DUINATIVE_API uint8_t dui_input_float(
    const char* stable_id,
    float x,
    float y,
    float width,
    float step,
    float* value);
DUINATIVE_API uint8_t dui_combo_begin(
    const char* stable_id,
    float x,
    float y,
    float width,
    const char* preview);
DUINATIVE_API uint8_t dui_combo_item(
    const char* label,
    int32_t index,
    uint8_t selected,
    uint8_t keep_popup_open);
DUINATIVE_API void dui_combo_separator(void);
DUINATIVE_API void dui_combo_end(void);
DUINATIVE_API uint8_t dui_drag_float_range2(
    const char* stable_id,
    float x,
    float y,
    float width,
    float speed,
    float minimum,
    float maximum,
    float* lower,
    float* upper);
DUINATIVE_API uint8_t dui_color_edit4(
    const char* stable_id,
    float x,
    float y,
    float width,
    float* red,
    float* green,
    float* blue,
    float* alpha);
DUINATIVE_API void dui_draw_spinner(
    float center_x,
    float center_y,
    float radius,
    float thickness,
    float time,
    uint32_t color);

DUINATIVE_API const uint8_t* dui_font_atlas_rgba32(
    int32_t* width,
    int32_t* height,
    int32_t* bytes_per_pixel);
DUINATIVE_API void dui_font_atlas_set_texture(uint64_t texture_id);
DUINATIVE_API uint8_t dui_font_load_file(const char* path, float size_pixels, uint8_t chinese_full);

DUINATIVE_API int32_t dui_draw_list_count(void);
DUINATIVE_API const DuiNativeDrawVert* dui_draw_vertices(int32_t list, int32_t* count);
DUINATIVE_API const void* dui_draw_indices(int32_t list, int32_t* count, int32_t* index_size);
DUINATIVE_API int32_t dui_draw_command_count(int32_t list);
DUINATIVE_API uint8_t dui_draw_command(
    int32_t list,
    int32_t command,
    DuiNativeDrawCommand* output);

DUINATIVE_API DuiLayoutNode* dui_layout_node_create(void);
DUINATIVE_API void dui_layout_node_destroy(DuiLayoutNode* node);
DUINATIVE_API void dui_layout_node_insert_child(DuiLayoutNode* node, DuiLayoutNode* child, size_t index);
DUINATIVE_API void dui_layout_node_remove_child(DuiLayoutNode* node, DuiLayoutNode* child);
DUINATIVE_API void dui_layout_set_width(DuiLayoutNode* node, float value);
DUINATIVE_API void dui_layout_set_height(DuiLayoutNode* node, float value);
DUINATIVE_API void dui_layout_set_width_percent(DuiLayoutNode* node, float value);
DUINATIVE_API void dui_layout_set_height_percent(DuiLayoutNode* node, float value);
DUINATIVE_API void dui_layout_set_flex_direction(DuiLayoutNode* node, int32_t direction);
DUINATIVE_API void dui_layout_set_flex_grow(DuiLayoutNode* node, float value);
DUINATIVE_API void dui_layout_set_position_type(DuiLayoutNode* node, int32_t value);
DUINATIVE_API void dui_layout_set_align_items(DuiLayoutNode* node, int32_t value);
DUINATIVE_API void dui_layout_set_justify_content(DuiLayoutNode* node, int32_t value);
DUINATIVE_API void dui_layout_set_display(DuiLayoutNode* node, int32_t visible);
DUINATIVE_API void dui_layout_set_gap(DuiLayoutNode* node, float value);
DUINATIVE_API void dui_layout_set_padding(DuiLayoutNode* node, int32_t edge, float value);
DUINATIVE_API void dui_layout_set_margin(DuiLayoutNode* node, int32_t edge, float value);
DUINATIVE_API void dui_layout_calculate(
    DuiLayoutNode* node,
    float available_width,
    float available_height,
    DuiLayoutDirection direction);
DUINATIVE_API float dui_layout_left(const DuiLayoutNode* node);
DUINATIVE_API float dui_layout_top(const DuiLayoutNode* node);
DUINATIVE_API float dui_layout_width(const DuiLayoutNode* node);
DUINATIVE_API float dui_layout_height(const DuiLayoutNode* node);
DUINATIVE_API uint8_t dui_layout_had_overflow(const DuiLayoutNode* node);

#ifdef __cplusplus
}
#endif
