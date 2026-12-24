# DoomSNESTools V1.0 release build

The Windows build host prepares five local archives. The commands have no publishing step. Keep the work directories outside the distribution folder. Always start with fresh input, work, stage and output directories. `package_v1.py` is also usable by itself with an existing set of compiled inputs.

## Prerequisites

* Use Python 3.10 or later, the .NET Framework 4.8 C# compiler, a Windows SDK, MSVC with the x64 and x86 targets, CMake 3.24 or later and Ninja.
* The 32-bit Windows toolchain is an LLVM-MinGW MSVCRT distribution with the i686 compiler, windres and Clang C++. Supply its root as `--llvm`. The release used the 20261215 build.
* Supply a working Windows x64 native build as `--win64-native`. The build reuses the audio DLLs, node builder and private PreviewEngine from it. Both applications and the Aero helper are rebuilt. See the ordinary Windows build scripts in the repository.
* Provide the matching game and runner source checkout, including generated dispatch files, as `--recomp`. The preview uses the same restricted source list as the Windows preview. The scripts do not need a game ROM or user project.
* Use Zig 0.14.1 as the cross compiler. Supply the directory containing `zig.exe`, `LICENSE` and `lib`. Supply rcodesign 0.29.0 as `--signer`.
* Use the Mono 4.5 reference assembly directory, including WinForms, System.Drawing, System.Web.Extensions and the compression assemblies, for `--mono-refs`. V1.0 was built with the Debian 12 Mono 6.8 assemblies.
* Use SDL 3.4.10 sources as `--sdl`. Pass the **binary** from the universal macOS SDL3 framework (Versions/A/SDL3) as `--mac-sdl`. The packager puts a single matching architecture in each application, fixes the load paths and signs each application locally.
* For Linux provide an x86-64 glibc-compatible shared SDL3 with SONAME `libSDL3.so.0` and matching headers. Use X11, software rendering, ALSA and joystick support. The V1.0 library uses dynamic X11 and ALSA, with optional dummy video and audio drivers for testing. The compiler targets glibc 2.28. Supply a Linux include directory with the X11 and OpenGL headers as `--linux-include`.
* Generate the two ICO files with the normal icon routine from the editor build. The optional switch below only creates the icons. Reusing the corresponding V1.0 ICO files is also supported.

## Local build

Run from the repository root in an environment configured for your build tools. Replace the sample path arguments with your own dependencies.

```powershell
.\editor\build_editor.ps1 -IconsOnly -OutputDirectory .\work-v1\icons

python -B scripts/release/build_inputs.py `
  --inputs work-v1/inputs --work work-v1/compiler --icons work-v1/icons `
  --win64-native build --mono-refs deps/mono/4.5 --llvm deps/llvm-mingw `
  --zig deps/zig --sdl deps/SDL --recomp ../DoomSNESRecomp `
  --linux-include deps/linux/usr/include --linux-sdl deps/linux/libSDL3.so.0 `
  --mac-sdl deps/SDL3.framework/Versions/A/SDL3 --jobs 3

python -B scripts/package_v1.py `
  --inputs work-v1/inputs --stage work-v1/stage --out work-v1/releases `
  --icons work-v1/icons --sdl deps/SDL --llvm deps/llvm-mingw `
  --zig deps/zig --signer deps/rcodesign.exe
```

The input builder uses a separate CMake cache for each Windows helper. It uses the generated node builder and PreviewEngine compile databases as source lists for the portable targets. The native hosts load the installed Mono runtime. Managed assemblies are architecture-neutral on Linux and macOS. Their `.exe` extension is intentional.

The packager reads a fixed file list from `win64`, `win32`, `managed`, `linux`, `arm64` and `intel`. Per-platform manuals are generated from the Markdown source. Each package includes a file manifest, a start guide and licenses. No Word manual, optional source archive or external test input is shipped. The output folder also contains SHA-256 checksums for the five archives.

## Release checks

1. Extract each archive into a new directory. Check its hash and the internal `SHA256SUMS.txt`. On Linux, run `sha256sum -c SHA256SUMS.txt`. On macOS, use `shasum -a 256 -c SHA256SUMS.txt`.
2. Follow the platform's START-HERE instructions. Launch both programs. Try the theme picker and switch repeatedly between Classic green, Light, Dark and Windows Media Player Visualizer. The portable builds animate the banner. Windows supports the full-window effect.
3. Convert a locally supplied single-map PWAD and a multi-map campaign with both storage sizes. Reopen the results in the editor. Check CLI report generation, export and node building. Verify that the program folder remains unchanged on macOS and Linux.
4. Test sample playback, SPC stop/restart, music export and an editor preview. The optional test harness in `tests/portable_release_check.cs` uses a private test entry point. Keep test executables and fixtures outside the distribution. Test the live audio device separately when using a dummy device for CI.
5. The packager verifies the CPU fields, CLR flags, code pages and macOS bundle seals. Test the macOS apps on the target Intel and Apple Silicon versions of macOS. Check each extracted app with `codesign --verify --deep --strict --verbose=2` and test launch from Finder. Local ad hoc signatures convey no Developer ID. For public Apple-trusted distribution, use a Developer ID signing and notarization workflow, then regenerate the file and archive checksums.

Keep the matching source and license notices available alongside any public release. The compiled preview remains restricted to starts from DoomSNESconv or DoomSNESed.
