#define _DARWIN_C_SOURCE
#include <errno.h>
#include <fcntl.h>
#include <signal.h>
#include <poll.h>
#include <spawn.h>
#include <stdlib.h>
#include <sys/wait.h>
#include <unistd.h>

#define AF_API __attribute__((visibility("default")))

static void close_pair(int pair[2]) {
    if (pair[0] >= 0) close(pair[0]);
    if (pair[1] >= 0) close(pair[1]);
}

AF_API int af_spawn(const char *executable, char *const argv[], char *const environment[],
                    const char *directory, int *input, int *output, int *error) {
    int in[2] = {-1, -1}, out[2] = {-1, -1}, err[2] = {-1, -1};
    int result = 0;
    if (pipe(in) || pipe(out) || pipe(err)) { result = errno; goto cleanup; }
    int *ends[] = {&in[0], &in[1], &out[0], &out[1], &err[0], &err[1]};
    for (int index = 0; index < 6; index++) {
        if (*ends[index] < 3) {
            int replacement = fcntl(*ends[index], F_DUPFD_CLOEXEC, 3);
            if (replacement < 0) { result = errno; goto cleanup; }
            close(*ends[index]); *ends[index] = replacement;
        }
        if (fcntl(*ends[index], F_SETFD, FD_CLOEXEC) < 0) { result = errno; goto cleanup; }
    }
    int descriptors[] = {in[0], in[1], out[0], out[1], err[0], err[1]};
    if (fcntl(in[1], F_SETNOSIGPIPE, 1) < 0 ||
        fcntl(in[1], F_SETFL, O_NONBLOCK) < 0 ||
        fcntl(out[0], F_SETFL, O_NONBLOCK) < 0 ||
        fcntl(err[0], F_SETFL, O_NONBLOCK) < 0) { result = errno; goto cleanup; }
    posix_spawn_file_actions_t actions;
    posix_spawnattr_t attributes;
    result = posix_spawn_file_actions_init(&actions);
    if (result) goto cleanup;
    result = posix_spawnattr_init(&attributes);
    if (result) { posix_spawn_file_actions_destroy(&actions); goto cleanup; }
    result = posix_spawn_file_actions_adddup2(&actions, in[0], STDIN_FILENO);
    if (!result) result = posix_spawn_file_actions_adddup2(&actions, out[1], STDOUT_FILENO);
    if (!result) result = posix_spawn_file_actions_adddup2(&actions, err[1], STDERR_FILENO);
    for (int index = 0; !result && index < 6; index++)
        result = posix_spawn_file_actions_addclose(&actions, descriptors[index]);
    if (!result && directory && directory[0]) result = posix_spawn_file_actions_addchdir_np(&actions, directory);
    if (!result) result = posix_spawnattr_setflags(&attributes, POSIX_SPAWN_SETPGROUP);
    if (!result) result = posix_spawnattr_setpgroup(&attributes, 0);
    pid_t pid = -1;
    if (!result) result = posix_spawn(&pid, executable, &actions, &attributes, argv, environment);
    posix_spawnattr_destroy(&attributes);
    posix_spawn_file_actions_destroy(&actions);
    if (!result) {
        close(in[0]); close(out[1]); close(err[1]);
        *input = in[1]; *output = out[0]; *error = err[0];
        return pid;
    }
cleanup:
    close_pair(in); close_pair(out); close_pair(err);
    return -result;
}

static int wait_pipe(int descriptor, short events) {
    struct pollfd state = {descriptor, events, 0};
    int result;
    do { result = poll(&state, 1, 50); } while (result < 0 && errno == EINTR);
    return result == 0 ? -EAGAIN : result < 0 ? -errno : 0;
}

AF_API int af_read(int descriptor, unsigned char *buffer, int offset, int count) {
    int ready = wait_pipe(descriptor, POLLIN);
    if (ready) return ready;
    ssize_t result = read(descriptor, buffer + offset, (size_t)count);
    return result < 0 ? -errno : (int)result;
}

AF_API int af_write(int descriptor, const unsigned char *buffer, int offset, int count) {
    int ready = wait_pipe(descriptor, POLLOUT);
    if (ready) return ready;
    ssize_t result = write(descriptor, buffer + offset, (size_t)count);
    return result < 0 ? -errno : (int)result;
}

AF_API int af_close(int descriptor) { return close(descriptor); }

AF_API int af_poll(int pid, int *exit_code) {
    int status;
    pid_t result;
    do { result = waitpid((pid_t)pid, &status, WNOHANG); } while (result < 0 && errno == EINTR);
    if (result < 0) return -errno;
    if (!result) return 0;
    *exit_code = WIFEXITED(status) ? WEXITSTATUS(status) : 128 + WTERMSIG(status);
    return 1;
}

AF_API int af_kill_group(int pid) {
    if (pid <= 1) return -EINVAL;
    if (kill(-(pid_t)pid, SIGKILL) == 0 || errno == ESRCH) return 0;
    return -errno;
}
