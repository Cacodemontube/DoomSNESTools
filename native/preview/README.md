# Compact PreviewEngine for DoomSNESTools

Use this folder's CMake target for the private Windows x64 runtime. Both tools
launch the same executable from `preview-runtime` for standard 2 MiB games.
Expanded 4 MiB games use the external Mesen shortcut. Demo capture continues
to use the private runtime for access to the controller polls. The original
`PreviewEngineAuthorize` parent and location checks run before ROM setup.
Keep the authorization code, ROM identity checks and patch validation intact.

## Build the runtime

Use a local DoomSNESRecomp checkout containing the tools-aware desktop host,
its SNESRecomp runner, the integrated demo recorder, ROM identity and generated
dispatch sources. Provide a matching SDL3 source directory, CMake 3.24 or newer,
Ninja and a MinGW-w64 x64 environment with gcc, g++ and windres on PATH. The
ordinary tools build does not require this separate developer checkout. The
profile ships no game ROM or generated game sources.

From the DoomSNESTools repository root, an example PowerShell build is

```powershell
$game = (Resolve-Path ..\DoomSNESRecomp).Path
$sdl = Join-Path $game 'build\_deps\sdl3-src'
cmake -S native/preview -B build-native/preview -G Ninja -DCMAKE_BUILD_TYPE=Release "-DDOOM_RECOMP_ROOT=$game" "-DSNESRECOMP_SDL3_SOURCE_DIR=$sdl" -DCMAKE_C_COMPILER=gcc -DCMAKE_CXX_COMPILER=g++ -DCMAKE_RC_COMPILER=windres
cmake --build build-native/preview --target PreviewEngine --parallel 4
```

The default build has no profiling instrumentation. To train locally, configure
with `-DPREVIEW_PROFILE=GENERATE` and a short, writable, dedicated directory in
`-DPREVIEW_PROFILE_DIR=...`. Run finite previews from a private test copy of
the tools with stock and edited cartridges. Exit normally. Reconfigure in the
same build directory with `-DPREVIEW_PROFILE=USE` and the same profile directory.
Build again. Missing profiles are errors. Never distribute a GENERATE build.
Keep MinGW's object and profile paths short enough for its Windows file APIs.

Test the executable with the tool pair and the original runtime libraries and
notices before updating a local installation. Leave user configuration and
saves alone. The older PROFILE and RECORDING-PROFILE files and their patches
describe earlier builds. The integrated checkout used for this target already
has the gate and recorder. Do not apply those older patches again.

## Scope and performance

- Use the shared combined 65C816, cartridge and Super FX core. Compile it,
  the timer, DMA, APU, DSP, SPC and PPU paths with `-O2`. Compile the remaining
  host and SDL with `-Os` and remove unused functions at link time.
- Use tile spans, empty sprite-row checks and a fixed palette cache. A private
  copy of the runner's PPU source restores the Mode 3 layer order from
  `ppu_legacy.c` so floors cannot darken the foreground weapon. Configuration
  fails if the relevant upstream code no longer matches the known layouts.
- Keep the desktop video and audio paths, keyboard, controller hotplug, mouse,
  ROM/tool patch bridge, recording and finite test scripts. Omit the full
  launcher, mod registry, multiplayer services, expensive traces and unused
  camera, sensor and GPU backends. The ROM controls world mirroring.
- The new snapshot marker is specific to this preview layout. Keep authoring
  projects and ROMs for long-term saves. Other preview revisions may have
  incompatible snapshots.

## Rechecking a release

`NATIVE-PROFILE.json` identifies the measured build, selected input hashes and
scripted results. A different compiler, CPU or checkout can produce different
numbers. The comparison measures CPU time and process memory at native game
timing. It does not measure cartridge frame rate.

Compile `tests/preview_native_runtime.cs` alongside the tools sources, using
`NativePreviewChecks` as the entry point in a private tool fixture. Keep the
normal preview-runtime subdirectory and pass the campaign or edited ROM, base
ROM, tools data directory, output directory and finite script. Optional
`audio`, `input` and `record` arguments enable stereo capture, a virtual
controller check and JOY recording. Dummy SDL video and audio keep this test
silent. Check direct-start rejection separately. A test host must never
replace a shipping editor or converter.

The CMake target pre-includes the tools' `tools_demo_record.h` for the
desktop host. It checks all 27 possible map indices, including E3M9 in slot
26. There are 22 playable maps in the unmodified ROM. The game checkout
remains unchanged. The tools validate the map against the campaign before
launch and check the returned map, byte count and controller poll total.

The recorder observes the native ConvertJOY continuation at WRAM $7E:291A.
It records controller poll counts, splits long holds at 65535, and limits
the DoomFX duration/button stream to 4096 bytes. Start, Select, death, level
changes, unsupported mouse input and the capacity limit end capture. A normal
exit writes a new recording and stop report when the tools explicitly request
one. Ordinary sessions leave recording off.
