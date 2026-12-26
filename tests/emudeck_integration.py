"""Linux Steam client, private WebDAV and simulated systemctl, without touching the user manager."""
import http.server
import os
from pathlib import Path
import subprocess
import tempfile
import threading
import time
from integration import Agent, Dav, DLL, DOTNET, synthetic


def check_service(root):
    control = root / 'systemctl'
    control.write_text('#!/bin/sh\necho "$@" >> "$XDG_CONFIG_HOME/calls"\n')
    control.chmod(0o700)
    env = dict(os.environ, XDG_CONFIG_HOME=str(root), PATH=str(root) + ':' + os.environ['PATH'])
    def service(action, expected=0):
        result = subprocess.run([DOTNET, str(DLL), 'service', action, '--data-dir',
                                 str(root / 'state with % and $'), '--port', '19781'], env=env, timeout=10)
        assert result.returncode == expected
    unit = root / 'systemd/user/ryusync.service'
    service('install')
    assert 'state with %% and $' in unit.read_text() and '--port 19781' in unit.read_text()
    service('status')
    service('remove')
    assert not unit.exists()
    calls = (root / 'calls').read_text()
    for action in ['daemon-reload', 'enable --now', 'status', 'disable --now']:
        assert '--user --no-pager ' + action in calls
    unit.write_text('custom')
    service('install', 1)
    service('remove', 1)
    assert unit.read_text() == 'custom'


with tempfile.TemporaryDirectory(prefix='emu test ') as directory:
    root = Path(directory)
    check_service(root)
    Dav.root = root / 'remote'
    Dav.root.mkdir()
    server = http.server.ThreadingHTTPServer(('127.0.0.1', 0), Dav)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    pc, deck = Agent(root / 'pc-state'), Agent(root / 'deck-state')
    try:
        pc_save = synthetic(root / 'pc', 'before')
        deck_save = synthetic(root / 'deck', None)
        for agent, device in [(pc, 'pc'), (deck, 'deck')]:
            settings = agent.request('/settings')
            settings.update(deviceName=device, dataRoot=str(root / device), webDavUser='test',
                            webDavUrl=f'http://127.0.0.1:{server.server_port}', allowInsecureHttp=True)
            agent.request('/settings', 'PUT', settings)
            agent.request('/storage/unlock', 'POST', {'password': 'password'})
            item = agent.request('/ryujinx/scan', 'POST', {})['saves'][0]
            agent.request('/save-sets', 'POST', {'discoveryId': item['id'], 'slot': 'main'})
        assert pc.sync()['status'] == 'completed'
        script = root / 'ryujinx.sh'
        script.write_text('''#!/bin/sh
set -eu
[ "$(cat "$SAVE")" = before ]
printf '%s\\n' "$@" > args
(sleep 2; printf after > "$SAVE") &
exit 0
''')
        script.chmod(0o700)
        browser = root / 'browser'
        browser.write_text('#!/bin/sh\ntouch "$MARKER"\n')
        browser.chmod(0o700)
        marker = root / 'opened'
        env = dict(os.environ, SAVE=str(deck_save), MARKER=str(marker))
        args = ['--fullscreen', '/games/한 글 $(false).xci', '--data-dir', 'ignored']
        cmd = [DOTNET, str(DLL), 'emudeck', '--data-dir', str(root / 'deck-state'),
               '--deck', '--browser', str(browser), '--script', str(script), '--', *args]
        with subprocess.Popen(cmd, env=env) as client:
            for _ in range(120):
                if (root / 'args').exists() or client.poll() is not None:
                    break
                time.sleep(.1)
            assert (root / 'args').read_text().splitlines() == args
            job = deck.request('/sync/jobs', 'POST', {})
            assert job['status'] == 'waiting'
            assert client.wait(timeout=30) == 0
        assert deck.request('/jobs/' + job['id'])['status'] == 'completed'
        assert pc.sync()['status'] == 'completed' and pc_save.read_text() == 'after'
        script.write_text('#!/bin/sh\nexit 2\n')
        assert subprocess.run(cmd, env=env, timeout=15).returncode == 1
        assert marker.exists() and deck.request('/launch-sessions')[0]['status'] == 'needs-attention'
        marker.unlink()
        pc_save.write_text('other')
        deck_save.write_text('local')
        assert pc.sync()['status'] == 'completed'
        script.write_text('#!/bin/sh\ntouch unexpected\n')
        assert subprocess.run(cmd, env=env, timeout=15).returncode == 1
        assert marker.exists() and not (root / 'unexpected').exists()
        assert deck.request('/launch-sessions')[0]['status'] == 'blocked'
        print('PASS: service lifecycle, arguments, pre-sync, orphan child save, queued sync, failure and conflict')
    finally:
        pc.close()
        deck.close()
        server.shutdown()
