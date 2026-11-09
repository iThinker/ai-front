package dev.gamechat.cli;

import com.google.gson.*;
import java.nio.charset.StandardCharsets;
import java.util.*;
import java.util.concurrent.*;
import java.util.function.Supplier;

public final class Controller {
    public record Snapshot(JsonElement context, String guidance) {}
    public record Turn(String user, String assistant) {}
    public record Request(String message, long revision, JsonElement context, String guidance, List<Turn> history) {
        public Request(String message, long revision, JsonElement context, String guidance) { this(message, revision, context, guidance, List.of()); }
        public Request { history = List.copyOf(history); }
    }
    public record Event(long id, String kind, String text) {}
    public interface Session { default void prepare(long id) {} void send(long id, Request request, java.util.function.Consumer<Event> emit); void cancel(long id); }
    public static final class Offline implements Session {
        public void send(long id, Request request, java.util.function.Consumer<Event> emit) { emit.accept(new Event(id, "completed", "Offline fixture response.")); }
        public void cancel(long id) {}
    }
    private final Session session;
    private final Supplier<Snapshot> capture;
    private final Queue<Event> events = new ConcurrentLinkedQueue<>();
    private ExecutorService worker = newWorker();
    private static ExecutorService newWorker() { return Executors.newSingleThreadExecutor(r -> { var t = new Thread(r, "game-chat"); t.setDaemon(true); return t; }); }
    private final List<Turn> history = new ArrayList<>();
    private String activeUser;
    private final StringBuilder activeReply = new StringBuilder();
    private Snapshot preview;
    private String scope, guidance;
    private static final java.util.concurrent.atomic.AtomicLong IDS = new java.util.concurrent.atomic.AtomicLong();
    private long active, revision, deadline;
    private int responseBytes, queuedBytes;
    private boolean terminalQueued;
    private boolean open, consent;
    private String transcript = "", error = "";
    public Controller(Session session, Supplier<Snapshot> capture) { this.session = session; this.capture = capture; }
    public void open() { if (worker.isShutdown()) worker = newWorker(); open = true; }
    public void close() { stop(); revoke(); open = false; transcript = ""; history.clear(); worker.shutdown(); }
    public boolean consent() { return consent; }
    public synchronized boolean busy() { return active != 0; }
    public String transcript() { return transcript; }
    public String error() { return error; }
    public Snapshot preview() {
        if (!open) throw new IllegalStateException();
        try {
            Snapshot next = capture.get();
            if (next == null || next.context() == null || (!next.context().isJsonObject() && !next.context().isJsonArray()) || next.guidance() == null) throw new IllegalArgumentException();
            String shape = shape(next.context(), 1);
            if (bytes(next.context().toString()) + bytes(next.guidance()) > 16384) throw new IllegalArgumentException();
            if (consent && (!shape.equals(scope) || !next.guidance().equals(guidance))) revoke();
            preview = new Snapshot(next.context().deepCopy(), next.guidance()); revision++; error = ""; return preview;
        } catch (RuntimeException e) { revoke(); error = "Context capture failed or was invalid."; throw new IllegalStateException(error); }
    }
    public void approve() { if (open && preview != null) { scope = shape(preview.context(), 1); guidance = preview.guidance(); consent = true; } }
    public void revoke() { stop(); consent = false; preview = null; scope = null; guidance = null; }
    public void clear() { stop(); transcript = ""; history.clear(); error = ""; }
    public synchronized void stop() { long id = active; active = 0; activeUser = null; activeReply.setLength(0); events.clear(); queuedBytes = 0; terminalQueued = false; if (id != 0) session.cancel(id); }
    public synchronized void send(String message) {
        if (!open || busy() || message.isBlank() || bytes(message) > 16384) return;
        Snapshot s = null;
        if (consent) { try { s = preview(); } catch (RuntimeException e) { return; } if (!consent) { error = "Scope changed; preview and approve again."; return; } }
        if (bytes(transcript) + bytes("You: " + message + "\nAssistant: ") + 1 > 262144) { error = "History limit reached."; return; }
        transcript += "You: " + message + "\nAssistant: "; active = IDS.incrementAndGet(); activeUser = message; activeReply.setLength(0); responseBytes = 0; terminalQueued = false; deadline = System.nanoTime() + TimeUnit.SECONDS.toNanos(120);
        long id = active; session.prepare(id); Request request = new Request(message, revision, s == null ? null : s.context(), s == null ? null : s.guidance(), history);
        worker.execute(() -> { try { session.send(id, request, this::enqueue); } catch (Exception e) { enqueue(new Event(id, "error", "Request failed.")); } });
    }
    private synchronized void enqueue(Event event) {
        if (event.id() != active || active == 0 || terminalQueued) return;
        if (event.kind() == null || !Set.of("delta", "completed", "error", "cancelled").contains(event.kind())) return;
        int size = event.text() == null ? 65537 : bytes(event.text());
        if (size > 65536 || events.size() >= 64 || queuedBytes + size > 262144) {
            events.clear(); queuedBytes = 0; terminalQueued = true;
            events.add(new Event(event.id(), "error", "Response limit exceeded.")); queuedBytes = bytes("Response limit exceeded."); session.cancel(event.id()); return;
        }
        events.add(event); queuedBytes += size;
        if (!event.kind().equals("delta")) terminalQueued = true;
    }
    public synchronized void tick() {
        if (busy() && System.nanoTime() >= deadline) { stop(); error = "Request timed out."; }
        Event e; while ((e = events.poll()) != null) {
            queuedBytes -= bytes(e.text());
            if (e.id() != active || active == 0) continue;
            if (e.kind().equals("delta") || e.kind().equals("completed")) {
                responseBytes += bytes(e.text());
                if (responseBytes > 65536 || bytes(transcript) + bytes(e.text()) + 1 > 262144) { stop(); error = "Response limit exceeded."; return; }
                transcript += e.text(); activeReply.append(e.text());
            } else if (e.kind().equals("error")) error = e.text();
            if (!e.kind().equals("delta")) {
                if (e.kind().equals("completed")) {
                    history.add(new Turn(activeUser, activeReply.toString()));
                    while (history.size() > 20 || bytes(new Gson().toJson(history)) > 65536) history.remove(0);
                }
                activeUser = null; activeReply.setLength(0); active = 0; transcript += "\n";
            }
        }
    }
    private static int bytes(String s) { return s.getBytes(StandardCharsets.UTF_8).length; }
    private static String shape(JsonElement e, int depth) {
        if (depth > 8) throw new IllegalArgumentException();
        if (e.isJsonObject()) { var fields = new TreeMap<String,String>(); e.getAsJsonObject().entrySet().forEach(x -> fields.put(new Gson().toJson(x.getKey()), shape(x.getValue(), depth + 1))); return new Gson().toJson(fields); }
        if (e.isJsonArray()) { var kinds = new TreeSet<String>(); e.getAsJsonArray().forEach(x -> kinds.add(shape(x, depth + 1))); return new Gson().toJson(kinds); }
        if (e.isJsonNull()) return "null";
        var p = e.getAsJsonPrimitive(); return p.isNumber() ? "number" : p.isBoolean() ? "boolean" : "string";
    }
}
