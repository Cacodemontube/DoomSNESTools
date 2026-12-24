cmake_minimum_required(VERSION 3.16)
project(DoomSNESTools VERSION 1.0.0 LANGUAGES C)
set(CMAKE_C_STANDARD 11)
set(CMAKE_C_STANDARD_REQUIRED ON)
add_library(DoomSNESAudio SHARED
    native/src/doom_audio_preview.c
    native/src/snes/apu.c native/src/snes/spc.c native/src/snes/dsp.c
    native/src/snes/dsp_shadow.c native/src/snes/audio_shadow.c)
target_include_directories(DoomSNESAudio PRIVATE native/src)
set_target_properties(DoomSNESAudio PROPERTIES PREFIX "" OUTPUT_NAME "DoomSNESAudio")
if(WIN32)
    # Keep optional Windows media components out of the SPC renderer's imports.
    # Windows N can still preview/export WAV without the MP3 media feature pack.
    add_library(DoomSNESMp3 SHARED native/src/doom_audio_encode.c)
    set_target_properties(DoomSNESMp3 PROPERTIES PREFIX "" OUTPUT_NAME "DoomSNESMp3")
    target_link_libraries(DoomSNESMp3 PRIVATE mfplat mfreadwrite mfuuid ole32)
    if(MINGW)
        target_link_options(DoomSNESMp3 PRIVATE -static-libgcc)
    endif()
endif()
if(MINGW)
    target_link_options(DoomSNESAudio PRIVATE -static-libgcc)
elseif(UNIX)
    target_link_libraries(DoomSNESAudio PRIVATE m)
endif()
