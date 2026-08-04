cmake_minimum_required(VERSION 3.24)
project(duinative_native_v1 VERSION 0.1.0 LANGUAGES C CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_POSITION_INDEPENDENT_CODE ON)

set(DUINATIVE_CIMGUI_DIR "${CMAKE_CURRENT_SOURCE_DIR}/vendor/cimgui" CACHE PATH "Pinned cimgui checkout")
set(DUINATIVE_YOGA_DIR "${CMAKE_CURRENT_SOURCE_DIR}/vendor/yoga" CACHE PATH "Pinned Yoga checkout")

if(NOT EXISTS "${DUINATIVE_CIMGUI_DIR}/cimgui.cpp")
  message(FATAL_ERROR "cimgui is missing. Run eng/bootstrap-native.ps1 or eng/bootstrap-native.sh.")
endif()
if(NOT EXISTS "${DUINATIVE_YOGA_DIR}/CMakeLists.txt")
  message(FATAL_ERROR "Yoga is missing. Run eng/bootstrap-native.ps1 or eng/bootstrap-native.sh.")
endif()

set(BUILD_SHARED_LIBS OFF CACHE BOOL "" FORCE)
# Yoga's top-level project always adds its own tests and downloads GoogleTest.
# The library lives in the nested yoga/ directory, so embedding only that
# directory keeps framework builds offline after the pinned sources exist.
add_subdirectory("${DUINATIVE_YOGA_DIR}/yoga" "${CMAKE_CURRENT_BINARY_DIR}/yoga" EXCLUDE_FROM_ALL)

set(IMGUI_DIR "${DUINATIVE_CIMGUI_DIR}/imgui")
add_library(duinative_native_v1 SHARED
  src/duinative.cpp
  "${DUINATIVE_CIMGUI_DIR}/cimgui.cpp"
  "${IMGUI_DIR}/imgui.cpp"
  "${IMGUI_DIR}/imgui_demo.cpp"
  "${IMGUI_DIR}/imgui_draw.cpp"
  "${IMGUI_DIR}/imgui_tables.cpp"
  "${IMGUI_DIR}/imgui_widgets.cpp"
)

target_compile_definitions(duinative_native_v1 PRIVATE
  DUINATIVE_BUILD
  # Keep the portable table-based hash path. Some cross compilers advertise
  # SSE 4.2 without enabling the crc32 instruction for every translation unit.
  IMGUI_USE_LEGACY_CRC32_ADLER
)
target_include_directories(duinative_native_v1
  PUBLIC "${CMAKE_CURRENT_SOURCE_DIR}/include"
  PRIVATE "${DUINATIVE_CIMGUI_DIR}" "${IMGUI_DIR}" "${DUINATIVE_YOGA_DIR}"
)
target_link_libraries(duinative_native_v1 PRIVATE yogacore)
if(WIN32)
  target_link_libraries(duinative_native_v1 PRIVATE ole32 shell32 user32 uuid)
endif()

if(MSVC)
  target_compile_options(duinative_native_v1 PRIVATE /W4 /permissive- /EHsc)
else()
  target_compile_options(duinative_native_v1 PRIVATE -Wall -Wextra -Wpedantic)
endif()

set_target_properties(duinative_native_v1 PROPERTIES
  OUTPUT_NAME "duinative_native_v1"
  PREFIX ""
  CXX_VISIBILITY_PRESET hidden
  VISIBILITY_INLINES_HIDDEN YES
)

install(TARGETS duinative_native_v1
  RUNTIME DESTINATION .
  LIBRARY DESTINATION .
  ARCHIVE DESTINATION .
)
