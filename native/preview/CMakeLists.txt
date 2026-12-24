cmake_minimum_required(VERSION 3.24)
project(DoomToolsPreview LANGUAGES C CXX RC)
if(NOT WIN32 OR NOT MINGW OR NOT CMAKE_SIZEOF_VOID_P MATCHES "^(4|8)$")
    message(FATAL_ERROR "PreviewEngine requires a Windows x86 or x64 MinGW tools host")
endif()
set(CMAKE_C_STANDARD 11)
set(DOOM_RECOMP_ROOT "" CACHE PATH "Local checkout with generated dispatch sources")
set(DOOM_GENERATED_DIR "${DOOM_RECOMP_ROOT}/generated" CACHE PATH "Local dispatch sources")
set(SNESRECOMP_ROOT "${DOOM_RECOMP_ROOT}/snesrecomp" CACHE PATH "Local runner checkout")
set(game "${DOOM_RECOMP_ROOT}/src")
set(runner "${SNESRECOMP_ROOT}/runner/src")
foreach(input "${game}/preview_engine_gate.c" "${game}/doom_cpu_core.c"
        "${game}/doom_editor_patch.c" "${runner}/desktop/tools_demo_capture.h")
    if(NOT EXISTS "${input}")
        message(FATAL_ERROR "Missing PreviewEngine source ${input}")
    endif()
endforeach()

# Keep the SDL controller, keyboard, mouse, audio and desktop video backends.
# No launcher UI, mod catalog, network lobby, shader compilation via Vulkan,
# cameras, extra GPU backends or developer trace servers are needed here.
foreach(option SNESRECOMP_ENABLE_MODS SNESRECOMP_ENABLE_TRACE SNES_COSIM
        SNESRECOMP_ENABLE_FRAME_FINGERPRINTS SNESRECOMP_ENABLE_PPU_DMA_HISTORY
        SNESRECOMP_ENABLE_DISPATCH_HISTORY SNESRECOMP_ENABLE_FUNC_SNAPSHOT
        SDL_CAMERA SDL_SENSOR SDL_RENDER_D3D12 SDL_RENDER_GPU SDL_GPU
        SDL_RENDER_VULKAN SDL_VULKAN SDL_OPENVR SDL_OPENGLES SDL_DISKAUDIO)
    set(${option} OFF CACHE BOOL "" FORCE)
endforeach()
set(SDL_LEAN_AND_MEAN ON CACHE BOOL "" FORCE)
set(SNESRECOMP_STATIC_RUNTIME ON CACHE BOOL "" FORCE)
include("${SNESRECOMP_ROOT}/runner/runner.cmake")
set(core ${SNESRECOMP_RUNNER_SOURCES})
include(preview_ppu.cmake)
# Use the same combined 65816, cartridge and GSU unit as the optimized game.
list(REMOVE_ITEM core
    ${runner}/snes/interp816.c ${runner}/snes/interp_bridge.c
    ${runner}/cpu_state.c ${runner}/snes/cart.c ${runner}/snes/superfx.c)
get_source_file_property(cpu_defs ${runner}/cpu_state.c COMPILE_DEFINITIONS)
set_property(SOURCE ${game}/doom_cpu_core.c APPEND PROPERTY
    COMPILE_DEFINITIONS ${cpu_defs} SUPERFX_RECORD_HISTORY=0)
add_executable(PreviewEngine WIN32
    preview_main.c ${core} ${game}/doom_cpu_core.c
    ${game}/host_contract.c ${game}/gen_stubs.c
    ${game}/doom_editor.c ${game}/doom_editor_patch.c
    ${game}/doom_native_mouse.c ${game}/preview_engine_gate.c)
target_compile_definitions(PreviewEngine PRIVATE DOOM_SNESED_TEST=1 DOOM_TOOLS_PREVIEW=1
    SNESRECOMP_PPU_TILE_SPAN=1 SNESRECOMP_PPU_EMPTY_SPRITE_ROWS=1
    SNESRECOMP_PPU_FIXED_PALETTE_CACHE=1 SNES_GAME_TITLE="PreviewEngine")
target_include_directories(PreviewEngine PRIVATE ${SNESRECOMP_RUNNER_INCLUDE_DIRS}
    ${runner}/desktop ${game} ${DOOM_RECOMP_ROOT}/recomp)
target_link_libraries(PreviewEngine PRIVATE ${SNESRECOMP_RUNNER_LIBRARIES} user32)
snesrecomp_rom_identity(PreviewEngine "${DOOM_RECOMP_ROOT}/rom_identity.txt")
snesrecomp_target_generated_code(PreviewEngine "${DOOM_GENERATED_DIR}")
snesrecomp_target_sdl(PreviewEngine)
snesrecomp_target_desktop_host(PreviewEngine)
# Use the tools' recorder with the integrated host hook. Some matching game
# checkouts still cap the map index at the count of playable retail maps (22).
# Only the preview target should change when a mod occupies a later slot.
set_property(SOURCE "${runner}/desktop/host_main.c" APPEND PROPERTY COMPILE_OPTIONS
    -include "${CMAKE_CURRENT_SOURCE_DIR}/tools_demo_record.h")
target_compile_options(PreviewEngine PRIVATE -Os -ffunction-sections)
target_link_options(PreviewEngine PRIVATE -Wl,--gc-sections -s -static-libgcc)
if(TARGET SDL3-static)
    target_compile_options(SDL3-static PRIVATE -Os -ffunction-sections)
endif()
set(hot ${game}/doom_cpu_core.c ${runner}/snes/snes.c ${runner}/snes/dma.c
    ${runner}/snes/apu.c ${runner}/snes/dsp.c ${runner}/snes/spc.c ${preview_ppu})
set_property(SOURCE ${hot} APPEND PROPERTY COMPILE_OPTIONS -O2)
# Profile only the hot C sources. The default does not require training
# data or instrumentation. Profile files stay in the local build tree.
set(PREVIEW_PROFILE "OFF" CACHE STRING "OFF, GENERATE or USE")
set_property(CACHE PREVIEW_PROFILE PROPERTY STRINGS OFF GENERATE USE)
set(PREVIEW_PROFILE_DIR "${CMAKE_BINARY_DIR}/counts" CACHE PATH "Local MinGW profiling output. Keep this path short on Windows.")
set(counts "${PREVIEW_PROFILE_DIR}")
if(PREVIEW_PROFILE STREQUAL "GENERATE")
    set_property(SOURCE ${hot} APPEND PROPERTY COMPILE_OPTIONS
        "-fprofile-generate=${counts}" -fprofile-update=atomic)
    target_link_options(PreviewEngine PRIVATE "-fprofile-generate=${counts}")
elseif(PREVIEW_PROFILE STREQUAL "USE")
    set_property(SOURCE ${hot} APPEND PROPERTY COMPILE_OPTIONS
        "-fprofile-use=${counts}" -fprofile-correction -Werror=missing-profile)
elseif(NOT PREVIEW_PROFILE STREQUAL "OFF")
    message(FATAL_ERROR "Unknown PREVIEW_PROFILE")
endif()
