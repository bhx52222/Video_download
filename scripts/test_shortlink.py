import sys
from email.message import Message
from pathlib import Path
from unittest.mock import patch
from urllib.error import HTTPError

sys.path.insert(0, str(Path(__file__).parent / "src"))
from vx_shortlink import expand_url_safe, is_short_link, resolve_short_url
from vx_douyin import parse_detail


class _RedirectOpener:
    def __init__(self, hops):
        self.hops = list(hops)

    def open(self, req, timeout):
        if not self.hops:
            raise AssertionError("unexpected extra hop")
        loc = self.hops.pop(0)
        h = Message()
        h["Location"] = loc
        raise HTTPError(req.full_url, 302, "Found", h, None)


# 1. 短链识别与 youtu.be 离线规范化
assert is_short_link("https://b23.tv/abc123")
assert is_short_link("https://v.douyin.com/F6hiYfoE420/")
assert is_short_link("https://xhslink.com/a/xyz")
assert not is_short_link("https://www.bilibili.com/video/BV15PtJ6JEBh")
assert resolve_short_url("https://youtu.be/dQw4w9WgXcQ?t=10") == "https://www.youtube.com/watch?v=dQw4w9WgXcQ"

# 2. 多平台短链白名单安全展开
with patch("vx_shortlink.build_opener", return_value=_RedirectOpener(["https://www.bilibili.com/video/BV15PtJ6JEBh?p=1"])):
    url, changed, err = expand_url_safe("https://b23.tv/abc123")
    assert changed and err is None and "BV15PtJ6JEBh" in url

with patch("vx_shortlink.build_opener", return_value=_RedirectOpener(["https://www.douyin.com/jingxuan?modal_id=7714171723537850347"])):
    url, changed, err = expand_url_safe("https://v.douyin.com/F6hiYfoE420/")
    assert changed and err is None and url == "https://www.douyin.com/video/7714171723537850347"

# 3. 拦截恶意跳转 / 内网 SSRF / 带凭据 URL
for bad_target in ("https://evil.example/video/123", "http://127.0.0.1:8080/secret", "https://user:pass@www.bilibili.com/video/BV1"):
    with patch("vx_shortlink.build_opener", return_value=_RedirectOpener([bad_target])):
        try:
            resolve_short_url("https://b23.tv/abc123")
        except ValueError:
            pass
        else:
            raise AssertionError(f"should reject unsafe redirect: {bad_target}")

# 4. 抖音多 CDN 候选列表保序去重
payload = {
    "aweme_detail": {
        "aweme_id": "999",
        "desc": "cdn test",
        "video": {
            "duration": 5000,
            "bit_rate": [
                {"bit_rate": 500, "play_addr": {"width": 1080, "height": 1920, "url_list": [
                    "https://v1.douyinvod.com/primary",
                    "https://v2.douyinvod.com/backup",
                    "https://v1.douyinvod.com/primary",
                ]}},
            ],
        },
    }
}
parsed = parse_detail(payload, "999", 1080)
assert parsed["_vx_play_url"] == "https://v1.douyinvod.com/primary"
assert parsed["_vx_play_urls"] == ["https://v1.douyinvod.com/primary", "https://v2.douyinvod.com/backup"]

print("PASS 统一短网址安全展开、防恶意跳转与抖音多 CDN 容错")
