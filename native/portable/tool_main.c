/* Native process host for the existing C# applications. Loading Mono here
 * keeps the preview's parent identity and application-directory guard intact.
 * No installer, external shell or helper daemon is run. */
#include <dlfcn.h>
#include <limits.h>
#include <stdatomic.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>
#ifdef __APPLE__
#include <mach-o/dyld.h>
#include <stdint.h>
#endif

#ifndef TOOL_NAME
#error TOOL_NAME must name an installed tool
#endif

static int fail(const char *text) {
    fprintf(stderr, "%s\n%s\n", TOOL_NAME, text);
#ifdef __APPLE__
    /* Finder launches without a terminal, so display dependency failures. */
    void *cf = dlopen("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation", RTLD_LAZY);
    if (cf) {
        void *(*string)(void *, const char *, unsigned) = dlsym(cf, "CFStringCreateWithCString");
        int (*alert)(double, unsigned long, void *, void *, void *, void *, void *, void *, void *, void *, unsigned long *) =
            dlsym(cf, "CFUserNotificationDisplayAlert");
        if (string && alert) {
            unsigned long response = 0;
            alert(0.0, 0, NULL, NULL, NULL, string(NULL, TOOL_NAME, 0x08000100),
                  string(NULL, text, 0x08000100), NULL, NULL, NULL, &response);
        }
    }
#else
    if (!isatty(2) && getenv("DISPLAY") && !access("/usr/bin/zenity", X_OK))
        execl("/usr/bin/zenity", "zenity", "--error", "--title", TOOL_NAME, "--text", text, (char *)NULL);
#endif
    return 1;
}

static int executable_dir(char *dir) {
    char name[PATH_MAX];
#ifdef __APPLE__
    uint32_t n = sizeof(name);
    if (_NSGetExecutablePath(name, &n)) return 0;
#else
    ssize_t n = readlink("/proc/self/exe", name, sizeof(name));
    if (n <= 0 || (size_t)n >= sizeof(name)) return 0;
    name[n] = 0;
#endif
    if (!realpath(name, dir)) return 0;
    char *slash = strrchr(dir, '/');
    if (!slash) return 0;
    *slash = 0;
    return 1;
}

typedef void (*Map)(void *, const char *, const char *, const char *, const char *);
static void map_lib(Map map, const char *dll, const char *dir, const char *name) {
    char lib[PATH_MAX];
    if (snprintf(lib, sizeof lib, "%s/%s", dir, name) < (int)sizeof lib)
        map(NULL, dll, NULL, lib, NULL);
}

/* Mono prepends its machine-wide DLL aliases during mono_main. Apply our
 * absolute paths once, after that step and before any managed entry point.
 * The MacPorts config otherwise redirects Xinerama to a Linux .so name. */
typedef struct {
    Map map;
    const char *dir;
    atomic_flag ready;
} Libraries;

static void on_assembly_load(void *assembly, void *context) {
    (void)assembly;
    Libraries *libraries = context;
    if (atomic_flag_test_and_set(&libraries->ready)) return;
    Map map = libraries->map;
    const char *dir = libraries->dir;
#ifdef __APPLE__
    const char *prefix = "/opt/local/lib";
    map_lib(map, "DoomSNESAudio.dll", dir, "../Frameworks/libDoomSNESAudio.dylib");
    map_lib(map, "DoomSNESMedia.dll", dir, "../Frameworks/libDoomSNESMedia.dylib");
    map_lib(map, "DoomSNESMp3.dll", dir, "../Frameworks/libDoomSNESMedia.dylib");
    map_lib(map, "winmm.dll", dir, "../Frameworks/libDoomSNESMedia.dylib");
    map_lib(map, "gdiplus", prefix, "libgdiplus.0.dylib");
    map_lib(map, "gdiplus.dll", prefix, "libgdiplus.0.dylib");
    map_lib(map, "libgdiplus", prefix, "libgdiplus.0.dylib");
    map_lib(map, "libX11", prefix, "libX11.6.dylib");
    map_lib(map, "libX11.so.6", prefix, "libX11.6.dylib");
    map_lib(map, "libXext", prefix, "libXext.6.dylib");
    map_lib(map, "libXinerama", prefix, "libXinerama.1.dylib");
    map_lib(map, "libXcursor", prefix, "libXcursor.1.dylib");
    map_lib(map, "libXrender", prefix, "libXrender.1.dylib");
#else
    map_lib(map, "DoomSNESAudio.dll", dir, "libexec/libDoomSNESAudio.so");
    map_lib(map, "DoomSNESMedia.dll", dir, "libexec/libDoomSNESMedia.so");
    map_lib(map, "DoomSNESMp3.dll", dir, "libexec/libDoomSNESMedia.so");
    map_lib(map, "winmm.dll", dir, "libexec/libDoomSNESMedia.so");
#endif
}

int main(int argc, char **argv) {
    char dir[PATH_MAX], entry[PATH_MAX];
    if (!executable_dir(dir)) return fail("Cannot locate the installation folder.");
#ifdef __APPLE__
    const char *vm = "/opt/local/lib/libmonosgen-2.0.dylib";
    const char *resources = "../Resources";
    const char *missing = "Install XQuartz, then install mono and libgdiplus +x11 with MacPorts. "
                          "Sign out and back in after installing XQuartz. See START-HERE.txt.";
    setenv("MONO_MWF_MAC_FORCE_X11", "1", 1);
    if (argc == 1 && (!getenv("DISPLAY") || !*getenv("DISPLAY"))) return fail(missing);
#else
    const char *vm = "libmonosgen-2.0.so.1";
    const char *resources = "libexec";
    const char *missing = "Install Mono with Windows Forms, libmonosgen-2.0 and libgdiplus. See START-HERE.txt.";
    if (argc == 1 && (!getenv("DISPLAY") || !*getenv("DISPLAY")))
        return fail("Open the tools in an X11 or XWayland desktop session.");
#endif
    if (snprintf(entry, sizeof entry, "%s/%s/%s.exe", dir, resources, TOOL_NAME) >= (int)sizeof entry ||
        access(entry, R_OK)) return fail("The application files are missing. Extract the complete package.");
    void *lib = dlopen(vm, RTLD_LAZY | RTLD_GLOBAL);
    if (!lib) { fprintf(stderr, "%s\n", dlerror()); return fail(missing); }
    int (*run)(int, char **) = dlsym(lib, "mono_main");
    void (*set_dirs)(const char *,const char *) = dlsym(lib, "mono_set_dirs");
    Map map = (Map)dlsym(lib, "mono_dllmap_insert");
    void (*on_load)(void (*)(void *,void *),void *) = dlsym(lib, "mono_install_assembly_load_hook");
    if (!run || !map || !set_dirs || !on_load) return fail(missing);
#ifdef __APPLE__
    set_dirs("/opt/local/lib", "/opt/local/etc");
#else
    set_dirs("/usr/lib", "/etc");
#endif
    Libraries libraries = {map, dir, ATOMIC_FLAG_INIT};
    on_load(on_assembly_load, &libraries);
    char **args = calloc((size_t)argc + 2, sizeof(char *));
    if (!args) return fail("Could not allocate startup arguments.");
    args[0] = argv[0]; args[1] = entry;
    int count = 2;
    for (int i = 1; i < argc; i++) {
#ifdef __APPLE__
        if (!strncmp(argv[i], "-psn_", 5)) continue;
#endif
        args[count++] = argv[i];
    }
    int result = run(count, args);
    free(args);
    return result;
}
