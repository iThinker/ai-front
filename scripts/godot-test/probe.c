#include <signal.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/stat.h>

int main(int argc, char **argv) {
    const char *marker = getenv("AIFRONT_GODOT_GUARD_MARKER");
    struct stat info;
    struct sigaction action;
    if (!marker || stat(marker, &info) != 0 || info.st_size == 0 ||
        sigaction(SIGABRT, NULL, &action) != 0 || action.sa_handler == SIG_DFL || action.sa_handler == SIG_IGN) {
        fprintf(stderr, "Guard probe refused: no installed guard handshake.\n");
        return 125;
    }
    for (int i = 1; i < argc; ++i) {
        if (strcmp(argv[i], "--version") == 0) { puts("Synthetic guard probe 1"); return 0; }
        if (strcmp(argv[i], "--exit-seven") == 0) { puts("Synthetic preserved stdout"); return 7; }
    }
    fprintf(stderr, "Synthetic probe observed installed guard and marker before raising SIGABRT.\n");
    raise(SIGABRT);
    return 126;
}
