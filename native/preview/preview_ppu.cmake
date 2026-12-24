# The optimized runner used the Mode 1 background priorities in Mode 3.
# Use the order in ppu_legacy.c for the 8bpp view. In front-to-back order
# this is OBJ3, BG1H, OBJ2, BG2H, OBJ1, BG1L, OBJ0, BG2L. Reusing the
# Mode 1 values darkens the weapon by blending the floor over its pixels.
# Generate a private translation unit so the shared checkout is unchanged.
set(ppu_source "${runner}/snes/ppu.c")
set_property(DIRECTORY APPEND PROPERTY CMAKE_CONFIGURE_DEPENDS "${ppu_source}")
file(READ "${ppu_source}" ppu)
string(FIND "${ppu}" "PpuDrawBackground_8bpp(ppu, y, sub, 0," first)
string(FIND "${ppu}" "PpuFinishBackgroundOverlay(ppu, y, sub, 1, layerbuf);" last REVERSE)
if(first LESS 0 OR last LESS_EQUAL first)
    message(FATAL_ERROR "Check the updated runner's Mode 3 layout before applying the preview priority fix")
endif()
math(EXPR count "${last} - ${first}")
string(SUBSTRING "${ppu}" ${first} ${count} old)
if(old MATCHES "0xc000, 0x8000" AND old MATCHES "0xb100, 0x7100" AND count LESS 550)
    string(REPLACE "0xc000, 0x8000" "0xc000, 0x4000" fixed "${old}")
    string(REPLACE "0xb100, 0x7100" "0x8100, 0x1100" fixed "${fixed}")
    string(REPLACE "${old}" "${fixed}" ppu "${ppu}")
elseif(NOT old MATCHES "0xc000, 0x4000" OR NOT old MATCHES "0x8100, 0x1100")
    message(FATAL_ERROR "Review the new runner's background priorities before rebuilding PreviewEngine")
endif()
set(preview_ppu "${CMAKE_CURRENT_BINARY_DIR}/preview_ppu.c")
file(CONFIGURE OUTPUT "${preview_ppu}" CONTENT "${ppu}" @ONLY)
set_property(SOURCE "${preview_ppu}" PROPERTY INCLUDE_DIRECTORIES "${runner}/snes")
list(REMOVE_ITEM core "${ppu_source}")
list(APPEND core "${preview_ppu}")
