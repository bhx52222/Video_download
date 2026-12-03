import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent/'src'))
from vx_douyin import parse_detail, resolve_video_id, video_id_from_url, browser_path, _TerminalDouyinError
from unittest.mock import patch
from urllib.error import HTTPError
from email.message import Message

def addr(h, url): return {'width':h,'height':h,'url_list':[url]}
data={'aweme_detail':{'aweme_id':'123','desc':'test','video':{'duration':2500,'bit_rate':[
 {'bit_rate':5,'play_addr':addr(1080,'https://v1.douyinvod.com/a')},
 {'bit_rate':4,'play_addr':addr(720,'https://v1.douyinvod.com/b')},
 {'bit_rate':99,'play_addr':addr(720,'https://douyinvod.com.evil.test/c')}]}}}
assert parse_detail(data,'123',720)['_vx_play_url'].endswith('/b')
assert parse_detail(data,'123',1080)['_vx_play_url'].endswith('/a')
vertical={'aweme_detail':{'aweme_id':'123','video':{'bit_rate':[{'bit_rate':1,'play_addr':{'width':1080,'height':1920,'url_list':['https://v1.douyinvod.com/portrait']}}]}}}
assert parse_detail(vertical,'123',1080)['_vx_play_url'].endswith('/portrait')

# 作品不可访问 / 图文内容应触发早停终端异常（同时仍是 ValueError）
try:
 parse_detail({'aweme_detail': None, 'filter_detail': {'aweme_id': '123', 'notice': '视频已删除'}}, '123', 1080)
except _TerminalDouyinError as e:
 assert '视频已删除' in str(e)
else:
 raise AssertionError('expected terminal error for filtered detail')

# 图文作品应提取安全原图列表与配乐；无合法图片时触发终端异常
note_ok = parse_detail({'aweme_detail': {'aweme_id': '123', 'desc': '图文测试', 'images': [{'url_list': ['https://p3-sign.douyinpic.com/img1.jpeg']}], 'music': {'play_url': {'url_list': ['https://sf6-cdn-tos.douyinstatic.com/obj/music.mp3']}}, 'video': {}}}, '123', 1080)
assert note_ok['_vx_is_note'] and note_ok['_vx_images'] == ['https://p3-sign.douyinpic.com/img1.jpeg']
assert note_ok['_vx_music_url'] == 'https://sf6-cdn-tos.douyinstatic.com/obj/music.mp3'

try:
 parse_detail({'aweme_detail': {'aweme_id': '123', 'images': [{'url_list': ['https://evil.example/1.jpg']}], 'video': {}}}, '123', 1080)
except _TerminalDouyinError as e:
 assert '图文' in str(e)
else:
 raise AssertionError('expected terminal error for unsafe image note')

# 标准链接、移动链接、图文路径、精选 modal_id 与非法域名/参数
assert video_id_from_url('https://www.iesdouyin.com/share/video/123/?foo=bar') == '123'
assert video_id_from_url('https://m.douyin.com/share/video/456/') == '456'
assert video_id_from_url('https://www.douyin.com/jingxuan?modal_id=7681863407733165321') == '7681863407733165321'
assert video_id_from_url('https://www.douyin.com/user/MS4w?modal_id=7681863407733165321&vid=1') == '7681863407733165321'
assert video_id_from_url('https://www.douyin.com/note/7681863407733165321') == '7681863407733165321'
assert video_id_from_url('https://www.douyin.com/jingxuan?modal_id=abc123') is None
assert video_id_from_url('https://www.douyin.com.evil.test/video/123') is None

class Redirect:
 def __init__(self, location): self.location=location
 def open(self, req, timeout):
  h=Message();h['Location']=self.location
  raise HTTPError(req.full_url,302,'Found',h,None)

with patch('vx_douyin.build_opener',return_value=Redirect('https://www.iesdouyin.com/share/video/123/?foo=bar')):
 assert resolve_video_id('https://v.douyin.com/abcdef/') == '123'
with patch('vx_douyin.build_opener',return_value=Redirect('https://www.douyin.com/jingxuan?modal_id=987654321')):
 assert resolve_video_id('https://v.douyin.com/abcdef/') == '987654321'
with patch('vx_douyin.build_opener',return_value=Redirect('https://example.com/video/123')):
 try: resolve_video_id('https://v.douyin.com/abcdef/')
 except ValueError: pass
 else: raise AssertionError('accepted untrusted redirect')

for video_id, cap in [('456',1080),('123',360)]:
 try: parse_detail(data,video_id,cap)
 except ValueError: pass
 else: raise AssertionError('accepted mismatched ID or unsupported resolution')

# Windows 浏览器路径探测（含 LOCALAPPDATA 用户级 Chrome 与 PATH 兜底）
with patch('vx_douyin.os.name', 'nt'), patch.dict('vx_douyin.os.environ', {'LOCALAPPDATA': r'C:\Users\demo\AppData\Local'}, clear=False), \
     patch('vx_douyin.os.path.isfile', side_effect=lambda p: p.endswith('chrome.exe') and 'demo' in p):
 assert 'demo' in browser_path() and browser_path().endswith('chrome.exe')
with patch('vx_douyin.os.name', 'nt'), patch.dict('vx_douyin.os.environ', {'LOCALAPPDATA': r'C:\Users\demo\AppData\Local'}, clear=False), \
     patch('vx_douyin.os.path.isfile', return_value=False), \
     patch('vx_douyin.shutil.which', side_effect=lambda n: r'C:\bin\msedge.exe' if n == 'msedge' else None):
 assert browser_path() == r'C:\bin\msedge.exe'

print('PASS 抖音作品 ID、短链/modal_id、早停异常、媒体域名与画质上限')
