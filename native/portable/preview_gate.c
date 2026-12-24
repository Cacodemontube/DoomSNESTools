/* Like the Windows tools host, accept the tool in this installation only.
 * A launch guard for ordinary use, not a security or licensing mechanism. */
#include <limits.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>
#ifdef __APPLE__
#include <libproc.h>
#endif

static int image(pid_t pid, char *out) {
#ifdef __APPLE__
    char name[PROC_PIDPATHINFO_MAXSIZE];
    if (proc_pidpath(pid, name, sizeof(name)) <= 0) return 0;
    return realpath(name, out) != NULL;
#else
    char link[64];
    snprintf(link, sizeof link, "/proc/%ld/exe", (long)pid);
    return realpath(link, out) != NULL;
#endif
}

int PreviewEngineAuthorize(int argc, char **argv) {
    char self[PATH_MAX], caller[PATH_MAX], file[PATH_MAX], expected[PATH_MAX];
    int check = 0;
    for (int i=1; i<argc; ++i) if (!strcmp(argv[i], "--preview-launch-check")) check = 1;
    pid_t parent = getppid();
    if (parent > 1 && image(getpid(), self) && image(parent, caller)) {
        char *slash = strrchr(self, '/');
        if (slash) {
            *slash = 0;
            slash = strrchr(self, '/');
            if (slash && !strcmp(slash+1, "preview-runtime")) {
                *slash = 0;
                const char *tools[] = {"DoomSNESconv","DoomSNESed"};
#ifdef __APPLE__
                const char *rel = "../MacOS";
#else
                const char *rel = "..";
#endif
                for (unsigned i=0; i<2; ++i) {
                    if (snprintf(file,sizeof file,"%s/%s/%s",self,rel,tools[i]) >= (int)sizeof file) continue;
                    if (realpath(file,expected) && !strcmp(expected,caller)) return check ? 0 : -1;
                }
            }
        }
    }
    if (!check) fputs("Use Play preview in DoomSNESconv or DoomSNESed.\n",stderr);
    return 2;
}
