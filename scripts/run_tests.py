"""Run all regression scripts, backend hash check, and Swift link tests."""
import os
import subprocess
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent


def _pick_python():
    candidates = [
        ROOT / 'outputs/拾影视频下载器-1.6.0独立版.app/Contents/Resources/runtime/bin/python3',
        ROOT / 'outputs/拾影视频下载器-1.5.1独立版.app/Contents/Resources/runtime/bin/python3',
        Path.home() / '.vx/venv/bin/python',
    ]
    for p in candidates:
        if p.is_file():
            return p
    raise SystemExit('未找到可用的独立包或开发运行环境；见 docs/BUILD.md')


runtime = _pick_python()
ytpython = Path.home() / '.local/share/uv/tools/yt-dlp/bin/python'
use_bundled = 'Contents/Resources/runtime' in str(runtime)

env = dict(os.environ, PYTHONDONTWRITEBYTECODE='1')
extra_bins = [
    str(runtime.parent.parent.parent / 'tools') if use_bundled else str(Path.home() / '.vx/bin'),
    str(Path.home() / '.local/bin'),
    '/opt/homebrew/bin',
    env.get('PATH', ''),
]
env['PATH'] = ':'.join(extra_bins)

print('Checking backend snapshot sync...', flush=True)
subprocess.run([str(runtime), '-B', str(ROOT / 'macos-app/check_backend.py')], cwd=ROOT, env=env, check=True)

for folder in ('scripts', 'macos-app'):
    for test in sorted((ROOT / folder).glob('test_*.py')):
        python = runtime if use_bundled else (ytpython if test.name == 'test_download_policy.py' else runtime)
        print('\nRunning', test.relative_to(ROOT), flush=True)
        subprocess.run([str(python), '-B', str(test)], cwd=test.parent, env=env, check=True)

with tempfile.TemporaryDirectory() as td:
    exe = str(Path(td) / 'test-links')
    subprocess.run(
        ['xcrun', 'swiftc', str(ROOT / 'macos-app/LinkTools.swift'), str(ROOT / 'macos-app/test_links.swift'), '-o', exe],
        check=True,
    )
    subprocess.run([exe], check=True)

print('\nAll regression scripts, backend sync, and Swift tests passed.')
