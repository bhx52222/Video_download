"""Unified safe short-link expander for all supported video platforms."""
import re
from urllib.error import HTTPError
from urllib.parse import urljoin, urlsplit
from urllib.request import HTTPRedirectHandler, ProxyHandler, Request, build_opener

from vx_link import PLATFORM_HOSTS, SHORT_HOSTS, canonical_url, platform_of, video_id_of

# Allowed redirect target host suffixes per short-link host (SSRF / open-redirect guard).
ALLOWED_REDIRECT_SUFFIXES = {
    "v.douyin.com": ("v.douyin.com", "douyin.com", "iesdouyin.com"),
    "b23.tv": ("b23.tv", "bilibili.com", "bili2233.cn"),
    "xhslink.com": ("xhslink.com", "xiaohongshu.com"),
    "t.cn": ("t.cn", "weibo.com", "weibo.cn", "sina.cn"),
    "v.kuaishou.com": ("v.kuaishou.com", "kuaishou.com", "chenzhongtech.com", "kwaicdn.com"),
    "youtu.be": ("youtu.be", "youtube.com"),
    "vt.tiktok.com": ("vt.tiktok.com", "vm.tiktok.com", "tiktok.com"),
    "vm.tiktok.com": ("vt.tiktok.com", "vm.tiktok.com", "tiktok.com"),
}


class _NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


def _host_matches(host, allowed_suffixes):
    host = (host or "").lower().rstrip(".")
    return any(host == s or host.endswith("." + s) for s in allowed_suffixes)


def is_short_link(url):
    p = urlsplit(url)
    host = (p.hostname or "").lower().rstrip(".")
    return p.scheme in ("http", "https") and host in SHORT_HOSTS


def _safe_url(p):
    return (
        p.scheme in ("http", "https")
        and bool(p.hostname)
        and not p.username
        and not p.password
        and p.port in (None, 80, 443)
    )


def resolve_short_url(url, direct=False, timeout=15, max_hops=5):
    """Safely expand a known platform short URL to its normalized canonical URL.

    - Non-short URLs are returned normalized without network calls.
    - Every redirect hop is validated against the platform's allowed domain whitelist.
    - Never sends user cookies; optionally bypasses system proxy when direct=True.
    """
    p = urlsplit(url)
    host = (p.hostname or "").lower().rstrip(".")
    if host not in SHORT_HOSTS:
        plat = platform_of(url)
        vid = video_id_of(url, plat)
        return canonical_url(url, plat, vid)

    if not _safe_url(p):
        raise ValueError("短链接格式无效或包含不允许的凭据/端口")

    # youtu.be already encodes the video ID directly in its path; normalize offline.
    if host == "youtu.be":
        vid = video_id_of(url, "youtube")
        if vid and re.fullmatch(r"[A-Za-z0-9_-]{6,20}", vid):
            return f"https://www.youtube.com/watch?v={vid}"

    allowed = ALLOWED_REDIRECT_SUFFIXES.get(host)
    if not allowed:
        return url

    handlers = [_NoRedirect()]
    if direct:
        handlers.insert(0, ProxyHandler({}))
    opener = build_opener(*handlers)

    current = url
    for _ in range(max_hops):
        req = Request(
            current,
            headers={
                "User-Agent": "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36",
                "Accept": "*/*",
            },
        )
        try:
            with opener.open(req, timeout=timeout):
                # Landed without redirect; return normalized current URL.
                plat = platform_of(current)
                return canonical_url(current, plat, video_id_of(current, plat))
        except HTTPError as e:
            if e.code not in (301, 302, 303, 307, 308):
                raise ValueError(f"短链接展开失败（HTTP {e.code}）") from e
            location = e.headers.get("Location")
        if not location:
            raise ValueError("短链接未返回跳转地址")
        target = urljoin(current, location)
        tp = urlsplit(target)
        thost = (tp.hostname or "").lower().rstrip(".")
        if not _safe_url(tp) or not _host_matches(thost, allowed):
            raise ValueError(f"短链接跳转到不受信任的地址：{thost or target}")
        current = target
        if thost not in SHORT_HOSTS:
            plat = platform_of(current)
            return canonical_url(current, plat, video_id_of(current, plat))

    raise ValueError("短链接跳转次数过多")


def expand_url_safe(url, direct=False, timeout=15):
    """Best-effort wrapper: returns (expanded_url, changed, error_or_None)."""
    if not is_short_link(url):
        return url, False, None
    try:
        resolved = resolve_short_url(url, direct=direct, timeout=timeout)
        return resolved, resolved != url, None
    except Exception as e:
        return url, False, str(e)
