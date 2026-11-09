package dev.gamechat.cli;

import com.google.gson.*;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.nio.file.Path;
import java.util.*;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.TimeUnit;
import java.util.function.Consumer;

/** Experimental opt-in adapter; no provider permission or funding guarantee is implied. */
public final class ClaudeCode implements Controller.Session {
    private final String executable;
    private final Map<Long, Process> active = new ConcurrentHashMap<>();
    private final Set<Long> started = ConcurrentHashMap.newKeySet();
    private final Map<Long, java.util.concurrent.atomic.AtomicBoolean> requests = new ConcurrentHashMap<>();
    private static final List<String> ARGS = List.of("-p", "--output-format", "stream-json", "--verbose", "--include-partial-messages", "--restricted", "--safe-mode", "--tools", "", "--disallowedTools", "mcp__*", "--strict-mcp-config", "--mcp-config", "{\"mcpServers\":{}}", "--permission-prompts", "none", "--no-chrome", "--no-session-persistence");
    public ClaudeCode(String path, boolean optedIn) {
        if (!optedIn || !Path.of(path).isAbsolute()) throw new IllegalArgumentException("Explicit opt-in and absolute CLI path required.");
        executable = path;
    }
    public void prepare(long id) { if (requests.putIfAbsent(id, new java.util.concurrent.atomic.AtomicBoolean()) != null) throw new IllegalStateException("Duplicate request ID"); }
    public void cancel(long id) { var state = requests.get(id); if (state == null) return; state.set(true); Process p = active.get(id); if (p != null) kill(p); }
    public void send(long id, Controller.Request request, Consumer<Controller.Event> emit) {
        if (!started.add(id)) { emit.accept(new Controller.Event(id, "error", "Request already active.")); return; }
        var state = requests.computeIfAbsent(id, ignored -> new java.util.concurrent.atomic.AtomicBoolean());
        Process p = null;
        try {
            if (state.get()) throw new InterruptedException();
            if (request == null || request.message() == null || request.message().isBlank() || request.message().getBytes(StandardCharsets.UTF_8).length > 16384 || (request.context() != null && !request.context().isJsonObject() && !request.context().isJsonArray())) throw new IOException();
            if (request.context() != null && depth(request.context(), 1) > 8) throw new IOException();
            if ((request.context() == null ? 0 : request.context().toString().getBytes(StandardCharsets.UTF_8).length) + (request.guidance() == null ? 0 : request.guidance().getBytes(StandardCharsets.UTF_8).length) > 16384) throw new IOException();
            if (request.history().size() > 20 || request.history().stream().anyMatch(turn -> turn == null || turn.user() == null || turn.assistant() == null) || new Gson().toJson(request.history()).getBytes(StandardCharsets.UTF_8).length > 65536) throw new IOException();
            if (!supported(id)) throw new IOException();
            if (state.get()) throw new InterruptedException();
            var command = new ArrayList<String>(); command.add(executable); command.addAll(ARGS);
            var builder = new ProcessBuilder(command).directory(Path.of(System.getProperty("java.io.tmpdir")).toFile());
            var env = builder.environment(); env.keySet().removeIf(k -> !Set.of("PATH", "HOME", "USER", "LOGNAME", "TMPDIR", "TMP", "TEMP", "SYSTEMROOT", "WINDIR", "APPDATA", "LOCALAPPDATA", "USERPROFILE", "LANG", "LC_ALL").contains(k.toUpperCase(Locale.ROOT)));
            p = builder.start(); active.put(id, p); if (state.get()) throw new InterruptedException();
            Process running = p;
            Thread.ofVirtual().start(() -> { try { running.getErrorStream().transferTo(OutputStream.nullOutputStream()); } catch (IOException ignored) {} });
            var timer = ExecutorsHolder.TIMER.schedule(() -> { state.set(true); kill(running); }, 120, TimeUnit.SECONDS);
            try {
                var payload = new JsonObject(); payload.addProperty("message", request.message()); payload.addProperty("context_revision", request.revision());
                payload.add("context", request.context() == null ? JsonNull.INSTANCE : request.context()); payload.addProperty("guidance", request.guidance());
                if (!request.history().isEmpty()) payload.add("history", new Gson().toJsonTree(request.history()));
                try (var stdin = p.getOutputStream()) { stdin.write(payload.toString().getBytes(StandardCharsets.UTF_8)); }
                boolean success = false; int emitted = 0; String finalText = "";
                try (var reader = new BufferedReader(new InputStreamReader(p.getInputStream(), StandardCharsets.UTF_8))) {
                    String line; while ((line = boundedLine(reader)) != null) {
                        var root = JsonParser.parseString(line).getAsJsonObject(); String type = get(root, "type");
                        if (type.equals("stream_event") && root.has("event")) {
                            var event = root.getAsJsonObject("event");
                            if (event.has("content_block") && get(event.getAsJsonObject("content_block"), "type").equals("tool_use")) throw new IOException();
                            if (event.has("delta")) { var delta = event.getAsJsonObject("delta"); if (get(delta, "type").equals("text_delta")) { String text = get(delta, "text"); emitted += text.getBytes(StandardCharsets.UTF_8).length; if (emitted > 65536) throw new IOException(); if (!state.get()) emit.accept(new Controller.Event(id, "delta", text)); } }
                        }
                        if (type.equals("assistant") && root.has("message")) { var message = root.getAsJsonObject("message"); if (message.has("content")) for (var block : message.getAsJsonArray("content")) if (get(block.getAsJsonObject(), "type").equals("tool_use")) throw new IOException(); }
                        if (type.equals("result")) { if (!get(root, "subtype").equals("success") || (root.has("is_error") && root.get("is_error").getAsBoolean())) throw new IOException(); success = true; finalText = emitted == 0 ? get(root, "result") : ""; if (finalText.getBytes(StandardCharsets.UTF_8).length > 65536) throw new IOException(); }
                    }
                }
                if (!p.waitFor(120, TimeUnit.SECONDS) || p.exitValue() != 0 || !success) throw new IOException();
                if (!state.get()) emit.accept(new Controller.Event(id, "completed", finalText));
            } finally { timer.cancel(false); }
        } catch (Exception e) { emit.accept(new Controller.Event(id, state.get() ? "cancelled" : "error", state.get() ? "" : "CLI request failed.")); }
        finally { if (p != null) kill(p); active.remove(id); requests.remove(id, state); started.remove(id); }
    }
    public boolean supported() { return supported(null); }
    private boolean supported(Long id) {
        try {
            String version = inspect("--version", 1024, id);
            var matcher = java.util.regex.Pattern.compile("^(\\d+)\\.(\\d+)\\.(\\d+)").matcher(version);
            if (!matcher.find()) return false;
            int major = Integer.parseInt(matcher.group(1)), minor = Integer.parseInt(matcher.group(2)), patch = Integer.parseInt(matcher.group(3));
            if (major < 2 || (major == 2 && (minor < 1 || (minor == 1 && patch < 259)))) return false;
            String help = inspect("--help", 262144, id);
            return List.of("--restricted", "--safe-mode", "--tools", "--disallowedTools", "--strict-mcp-config", "--mcp-config", "--permission-prompts", "--no-chrome", "--no-session-persistence", "--include-partial-messages").stream().allMatch(flag -> java.util.regex.Pattern.compile("(?<![A-Za-z0-9_-])" + java.util.regex.Pattern.quote(flag) + "(?![A-Za-z0-9_-])").matcher(help).find());
        } catch (Exception e) { return false; }
    }
    private String inspect(String argument, int limit, Long id) throws Exception {
        var builder = new ProcessBuilder(executable, argument).directory(Path.of(System.getProperty("java.io.tmpdir")).toFile());
        builder.environment().keySet().removeIf(k -> !Set.of("PATH", "HOME", "USER", "LOGNAME", "TMPDIR", "TMP", "TEMP", "SYSTEMROOT", "WINDIR", "APPDATA", "LOCALAPPDATA", "USERPROFILE", "LANG", "LC_ALL").contains(k.toUpperCase(Locale.ROOT)));
        builder.redirectErrorStream(true); Process p = builder.start();
        if (id != null) { active.put(id, p); var state = requests.get(id); if (state != null && state.get()) kill(p); }
        var timer = ExecutorsHolder.TIMER.schedule(() -> kill(p), 5, TimeUnit.SECONDS);
        try (var in = p.getInputStream()) {
            byte[] data = in.readNBytes(limit + 1);
            if (data.length > limit || !p.waitFor(5, TimeUnit.SECONDS) || p.exitValue() != 0) throw new IOException();
            return new String(data, StandardCharsets.UTF_8);
        } finally { timer.cancel(false); kill(p); if (id != null) active.remove(id, p); }
    }
    private static int depth(JsonElement element, int level) {
        if (level > 8) return level;
        int max = level;
        if (element.isJsonObject()) for (var entry : element.getAsJsonObject().entrySet()) max = Math.max(max, depth(entry.getValue(), level + 1));
        if (element.isJsonArray()) for (var child : element.getAsJsonArray()) max = Math.max(max, depth(child, level + 1));
        return max;
    }
    private static String get(JsonObject o, String k) { return o.has(k) && o.get(k).isJsonPrimitive() && o.get(k).getAsJsonPrimitive().isString() ? o.get(k).getAsString() : ""; }
    private static String boundedLine(Reader r) throws IOException { var b = new StringBuilder(); int c; while ((c = r.read()) != -1 && c != '\n') { if (b.length() >= 131072) throw new IOException(); b.append((char)c); } return c == -1 && b.isEmpty() ? null : b.toString(); }
    private static void kill(Process p) { p.descendants().forEach(ProcessHandle::destroyForcibly); p.destroyForcibly(); }
    private static final class ExecutorsHolder { static final java.util.concurrent.ScheduledExecutorService TIMER = java.util.concurrent.Executors.newSingleThreadScheduledExecutor(r -> { var t = new Thread(r); t.setDaemon(true); return t; }); }
}
