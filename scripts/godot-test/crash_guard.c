/* Test processes exit on fatal signals instead of invoking macOS crash reporting. */
#include <fcntl.h>
#include <signal.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>

static unsigned char alternate_stack[65536];

static void fatal_signal(int number) {
    char message[] = "AI-front Godot test guard: fatal signal 00; exiting without crash report\n";
    const size_t digit = sizeof("AI-front Godot test guard: fatal signal ") - 1;
    message[digit] = (char)('0' + (number / 10) % 10);
    message[digit + 1] = (char)('0' + number % 10);
    (void)write(STDERR_FILENO, message, sizeof(message) - 1);
    _exit(128 + number);
}

__attribute__((constructor)) static void install_guard(void) {
    const char *marker = getenv("AIFRONT_GODOT_GUARD_MARKER");
    if (!marker || !*marker) _exit(125);
    stack_t stack = { .ss_sp = alternate_stack, .ss_size = sizeof(alternate_stack), .ss_flags = 0 };
    if (sigaltstack(&stack, NULL) != 0) _exit(125);
    struct sigaction action;
    memset(&action, 0, sizeof(action));
    sigemptyset(&action.sa_mask);
    action.sa_handler = fatal_signal;
    action.sa_flags = SA_ONSTACK;
    const int signals[] = { SIGABRT, SIGBUS, SIGFPE, SIGILL, SIGSEGV, SIGTRAP };
    for (size_t i = 0; i < sizeof(signals) / sizeof(signals[0]); ++i)
        if (sigaction(signals[i], &action, NULL) != 0) _exit(125);
    int file = open(marker, O_WRONLY | O_CREAT | O_APPEND, 0600);
    if (file < 0) _exit(125);
    char ready[96];
    int length = snprintf(ready, sizeof(ready), "AIFRONT_GODOT_GUARD_READY pid=%ld\n", (long)getpid());
    if (length <= 0 || (size_t)length >= sizeof(ready) || write(file, ready, (size_t)length) != length) _exit(125);
    close(file);
}
