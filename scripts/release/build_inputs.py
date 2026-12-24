"""Build the binary inputs consumed by ../package_v1.py on a Windows host.

The build never downloads, installs, deletes or publishes files. Use fresh
directories for both --work and --inputs. See BUILD.md for prerequisites.
"""
import argparse
from concurrent.futures import ThreadPoolExecutor
import json
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess

ROOT = Path(__file__).resolve().parents[2]
EDITOR = ROOT / "editor/DoomSNESed"
NATIVE = ROOT / "native"
PORT = NATIVE / "portable"
TARGETS = {"linux": "x86_64-linux-gnu.2.28", "arm64": "aarch64-macos.11.0", "intel": "x86_64-macos.11.0"}
APPS = ("DoomSNESconv", "DoomSNESed")
RESOURCES = {
    "sculpt-code.bin": "SculptCode",
    "sculpt-art.bin": "SculptArt",
    "sculpt-relocations.json": "SculptRelocations",
    "movement-scene.json": "MovementScene",
    "about-music.wav.gz": "AboutMusic",
}
MONO = ("mscorlib System System.Core System.Xml System.Drawing System.Windows.Forms "
        "System.Web.Extensions System.Web System.Configuration System.Data System.Xml.Linq "
        "System.Numerics System.Runtime.Serialization System.IO.Compression "
        "System.IO.Compression.FileSystem Accessibility").split()


def call(cmd, cwd):
    subprocess.run([str(s) for s in cmd], cwd=cwd, check=True)


def managed(settings, destination, platform):
    compiler = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    src = sorted(EDITOR.glob("*.cs")) + sorted((EDITOR / "Geometry").glob("*.cs"))
    destination.mkdir(parents=True, exist_ok=True)
    for app in APPS:
        ico = settings.icons / (app + ".ico")
        args = ["/nologo", "/optimize+", "/target:winexe", "/platform:" + platform,
                f'/out:"{destination / app}.exe"', f'/win32icon:"{ico}"']
        for filename, key in RESOURCES.items():
            args.append(f'/resource:"{EDITOR / "assets" / filename}",DoomSNESTools.{key}')
        if app == "DoomSNESconv":
            args += ["/main:DoomSNESed.ConverterProgram", "/define:DOOM_CONVERTER",
                     f'/resource:"{ico}",DoomSNESconv.Icon.ico',
                     f'/resource:"{ROOT / "Logo3.png"}",DoomSNESconv.Logo.png']
        else:
            args.append("/main:DoomSNESed.Program")
        cmd = [compiler]
        if platform == "anycpu":
            cmd.append("/noconfig")
            args += ["/define:TOOLS_UNIX", "/nostdlib+",
                     f'/resource:"{settings.icons / "DoomSNESed.ico"}",DoomSNESed.Icon.ico']
            args += [f'/r:"{settings.mono_refs / name}.dll"' for name in MONO]
        else:
            args += ["/r:System.Web.Extensions.dll", "/r:System.Drawing.dll", "/r:System.Windows.Forms.dll"]
        rsp = settings.work / (app + "-" + platform + ".rsp")
        args += [f'"{p}"' for p in src]
        rsp.write_text("\n".join(args) + "\n", encoding="utf-8-sig")
        call(cmd + ["@" + str(rsp)], destination)


def build_windows(settings):
    x86, x64 = settings.inputs / "win32", settings.inputs / "win64"
    for folder, arch in [(x64, "x64"), (x86, "x86")]:
        managed(settings, folder, arch)
        call([ROOT / "scripts/build_aero.cmd", folder, settings.work / ("aero-" + arch), arch], settings.work)
    # Reuse the separately built x64 native helpers. The packaging step
    # verifies machine types and rejects unexpected build paths.
    for rel in ("DoomSNESAudio.dll", "DoomSNESMp3.dll", "tools/zdbsp.exe",
                "preview-runtime/PreviewEngine.exe", "preview-runtime/DoomSNESAudio.dll"):
        (x64 / rel).parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(settings.win64_native / rel, x64 / rel)
    opt = ["cmake", "-G", "Ninja", "-DCMAKE_BUILD_TYPE=Release", "-DCMAKE_EXPORT_COMPILE_COMMANDS=ON",
           "-DCMAKE_C_COMPILER=i686-w64-mingw32-clang", "-DCMAKE_CXX_COMPILER=i686-w64-mingw32-clang++",
           "-DCMAKE_RC_COMPILER=i686-w64-mingw32-windres", "-DCMAKE_C_FLAGS=-Wno-error=implicit-function-declaration",
           "-DCMAKE_EXE_LINKER_FLAGS=-static -Wl,--large-address-aware -s", "-DCMAKE_SHARED_LINKER_FLAGS=-static -s"]

    def cmake(src, dest, flags, target=None):
        call(opt + ["-S", src, "-B", dest] + flags, settings.work)
        call(["cmake", "--build", dest, "--parallel", settings.jobs] + (["--target", target] if target else []), settings.work)

    cmake(ROOT, settings.work / "audio", ["-DCMAKE_RUNTIME_OUTPUT_DIRECTORY=" + x86.as_posix()])
    cmake(NATIVE / "third_party/zdbsp", settings.work / "nodes",
          ["-DCMAKE_POLICY_VERSION_MINIMUM=3.5", "-DCMAKE_DISABLE_FIND_PACKAGE_ZLIB=TRUE", "-DSSE=OFF",
           "-DBACKPATCH=OFF", "-DCMAKE_C_FLAGS=-std=gnu99", "-DCMAKE_CXX_FLAGS=-DNO_MAP_VIEWER -std=c++11",
           "-DCMAKE_RUNTIME_OUTPUT_DIRECTORY=" + (x86 / "tools").as_posix()], "zdbsp")
    cmake(NATIVE / "preview", settings.work / "preview",
          ["-DDOOM_RECOMP_ROOT=" + settings.recomp.as_posix(),
           "-DSNESRECOMP_SDL3_SOURCE_DIR=" + settings.sdl.as_posix()], "PreviewEngine")
    (x86 / "preview-runtime").mkdir(exist_ok=True)
    shutil.copyfile(settings.work / "preview/PreviewEngine.exe", x86 / "preview-runtime/PreviewEngine.exe")
    shutil.copyfile(x86 / "DoomSNESAudio.dll", x86 / "preview-runtime/DoomSNESAudio.dll")


def thin_sdl(path, key, destination):
    data = path.read_bytes()
    marker, count = struct.unpack_from(">II", data)
    cpu = 0x0100000c if key == "arm64" else 0x01000007
    if marker != 0xcafebabe:
        raise ValueError("Expected the universal SDL3 framework executable")
    for i in range(count):
        kind, _, offset, size, _ = struct.unpack_from(">5I", data, 8 + 20*i)
        if kind == cpu:
            destination.parent.mkdir(exist_ok=True, parents=True)
            destination.write_bytes(data[offset:offset+size])
            return
    raise ValueError("No matching SDL3 architecture for " + key)


def cross(settings, key):
    """Use the Windows compile databases as source lists, never as commands."""
    dest = settings.inputs / key
    work = settings.work / key
    dest.mkdir()
    work.mkdir()
    linux = key == "linux"
    ext = "so" if linux else "dylib"
    if linux:
        sdl = dest / "libSDL3.so.0"
        shutil.copyfile(settings.linux_sdl, sdl)
    else:
        framework = dest / "SDL3.framework/Versions/A/SDL3"
        thin_sdl(settings.mac_sdl, key, framework)
        sdl = work / "libSDL3.dylib"
        shutil.copyfile(framework, sdl)

    def compiler(cxx):
        return [settings.zig / "zig.exe", "c++" if cxx else "cc", "-target", TARGETS[key],
                "-fno-sanitize=all", "-DNDEBUG"]

    def link(rel, sources, flags=(), shared=False, cpp=False):
        result = dest / rel
        result.parent.mkdir(parents=True, exist_ok=True)
        args = compiler(cpp) + ["-O2", "-ffunction-sections", "-fdata-sections", "-s"]
        if linux:
            args += ["-Wl,--gc-sections"]
        if key == "intel":
            args += ["-Wl,-headerpad,0x1000"]
        if shared:
            args += ["-shared", "-fPIC"]
            if not linux:
                args += ["-Wl,-install_name,@rpath/" + result.name]
        call(args + list(sources) + list(flags) + ["-o", result], work)

    for app in APPS:
        link(app, [PORT / "tool_main.c"], [f'-DTOOL_NAME="{app}"'] + (["-ldl"] if linux else []))
    src = NATIVE / "src"
    sound = [src / "doom_audio_preview.c"] + [src / "snes" / (f + ".c") for f in
                                             ("apu", "spc", "dsp", "dsp_shadow", "audio_shadow")]
    link("libDoomSNESAudio." + ext, sound, ["-std=gnu11", "-I" + str(src), "-lm"], shared=True)
    media = [sdl, "-lm", "-ldl", "-pthread"]
    libpath = "$ORIGIN" if linux else "@loader_path"
    link("libDoomSNESMedia." + ext, [PORT / "media.c"],
         ["-std=gnu11", "-I" + str(settings.sdl / "include"), "-Wl,-rpath," + libpath] + media, shared=True)

    def database(folder):
        raw = (settings.work / folder / "compile_commands.json").read_text(encoding="utf-8-sig")
        return [entry for entry in json.loads(raw) if Path(entry["file"]).suffix in (".c", ".cpp")]

    def compile_one(job):
        i, (f, flags) = job
        obj = work / (str(i) + "-" + f.name + ".o")
        call(compiler(f.suffix == ".cpp") + ["-Wno-date-time"] + flags + ["-c", f, "-o", obj], work)
        return obj

    zjobs = []
    for entry in database("nodes"):
        source = Path(entry["file"])
        flags = ["-std=c++11" if source.suffix == ".cpp" else "-std=gnu99", "-O2", "-include", "stdio.h",
                 "-DDOOMTOOLS_PORTABLE_ENDIAN", "-DDISABLE_SSE", "-DNO_MAP_VIEWER", "-Dstricmp=strcasecmp",
                 "-Dstrnicmp=strncasecmp", "-I" + str(NATIVE / "third_party/zdbsp/zlib")]
        zjobs.append((source, flags))
    pjobs = []
    for entry in database("preview"):
        cmd = entry["command"]
        if "PreviewEngine.dir" not in cmd:
            continue
        source = Path(entry["file"])
        if source.name == "preview_engine_gate.c":
            source = PORT / "preview_gate.c"
        # CMake may quote include paths containing spaces or quote the whole
        # switch. Retain only flags meaningful for the Unix compilation.
        tokens = re.findall(r'(?:[^\s"]|"[^"]*")+', cmd.replace('\\"', '\x01'))
        parts = [s.replace('"', '').replace('\x01', '"') for s in tokens]
        flags = [s for s in parts if s.startswith(("-D", "-I", "-O", "-std="))]
        flags += ["-ffunction-sections", "-fdata-sections"]
        if "-include" in parts:
            flags += ["-include", parts[parts.index("-include") + 1]]
        if linux:
            flags += ["-I" + str(settings.linux_include), "-D_GNU_SOURCE=1"]
        if source.name == "preview_main.c":
            flags += ["-I" + str(PORT)]
        pjobs.append((source, flags))
    if not zjobs or not any(p.name == "preview_gate.c" for p, _ in pjobs):
        raise ValueError("Missing portable build inputs")
    with ThreadPoolExecutor(settings.jobs) as pool:
        link("tools/zdbsp", pool.map(compile_one, enumerate(zjobs)), cpp=True)
        extra = ["-Wl,-rpath,$ORIGIN/..", "-lrt"] if linux else ["-Wl,-rpath,@loader_path/../../Frameworks"]
        link("preview-runtime/PreviewEngine", pool.map(compile_one, enumerate(pjobs, len(zjobs))), media + extra)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("work", "inputs", "icons", "llvm", "zig", "mono-refs", "win64-native",
                 "sdl", "recomp", "linux-include", "linux-sdl", "mac-sdl"):
        parser.add_argument("--" + name, required=True, type=lambda s: Path(s).resolve())
    parser.add_argument("--jobs", default=3, type=int)
    args = parser.parse_args()
    args.work.mkdir(exist_ok=False, parents=True)
    args.inputs.mkdir(exist_ok=False, parents=True)
    os.environ["PATH"] = str(args.llvm / "bin") + os.pathsep + os.environ["PATH"]
    os.environ.setdefault("ZIG_GLOBAL_CACHE_DIR", str(args.work / "zig-cache"))
    os.environ.setdefault("ZIG_LOCAL_CACHE_DIR", str(args.work / "zig-local"))
    managed(args, args.inputs / "managed", "anycpu")
    build_windows(args)
    for key in TARGETS:
        cross(args, key)


if __name__ == "__main__":
    main()
