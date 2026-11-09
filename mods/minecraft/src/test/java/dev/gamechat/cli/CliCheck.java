package dev.gamechat.cli;

import com.google.gson.JsonParser;
import java.nio.file.*;
import java.nio.file.attribute.PosixFilePermissions;
import java.util.*;
import java.util.concurrent.*;

public final class CliCheck {
    static final String FLAGS = "--restricted --safe-mode --tools --disallowedTools --strict-mcp-config --mcp-config --permission-prompts --no-chrome --no-session-persistence --include-partial-messages";
    static void require(boolean value, String message) { if (!value) throw new AssertionError(message); }
    public static void main(String[] args) throws Exception {
        Path dir = Files.createTempDirectory("gamechat fake cli "); Path script = dir.resolve("fake cli");
        try {
            String prefix = "#!/bin/sh\nif [ \"$1\" = --version ]; then echo '2.1.319 (Claude Code)'; exit; fi\nif [ \"$1\" = --help ]; then echo '" + FLAGS + "'; exit; fi\n";
            String body = """
                [ -z "$ANTHROPIC_API_KEY" ] || exit 7
                [ "$#" -eq 18 ] || exit 8
                for arg in "$@"; do [ "$arg" != 'secret prompt' ] || exit 9; done
                payload=$(cat)
                case "$payload" in
                  *historytest*)
                    case "$payload" in *'"history":[{"user":"earlier","assistant":"answer"}]'*) printf '%s\\n' '{"type":"result","subtype":"success","is_error":false,"result":"ok"}' ;; *) exit 11 ;; esac ;;
                  *hang*) exec sleep 30 ;;
                  *tool*) printf '%s\\n' '{"type":"stream_event","event":{"content_block":{"type":"tool_use"}}}' ;;
                  *malformed*) printf 'not json\\n' ;;
                  *longline*) head -c 131073 /dev/zero | tr '\\000' a ;;
                  *) printf '%s' '{"type":"stream_event","event":{"delta":{"type":"text_delta","text":"hi"}}}'; printf '\\n'; printf '%s\\n' '{"type":"result","subtype":"success","is_error":false,"result":"hi"}' ;;
                esac
                """;
            Files.writeString(script, prefix + body); Files.setPosixFilePermissions(script, PosixFilePermissions.fromString("rwx------"));
            var cli = new ClaudeCode(script.toString(), true); require(cli.supported(), "preflight");
            var ok = run(cli, 1, "secret prompt"); require(ok.size() == 2 && ok.get(0).text().equals("hi") && ok.get(1).kind().equals("completed"), "fragmented output, stdin, flags and env");
            var historyEvents = new ArrayList<Controller.Event>();
            cli.send(13, new Controller.Request("historytest", 2, null, null, List.of(new Controller.Turn("earlier", "answer"))), historyEvents::add);
            require(historyEvents.getLast().kind().equals("completed"), "history serialized on stdin");
            var oversizedHistory = new ArrayList<Controller.Event>();
            cli.send(14, new Controller.Request("hello", 2, null, null, List.of(new Controller.Turn("x".repeat(65536), "a"))), oversizedHistory::add);
            require(oversizedHistory.getLast().kind().equals("error"), "history size limit");
            cli.cancel(1); require(run(cli, 1, "hello").getLast().kind().equals("completed"), "late cancellation does not poison reused ID");
            var deep = new Controller.Request("hello", 1, JsonParser.parseString("{\"a\":{\"b\":{\"c\":{\"d\":{\"e\":{\"f\":{\"g\":{\"h\":{\"i\":1}}}}}}}}}"), "");
            var invalid = new ArrayList<Controller.Event>(); cli.send(12, deep, invalid::add); require(invalid.getFirst().kind().equals("error"), "depth limit");
            for (String input : List.of("tool", "malformed", "longline")) require(run(cli, input.hashCode(), input).getLast().kind().equals("error"), input);
            var events = Collections.synchronizedList(new ArrayList<Controller.Event>());
            var thread = Thread.ofPlatform().start(() -> cli.send(50, request("hang"), events::add));
            Thread.sleep(200); cli.cancel(50); thread.join(3000);
            require(!thread.isAlive() && events.size() == 1 && events.getFirst().kind().equals("cancelled"), "cancel hanging process");
            Files.writeString(script, "#!/bin/sh\nif [ \"$1\" = --version ]; then echo 2.1.319; else echo --restricted; fi\n");
            require(!cli.supported() && run(cli, 51, "hello").getFirst().kind().equals("error"), "missing flags");
            Files.writeString(script, "#!/bin/sh\nif [ \"$1\" = --version ]; then echo 2.1.319; else echo '" + FLAGS.replace("--tools ", "--tools-extra ") + "'; fi\n");
            require(!cli.supported(), "flag token boundaries");
            Files.writeString(script, "#!/bin/sh\necho 1.0.0\n"); require(!cli.supported(), "old version");
            Files.writeString(script, "#!/bin/sh\nexec sleep 30\n");
            var inspecting = Collections.synchronizedList(new ArrayList<Controller.Event>());
            var inspectionThread = Thread.ofPlatform().start(() -> cli.send(52, request("hello"), inspecting::add));
            Thread.sleep(200); cli.cancel(52); inspectionThread.join(3000);
            require(!inspectionThread.isAlive() && inspecting.size() == 1 && inspecting.getFirst().kind().equals("cancelled"), "cancel preflight");
            System.out.println("CLI fake-process checks passed");
        } finally { Files.deleteIfExists(script); Files.deleteIfExists(dir); }
    }
    static Controller.Request request(String message) { return new Controller.Request(message, 1, JsonParser.parseString("{\"health\":3}"), "read-only"); }
    static List<Controller.Event> run(ClaudeCode cli, long id, String message) { var events = new ArrayList<Controller.Event>(); cli.send(id, request(message), events::add); return events; }
}
