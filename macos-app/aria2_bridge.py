"""Optional free aria2 transfer of a resolved single-file video."""
import json
import os
import subprocess
import time
import uuid
from pathlib import Path
from urllib.parse import urlsplit


def executable():
    return Path(__file__).resolve().parent / 'tools' / ('aria2c.exe' if os.name == 'nt' else 'aria2c')


def ffprobe_executable():
    name = 'ffprobe.exe' if os.name == 'nt' else 'ffprobe'
    bundled = Path(__file__).resolve().parent / 'tools' / name
    if bundled.is_file():
        return str(bundled)
    vx_bin = os.environ.get('VX_BIN')
    if vx_bin:
        cand = Path(vx_bin) / name
        if cand.is_file():
            return str(cand)
    return 'ffprobe'


def resolve(source, config, core):
    max_res = int(config.get('max_res', 1080))
    cmd = core['ytdlp_base'](source, config.get('cookies', 'none')) + [
        '--dump-single-json', '--skip-download', '--no-playlist',
        '-f', f'b[protocol^=http][height<=?{max_res}]', source,
    ]
    r = subprocess.run(cmd, capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=90)
    if r.returncode:
        raise RuntimeError('无法取得单文件音视频地址，aria2 无法单独解析网页')
    try:
        data = json.loads(r.stdout)
    except ValueError as e:
        raise RuntimeError('媒体元数据解析失败，无法交由 aria2 下载') from e
    url = data.get('url', '')
    p = urlsplit(url)
    if (p.scheme not in ('https', 'http') or not p.hostname or p.username or p.password
            or data.get('_type') in ('playlist', 'multi_video')):
        raise RuntimeError('未取得有效的单作品媒体地址')
    return url, data


def _cleanup_failed(folder, media):
    for p in (media, media.with_name(media.name + '.aria2')):
        try:
            p.unlink(missing_ok=True)
        except OSError:
            pass
    try:
        folder.rmdir()
    except OSError:
        pass


def download(source, config, core, cancelled, emit):
    if cancelled():
        return None, {}
    exe = executable()
    if not exe.is_file():
        raise RuntimeError('未找到内置 aria2 组件')
    url, data = resolve(source, config, core)
    folder = Path(config['folder']).resolve() / '.external-aria2' / uuid.uuid4().hex
    folder.mkdir(parents=True, exist_ok=False)
    media = folder / 'video.mp4'
    emit('使用内置 aria2 下载已解析的媒体地址。')
    opts = [
        str(exe), '--no-conf', '--allow-overwrite=true', '--auto-file-renaming=false',
        '--console-log-level=error', '--summary-interval=0',
        '--max-connection-per-server=4', '--split=4',
        '--dir', str(folder), '--out', media.name,
    ]
    headers = data.get('http_headers') or {}
    for key in ('Referer', 'User-Agent'):
        value = headers.get(key)
        if isinstance(value, str) and '\n' not in value and '\r' not in value:
            opts += ['--header', key + ': ' + value]
    opts += ['--', url]
    proc = subprocess.Popen(opts, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    ok = False
    try:
        end = time.monotonic() + 600
        while proc.poll() is None and time.monotonic() < end and not cancelled():
            time.sleep(.25)
        if proc.poll() is None:
            proc.terminate()
            try:
                proc.wait(timeout=5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()
            return None, data
        if proc.returncode or not media.is_file():
            return None, data
        probe = subprocess.run(
            [ffprobe_executable(), '-v', 'error', '-show_streams', '-show_format', '-of', 'json', str(media)],
            capture_output=True, text=True, timeout=20,
        )
        try:
            result = json.loads(probe.stdout)
            types = {s['codec_type'] for s in result['streams']}
            if probe.returncode == 0 and 'video' in types and float(result['format']['duration']) > 0:
                ok = True
                return media, data
        except (ValueError, KeyError):
            pass
        return None, data
    finally:
        if proc.poll() is None:
            proc.kill()
            proc.wait()
        if not ok:
            _cleanup_failed(folder, media)
