#!/usr/bin/env python3
"""Run existing POSIX native engine offline journeys and collect their evidence."""
import argparse
import json
import os
from pathlib import Path
import shlex
import shutil
import signal
import subprocess
import sys
import tempfile
from datetime import datetime, timezone

ROOT = Path(__file__).resolve().parents[1]
FIXTURE = ROOT / 'engines/unity/example/Tools/codex-offline-fixture.sh'


def executable(value):
    path = Path(value).expanduser()
    resolved = shutil.which(value) if not os.path.dirname(value) else None
    path = Path(resolved).resolve() if resolved else path.resolve()
    if path.suffix == '.app':
        contents = path / 'Contents/MacOS'
        candidates = sorted(p for p in contents.iterdir() if p.is_file() and os.access(p, os.X_OK)) if contents.is_dir() else []
        if len(candidates) != 1:
            raise ValueError(f'Expected one executable in {contents}; specify the executable directly')
        return candidates[0]
    if not path.is_file() or not os.access(path, os.X_OK):
        raise ValueError(f'Executable not found or not executable: {path}; install it on PATH or pass its path')
    return path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--engine', choices=('godot', 'unity', 'all'), default='all')
    parser.add_argument('--godot', default='godot',
                        help='Godot executable on PATH, path or app (default: godot)')
    parser.add_argument('--unity-player', help='Built Unity player executable or app (required for unity or all)')
    parser.add_argument('--output-dir', type=Path, default=ROOT / '.local/test-results/native-offline')
    parser.add_argument('--dry-run', action='store_true', help='Print commands without running engines')
    args = parser.parse_args()
    if os.name != 'posix':
        parser.error('This runner supports POSIX only; see docs/testing/windows-vm.md for Windows checks')
    if args.engine in ('unity', 'all') and args.unity_player is None:
        parser.error('--unity-player is required for unity or all')
    run_dir = args.output_dir.expanduser().resolve() / datetime.now(timezone.utc).strftime('%Y%m%dT%H%M%S%fZ')
    steps = []
    try:
        if args.engine in ('godot', 'all'):
            godot = executable(args.godot)
            base = ([str(ROOT / 'scripts/run-godot-quiet.sh')] if sys.platform == 'darwin' else [])
            base += [str(godot), '--headless', '--path', str(ROOT / 'engines/godot')]
            steps.append(('godot-import', base + ['--editor', '--import', '--quit'], None, 120))
            for name, marker in (
                ('contract', 'Godot native account/model/context/recovery/lifecycle journey passed'),
                ('process', 'Godot native Codex process/readiness/environment/isolation/lifecycle checks passed'),
                ('conformance', 'Godot shared content/context and setup/retry/path lifecycle conformance passed'),
            ):
                steps.append(('godot-' + name, base + ['--script', f'res://tests/{name}_test.gd'], marker, 90))
            if sys.platform == 'darwin':
                for name, scene, marker in (
                    ('chatgpt-protocol', 'chatgpt_test', 'Godot direct ChatGPT native protocol/identity/rotation/cancellation checks passed; inference=2'),
                    ('chatgpt-http', 'chatgpt_transport_test', 'Godot actual HTTPClient incremental UTF8/SSE/open-stream cancellation passed; inference=3'),
                    ('chatgpt-teardown', 'chatgpt_teardown_test', 'Godot scene teardown persisted rotation/failed-write retry and released detached runtime; inference=0'),
                ):
                    steps.append(('godot-' + name, base + ['--scene', f'res://tests/{scene}.tscn'], marker, 90))
                steps.append(('godot-native-store', base + ['--script', 'res://native/store_test.gd'],
                              'PASS native Keychain UTF-8 roundtrip, replacement, deletion and instance/process lease isolation', 90))
        if args.engine in ('unity', 'all'):
            player = executable(args.unity_player)
            for name, extra in (('unity-offline', []), ('unity-cli-fixture', ['--aifront-cli-fixture', str(FIXTURE)])):
                steps.append((name, [str(player), '--aifront-qa', str(run_dir / name), *extra], 'result.json', 180))
    except ValueError as error:
        parser.error(str(error))
    if args.dry_run:
        for name, command, _, _ in steps:
            print(f'{name}: {shlex.join(command)}')
        return 0

    run_dir.mkdir(parents=True)
    results = []
    with tempfile.TemporaryDirectory(prefix='aifront-native-qa-') as temporary:
        env = {key: value for key, value in os.environ.items() if not key.startswith('AIFRONT_')}
        env.update(HOME=temporary, XDG_CONFIG_HOME=temporary, XDG_DATA_HOME=temporary)
        for name, command, marker, timeout in steps:
            print(f'Running {name}...', flush=True)
            log_path = run_dir / (name + '.log')
            status, error = 'failed', None
            try:
                process = subprocess.Popen(command, cwd=ROOT, env=env, stdout=subprocess.PIPE,
                                           stderr=subprocess.STDOUT, start_new_session=True)
                try:
                    raw_output, _ = process.communicate(timeout=timeout)
                except subprocess.TimeoutExpired:
                    try:
                        os.killpg(process.pid, signal.SIGKILL)
                    except ProcessLookupError:
                        pass
                    raw_output, _ = process.communicate()
                    log_path.write_bytes(raw_output)
                    raise
                output = raw_output.decode('utf-8', errors='replace')
                log_path.write_text(output, encoding='utf-8')
                if marker == 'result.json':
                    result_file = run_dir / name / marker
                    result = json.loads(result_file.read_text(encoding='utf-8')) if result_file.exists() else {}
                    passed = result.get('passed') is True
                else:
                    passed = marker is None or marker in output
                if process.returncode == 0 and passed:
                    status = 'passed'
                else:
                    error = f'exit code {process.returncode}; expected success evidence: {marker}'
            except subprocess.TimeoutExpired:
                error = f'timed out after {timeout} seconds'
            except (OSError, ValueError) as exc:
                error = str(exc)
            results.append({'name': name, 'status': status, 'error': error, 'command': command, 'log': str(log_path)})
            print(f'{name}: {status}' + (f' ({error})' if error else ''), flush=True)
    summary = {'offline': True, 'results': results, 'passed': all(r['status'] == 'passed' for r in results)}
    (run_dir / 'summary.json').write_text(json.dumps(summary, indent=2) + '\n', encoding='utf-8')
    print(f'Evidence: {run_dir}')
    return 0 if summary['passed'] else 1


if __name__ == '__main__':
    sys.exit(main())
