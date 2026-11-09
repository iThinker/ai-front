package dev.gamechat.cli;

import com.google.gson.JsonParser;
import java.util.concurrent.atomic.AtomicInteger;
import java.util.concurrent.atomic.AtomicReference;

public final class ControllerCheck {
    private static void require(boolean value) { if (!value) throw new AssertionError(); }
    public static void main(String[] args) throws Exception {
        var captures = new AtomicInteger(); var json = new AtomicReference<>("{\"health\":1}");
        var request = new AtomicReference<Controller.Request>();
        Controller.Session session = new Controller.Session() {
            public void send(long id, Controller.Request r, java.util.function.Consumer<Controller.Event> emit) { request.set(r); emit.accept(new Controller.Event(id, "completed", "fixture")); }
            public void cancel(long id) {}
        };
        var chat = new Controller(session, () -> { captures.incrementAndGet(); return new Controller.Snapshot(JsonParser.parseString(json.get()), "read-only"); });
        chat.open(); chat.send("hello");
        for (int i = 0; chat.busy() && i < 100; i++) { Thread.sleep(5); chat.tick(); }
        require(captures.get() == 0 && request.get().context() == null && chat.transcript().contains("fixture"));
        chat.preview(); chat.approve(); json.set("{\"health\":2}"); chat.send("next");
        for (int i = 0; chat.busy() && i < 100; i++) { Thread.sleep(5); chat.tick(); }
        require(chat.consent() && request.get().context().getAsJsonObject().get("health").getAsInt() == 2);
        require(request.get().history().size() == 1 && request.get().history().getFirst().user().equals("hello") && request.get().history().getFirst().assistant().equals("fixture"));
        json.set("{\"health\":\"changed\"}"); chat.send("reject"); require(!chat.consent() && !chat.busy());
        int before = captures.get(); chat.revoke(); chat.send("without state"); require(captures.get() == before);
        chat.clear();
        for (int n = 0; n < 22; n++) {
            chat.send("turn " + n);
            for (int i = 0; chat.busy() && i < 100; i++) { Thread.sleep(5); chat.tick(); }
            require(!chat.busy());
        }
        require(request.get().history().size() == 20 && request.get().history().getFirst().user().equals("turn 1"));
        chat.close();
        var callbacks = new java.util.concurrent.CopyOnWriteArrayList<java.util.function.Consumer<Controller.Event>>();
        var ids = new java.util.concurrent.CopyOnWriteArrayList<Long>();
        var requests = new java.util.concurrent.CopyOnWriteArrayList<Controller.Request>();
        Controller.Session deferred = new Controller.Session() {
            public void send(long id, Controller.Request r, java.util.function.Consumer<Controller.Event> emit) { ids.add(id); requests.add(r); callbacks.add(emit); }
            public void cancel(long id) {}
        };
        var current = new Controller(deferred, () -> new Controller.Snapshot(JsonParser.parseString("{}"), ""));
        current.open(); current.send("first");
        for (int i = 0; callbacks.size() < 1 && i < 100; i++) Thread.sleep(5);
        callbacks.get(0).accept(new Controller.Event(ids.get(0), "delta", "partial")); current.tick();
        current.stop(); current.send("second");
        for (int i = 0; callbacks.size() < 2 && i < 100; i++) Thread.sleep(5);
        require(requests.get(1).history().isEmpty());
        for (int i = 0; i < 100; i++) callbacks.get(0).accept(new Controller.Event(ids.get(0), "delta", "stale"));
        callbacks.get(1).accept(new Controller.Event(ids.get(1), "completed", "fresh")); current.tick();
        require(!current.busy() && current.error().isEmpty() && current.transcript().contains("fresh"));
        current.send("third");
        for (int i = 0; callbacks.size() < 3 && i < 100; i++) Thread.sleep(5);
        require(requests.get(2).history().size() == 1 && requests.get(2).history().getFirst().assistant().equals("fresh"));
        current.clear(); current.send("fourth");
        for (int i = 0; callbacks.size() < 4 && i < 100; i++) Thread.sleep(5);
        require(requests.get(3).history().isEmpty());
        current.close(); System.out.println("Controller checks passed");
    }
}
