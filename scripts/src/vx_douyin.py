"""Resolve public Douyin videos in an isolated Chromium session, without user cookies."""
import base64
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import time
from datetime import datetime, timezone, timedelta
from urllib.parse import urlsplit, urljoin, parse_qs
from urllib.request import build_opener, ProxyHandler, HTTPRedirectHandler, Request
from urllib.error import HTTPError


def browser_path():
    if os.name == 'nt':
        local = os.environ.get('LOCALAPPDATA', '')
        paths = [
            r'C:\Program Files\Google\Chrome\Application\chrome.exe',
            r'C:\Program Files (x86)\Google\Chrome\Application\chrome.exe',
            r'C:\Program Files\Microsoft\Edge\Application\msedge.exe',
            r'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe',
        ]
        if local:
            paths.extend([
                os.path.join(local, 'Google', 'Chrome', 'Application', 'chrome.exe'),
                os.path.join(local, 'Microsoft', 'Edge', 'Application', 'msedge.exe'),
            ])
        return (next((p for p in paths if os.path.isfile(p)), None)
                or shutil.which('chrome') or shutil.which('msedge')
                or shutil.which('chromium') or shutil.which('google-chrome'))
    paths = [
        '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
        '/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge',
    ]
    return next((p for p in paths if os.path.isfile(p)), None) or shutil.which('chromium') or shutil.which('google-chrome')


class _TerminalDouyinError(ValueError):
    """Definitive Douyin response error that should stop waiting immediately."""


def parse_detail(data, video_id, max_res=1080):
    item = data.get('aweme_detail') or {}
    if not item:
        flt = data.get('filter_detail') or {}
        flt_id = flt.get('aweme_id')
        reason = flt.get('notice') or flt.get('detail_msg') or flt.get('filter_reason')
        if reason and (not flt_id or str(flt_id) == video_id):
            raise _TerminalDouyinError(f'抖音作品不可访问：{reason}')
        raise ValueError('抖音未返回作品详情，可能已删除或无访问权限')
    if str(item.get('aweme_id')) != video_id:
        raise ValueError('抖音返回的作品 ID 不匹配')
    video = item.get('video') or {}
    author, stats = item.get('author') or {}, item.get('statistics') or {}
    ts = item.get('create_time')
    base_meta = {
        'id': video_id,
        'title': item.get('desc') or video_id,
        'uploader': author.get('nickname'),
        'uploader_id': author.get('unique_id') or author.get('short_id'),
        'duration': (video.get('duration') or 0) / 1000,
        'upload_date': datetime.fromtimestamp(ts, timezone(timedelta(hours=8))).strftime('%Y%m%d') if isinstance(ts, (int, float)) and ts > 0 else None,
        'like_count': stats.get('digg_count'),
        'comment_count': stats.get('comment_count'),
        'extractor': 'douyin-browser',
        '_vx_referer': 'https://www.douyin.com/',
    }
    choices = []
    for entry in video.get('bit_rate') or []:
        addr = entry.get('play_addr') or {}
        height, width = addr.get('height') or 0, addr.get('width') or 0
        if not all(isinstance(n, (int, float)) and n > 0 for n in (width, height)):
            continue
        resolution = min(width, height)
        if resolution > max_res:
            continue
        for url in addr.get('url_list') or []:
            p = urlsplit(url)
            host = p.hostname or ''
            if p.scheme == 'https' and not p.username and p.port in (None, 443) and (host == 'douyinvod.com' or host.endswith('.douyinvod.com')):
                choices.append((resolution, entry.get('bit_rate') or 0, url))
    if choices:
        choices.sort(key=lambda x: (x[0], x[1]), reverse=True)
        fallback_urls = []
        seen_urls = set()
        for _, _, u in choices:
            if u not in seen_urls:
                seen_urls.add(u)
                fallback_urls.append(u)
        base_meta['_vx_play_url'] = fallback_urls[0]
        base_meta['_vx_play_urls'] = fallback_urls
        return base_meta

    # 图文作品：提取安全域名下的原图列表
    img_hosts = ('douyinpic.com', 'byteimg.com', 'snssdk.com', 'ibytedtos.com', 'toutiaoimg.com')
    images = []
    for img in item.get('images') or []:
        candidates = []
        for u in img.get('url_list') or []:
            p = urlsplit(u)
            h = (p.hostname or '').lower()
            if p.scheme == 'https' and not p.username and p.port in (None, 443) and any(h == d or h.endswith('.' + d) for d in img_hosts):
                candidates.append(u)
        if candidates:
            # Prefer non-heic/jpeg/webp URLs when available.
            best = next((u for u in candidates if '.jpeg' in u or '.jpg' in u or '.png' in u or '.webp' in u), candidates[0])
            images.append(best)
    if images:
        base_meta['_vx_images'] = images
        base_meta['_vx_is_note'] = True
        audio_hosts = ('douyinstatic.com', 'douyinvod.com', 'snssdk.com', 'byteimg.com', 'ibytedtos.com')
        music_candidates = ((item.get('music') or {}).get('play_url') or {}).get('url_list') or (video.get('play_addr') or {}).get('url_list') or []
        for mu in music_candidates:
            mp = urlsplit(mu)
            mh = (mp.hostname or '').lower()
            if mp.scheme == 'https' and not mp.username and mp.port in (None, 443) and any(mh == d or mh.endswith('.' + d) for d in audio_hosts):
                base_meta['_vx_music_url'] = mu
                break
        return base_meta

    if item.get('images'):
        raise _TerminalDouyinError('该抖音图文作品未找到可下载的安全图片地址')
    raise ValueError('未找到符合画质上限的抖音视频地址')


def video_id_from_url(url):
    p = urlsplit(url)
    if p.scheme != 'https' or p.username or p.password or p.port not in (None, 443):
        return None
    if p.hostname not in ('www.douyin.com', 'douyin.com', 'm.douyin.com', 'www.iesdouyin.com', 'iesdouyin.com'):
        return None
    match = re.fullmatch(r'/(?:share/)?(?:video|note)/(\d+)/?', p.path)
    if match:
        return match.group(1)
    modal_id = (parse_qs(p.query).get('modal_id') or [None])[0]
    if modal_id and re.fullmatch(r'\d+', modal_id):
        return modal_id
    return None


class _NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


def resolve_video_id(url, direct=False, timeout=15):
    """Resolve a Douyin short URL without following a redirect to an unrelated host."""
    video_id = video_id_from_url(url)
    if video_id:
        return video_id
    p = urlsplit(url)
    if (p.scheme != 'https' or p.hostname != 'v.douyin.com' or p.username or p.password
            or p.port not in (None, 443) or not re.fullmatch(r'/[A-Za-z0-9_-]+/?', p.path)):
        raise ValueError('请提供抖音单条作品链接或有效的抖音短链接')
    handlers = [_NoRedirect()]
    if direct:
        handlers.insert(0, ProxyHandler({}))
    opener = build_opener(*handlers)
    current = url
    for _ in range(4):
        req = Request(current, headers={'User-Agent': 'Mozilla/5.0', 'Accept': '*/*'})
        try:
            with opener.open(req, timeout=timeout):
                raise ValueError('抖音短链接未返回作品跳转地址')
        except HTTPError as e:
            if e.code not in (301, 302, 303, 307, 308):
                raise ValueError(f'抖音短链接展开失败（HTTP {e.code}）') from e
            location = e.headers.get('Location')
        if not location:
            raise ValueError('抖音短链接没有跳转地址')
        target = urljoin(current, location)
        video_id = video_id_from_url(target)
        if video_id:
            return video_id
        p = urlsplit(target)
        if (p.scheme != 'https' or p.hostname != 'v.douyin.com' or p.username or p.password
                or p.port not in (None, 443) or not re.fullmatch(r'/[A-Za-z0-9_-]+/?', p.path)):
            raise ValueError('抖音短链接跳转到不受支持的地址')
        current = target
    raise ValueError('抖音短链接跳转次数过多')


def fetch_douyin(url, max_res=1080, timeout=60):
    from websockets.sync.client import connect
    direct = os.environ.get('SHIYING_DOUYIN_DIRECT') == '1'
    video_id = resolve_video_id(url, direct=direct)
    browser = browser_path()
    if not browser:
        raise ValueError('未找到 Chrome 或 Edge，无法使用浏览器备用解析')
    with tempfile.TemporaryDirectory(prefix='shiying-douyin-') as profile:
        args = [browser, '--headless=new', '--disable-gpu', '--disable-extensions', '--no-first-run', '--no-default-browser-check',
                '--remote-debugging-port=0', '--remote-allow-origins=http://localhost', '--user-data-dir='+profile, 'about:blank']
        if direct:
            args.insert(1, '--no-proxy-server')
        proc = subprocess.Popen(args, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        try:
            deadline = time.monotonic() + timeout
            active = Path(profile)/'DevToolsActivePort'
            while not active.exists():
                if proc.poll() is not None or time.monotonic() > deadline:
                    raise RuntimeError('浏览器未能启动')
                time.sleep(.1)
            port = int(active.read_text().splitlines()[0])
            # The local debugging endpoint must never go through a system proxy.
            with build_opener(ProxyHandler({})).open(f'http://127.0.0.1:{port}/json/list', timeout=5) as r:
                tabs = json.load(r)
            ws_url = next(t['webSocketDebuggerUrl'] for t in tabs if t.get('type') == 'page')
            with connect(ws_url, origin='http://localhost', open_timeout=5, max_size=16*1024*1024, proxy=None) as ws:
                seq = 0
                def send(method, params=None):
                    nonlocal seq
                    seq += 1
                    ws.send(json.dumps({'id':seq,'method':method,'params':params or {}}))
                    return seq
                send('Network.enable', {'maxTotalBufferSize': 20000000, 'maxResourceBufferSize': 10000000})
                send('Page.enable')
                # /video/<id> triggers /aweme/v1/web/aweme/detail/ for both video and image-note items.
                send('Page.navigate', {'url': f'https://www.douyin.com/video/{video_id}'})
                pending, bodies = set(), set()
                while time.monotonic() < deadline:
                    try: event = json.loads(ws.recv(timeout=max(.1, deadline-time.monotonic())))
                    except TimeoutError: break
                    method, params = event.get('method'), event.get('params') or {}
                    if method == 'Network.responseReceived' and '/aweme/v1/web/aweme/detail/' in (params.get('response') or {}).get('url','') and (params.get('response') or {}).get('status') == 200:
                        pending.add(params['requestId'])
                    elif method == 'Network.loadingFinished' and params.get('requestId') in pending:
                        pending.discard(params['requestId']); bodies.add(send('Network.getResponseBody', {'requestId':params['requestId']}))
                    elif event.get('id') in bodies:
                        bodies.discard(event['id'])
                        result = event.get('result') or {}
                        try:
                            body = result['body']
                            if result.get('base64Encoded'): body = base64.b64decode(body).decode('utf-8')
                            data = parse_detail(json.loads(body), video_id, max_res)
                            data['_vx_direct_network'] = direct
                            return data
                        except _TerminalDouyinError:
                            raise
                        except (KeyError, ValueError, TypeError, json.JSONDecodeError):
                            continue
            raise RuntimeError('浏览器未收到匹配的视频信息，可能需要验证或作品不可访问')
        finally:
            proc.terminate()
            try: proc.wait(timeout=5)
            except subprocess.TimeoutExpired:
                proc.kill(); proc.wait()
