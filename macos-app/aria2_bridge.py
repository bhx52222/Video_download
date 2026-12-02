"""Optional free aria2 transfer supporting single-file and YouTube DASH streams."""
import json
import os
import subprocess
import time
import uuid
from pathlib import Path
from urllib.parse import urlsplit


def executable():
    return Path(__file__).resolve().parent / 'tools' / ('aria2c.exe' if os.name == 'nt' else 'aria2c')


def _tool_executable(name):
    exe = f'{name}.exe' if os.name == 'nt' else name
    bundled = Path(__file__).resolve().parent / 'tools' / exe
    if bundled.is_file():
        return str(bundled)
    vx_bin = os.environ.get('VX_BIN')
    if vx_bin:
        cand = Path(vx_bin) / exe
        if cand.is_file():
            return str(cand)
    return name


def ffprobe_executable():
    return _tool_executable('ffprobe')


def ffmpeg_executable():
    return _tool_executable('ffmpeg')


def _validate_stream_url(url):
    p = urlsplit(url or '')
    return p.scheme in ('https', 'http') and bool(p.hostname) and not p.username and not p.password


def resolve(source, config, core):
    """Resolve either a single HTTP media URL or a DASH video+audio stream pair."""
    max_res = int(config.get('max_res', 1080))
    fmt = f'bv*[protocol^=http][height<=?{max_res}]+ba[protocol^=http]/b[protocol^=http][height<=?{max_res}]'
    cmd = core['ytdlp_base'](source, config.get('cookies', 'none')) + [
        '--dump-single-json', '--skip-download', '--no-playlist', '-f', fmt, source,
    ]
    r = subprocess.run(cmd, capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=90)
    if r.returncode:
        raise RuntimeError('无法取得可用 HTTP 媒体地址，aria2 无法单独解析网页')
    try:
        data = json.loads(r.stdout)
    except ValueError as e:
        raise RuntimeError('媒体元数据解析失败，无法交由 aria2 下载') from e
    if data.get('_type') in ('playlist', 'multi_video'):
        raise RuntimeError('未取得有效的单作品媒体地址')

    req_fmts = data.get('requested_formats')
    if isinstance(req_fmts, list) and len(req_fmts) == 2:
        streams = []
        for item in req_fmts:
            u = (item or {}).get('url', '')
            if not _validate_stream_url(u):
                raise RuntimeError('分离流媒体地址无效或包含凭据')
            streams.append({'url': u, 'headers': item.get('http_headers') or data.get('http_headers') or {}})
        return streams, data

    url = data.get('url', '')
    if not _validate_stream_url(url):
        raise RuntimeError('未取得有效的单作品媒体地址')
    return [{'url': url, 'headers': data.get('http_headers') or {}}], data


def _cleanup_failed(folder, paths):
    for p in paths:
        for cand in (p, p.with_name(p.name + '.aria2')):
            try:
                cand.unlink(missing_ok=True)
            except OSError:
                pass
    try:
        folder.rmdir()
    except OSError:
        pass


def _run_aria2_single(exe, url, headers, folder, filename, cancelled, deadline):
    opts = [
        str(exe), '--no-conf', '--allow-overwrite=true', '--auto-file-renaming=false',
        '--console-log-level=error', '--summary-interval=0',
        '--max-connection-per-server=4', '--split=4',
        '--dir', str(folder), '--out', filename,
    ]
    for key in ('Referer', 'User-Agent'):
        value = (headers or {}).get(key)
        if isinstance(value, str) and '\n' not in value and '\r' not in value:
            opts += ['--header', key + ': ' + value]
    opts += ['--', url]
    proc = subprocess.Popen(opts, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        while proc.poll() is None and time.monotonic() < deadline and not cancelled():
            time.sleep(.25)
        if proc.poll() is None:
            proc.terminate()
            try:
                proc.wait(timeout=5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()
            return False
        return proc.returncode == 0 and (folder / filename).is_file()
    finally:
        if proc.poll() is None:
            proc.kill()
            proc.wait()


def download(source, config, core, cancelled, emit):
    if cancelled():
        return None, {}
    exe = executable()
    if not exe.is_file():
        raise RuntimeError('未找到内置 aria2 组件')
    streams, data = resolve(source, config, core)
    folder = Path(config['folder']).resolve() / '.external-aria2' / uuid.uuid4().hex
    folder.mkdir(parents=True, exist_ok=False)
    media = folder / 'video.mp4'
    temp_parts = []
    ok = False
    deadline = time.monotonic() + 600
    try:
        if len(streams) == 1:
            emit('使用内置 aria2 下载已解析的单文件媒体地址。')
            if not _run_aria2_single(exe, streams[0]['url'], streams[0]['headers'], folder, media.name, cancelled, deadline):
                return None, data
        else:
            emit('使用内置 aria2 下载 DASH 音视频分离流，完成后无损合并。')
            for idx, st in enumerate(streams):
                part_name = f'part_{idx}.bin'
                temp_parts.append(folder / part_name)
                if not _run_aria2_single(exe, st['url'], st['headers'], folder, part_name, cancelled, deadline):
                    return None, data
            if cancelled():
                return None, data
            merge = subprocess.run(
                [
                    ffmpeg_executable(), '-y', '-v', 'error',
                    '-i', str(temp_parts[0]), '-i', str(temp_parts[1]),
                    '-c', 'copy', '-movflags', '+faststart', str(media),
                ],
                capture_output=True, text=True, timeout=180,
            )
            if merge.returncode != 0 or not media.is_file():
                return None, data
            for p in temp_parts:
                p.unlink(missing_ok=True)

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
        if not ok:
            _cleanup_failed(folder, [media, *temp_parts])
