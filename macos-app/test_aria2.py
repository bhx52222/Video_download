import json
import sys
import tempfile
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parent))
import aria2_bridge as b


class FakeProc:
    def __init__(self, polls, returncode=0):
        self._polls = list(polls)
        self.returncode = returncode

    def poll(self):
        return self._polls.pop(0) if self._polls else self.returncode

    def terminate(self):
        pass

    def wait(self, timeout=None):
        return self.returncode

    def kill(self):
        pass


class Tests(unittest.TestCase):
    def test_resolve_rejects_playlist_and_unsafe_urls(self):
        core = {'ytdlp_base': lambda u, c: ['yt-dlp']}
        bad_payloads = [
            {'_type': 'playlist', 'url': 'https://cdn.example/a.mp4'},
            {'_type': 'multi_video', 'url': 'https://cdn.example/a.mp4'},
            {'url': 'file:///tmp/test.mp4'},
            {'url': 'https://user:pass@cdn.example/a.mp4'},
            {'url': ''},
            {'requested_formats': [{'url': 'https://cdn.example/v.mp4'}, {'url': 'file:///etc/passwd'}]},
        ]
        for payload in bad_payloads:
            with patch.object(b.subprocess, 'run', return_value=SimpleNamespace(returncode=0, stdout=json.dumps(payload))):
                with self.assertRaises(RuntimeError):
                    b.resolve('https://youtube.com/watch?v=a', {}, core)

    def test_resolve_dash_pair(self):
        core = {'ytdlp_base': lambda u, c: ['yt-dlp']}
        payload = {
            'title': 'DASH Sample',
            'requested_formats': [
                {'url': 'https://cdn.example/video.mp4', 'http_headers': {'Referer': 'https://www.youtube.com/'}},
                {'url': 'https://cdn.example/audio.m4a', 'http_headers': {'Referer': 'https://www.youtube.com/'}},
            ],
        }
        with patch.object(b.subprocess, 'run', return_value=SimpleNamespace(returncode=0, stdout=json.dumps(payload))):
            streams, data = b.resolve('https://youtube.com/watch?v=a', {'max_res': 1080}, core)
        self.assertEqual(len(streams), 2)
        self.assertEqual(streams[0]['url'], 'https://cdn.example/video.mp4')
        self.assertEqual(data['title'], 'DASH Sample')

    def test_ffprobe_and_ffmpeg_prefer_vx_bin(self):
        with tempfile.TemporaryDirectory() as td:
            fp = Path(td) / ('ffprobe.exe' if b.os.name == 'nt' else 'ffprobe')
            fp.write_text('bin', encoding='utf-8')
            with patch.object(b.Path, 'is_file', autospec=True, side_effect=lambda p: p == fp), \
                 patch.dict(b.os.environ, {'VX_BIN': td}, clear=False):
                self.assertEqual(b.ffprobe_executable(), str(fp))

    def test_download_headers_and_cancel_cleanup(self):
        with tempfile.TemporaryDirectory() as td:
            fake_exe = Path(td) / 'aria2c'
            fake_exe.write_text('', encoding='utf-8')
            streams = [{
                'url': 'https://cdn.example/v.mp4',
                'headers': {'Referer': 'https://www.youtube.com/', 'User-Agent': 'Bad\r\nInjected: 1'},
            }]
            captured_opts = []

            def fake_popen(opts, **kwargs):
                captured_opts.extend(opts)
                out_dir = Path(opts[opts.index('--dir') + 1])
                (out_dir / 'video.mp4').write_bytes(b'partial')
                (out_dir / 'video.mp4.aria2').write_bytes(b'meta')
                return FakeProc([None, None], returncode=None)

            states = iter([False, True])
            with patch.object(b, 'executable', return_value=fake_exe), \
                 patch.object(b, 'resolve', return_value=(streams, {'title': 'Sample'})), \
                 patch.object(b.subprocess, 'Popen', side_effect=fake_popen):
                media, _ = b.download('https://youtube.com/watch?v=a', {'folder': td}, {}, lambda: next(states), lambda m: None)
            self.assertIsNone(media)
            self.assertIn('--no-conf', captured_opts)
            self.assertIn('--', captured_opts)
            self.assertIn('Referer: https://www.youtube.com/', captured_opts)
            self.assertFalse(any('Injected' in a for a in captured_opts))
            self.assertEqual(list((Path(td) / '.external-aria2').rglob('*')), [])

    def test_download_dash_merge_and_ffprobe(self):
        with tempfile.TemporaryDirectory() as td:
            fake_exe = Path(td) / 'aria2c'
            fake_exe.write_text('', encoding='utf-8')
            streams = [
                {'url': 'https://cdn.example/v.mp4', 'headers': {}},
                {'url': 'https://cdn.example/a.m4a', 'headers': {}},
            ]

            def fake_popen(opts, **kwargs):
                out_dir = Path(opts[opts.index('--dir') + 1])
                out_name = opts[opts.index('--out') + 1]
                (out_dir / out_name).write_bytes(b'stream-bytes')
                return FakeProc([0], returncode=0)

            def fake_run(cmd, **kwargs):
                if cmd[0] == '/bundled/ffmpeg':
                    Path(cmd[-1]).write_bytes(b'merged-mp4')
                    return SimpleNamespace(returncode=0, stdout='', stderr='')
                return SimpleNamespace(
                    returncode=0,
                    stdout=json.dumps({'streams': [{'codec_type': 'video'}], 'format': {'duration': '12.5'}}),
                )

            with patch.object(b, 'executable', return_value=fake_exe), \
                 patch.object(b, 'resolve', return_value=(streams, {'title': 'DASH OK'})), \
                 patch.object(b, 'ffmpeg_executable', return_value='/bundled/ffmpeg'), \
                 patch.object(b, 'ffprobe_executable', return_value='/bundled/ffprobe'), \
                 patch.object(b.subprocess, 'Popen', side_effect=fake_popen), \
                 patch.object(b.subprocess, 'run', side_effect=fake_run):
                media, data = b.download('https://youtube.com/watch?v=a', {'folder': td}, {}, lambda: False, lambda m: None)
            self.assertIsNotNone(media)
            self.assertTrue(media.is_file())
            self.assertEqual(data['title'], 'DASH OK')
            # 临时分离流文件在合并后应被清理
            self.assertFalse((media.parent / 'part_0.bin').exists())
            self.assertFalse((media.parent / 'part_1.bin').exists())


if __name__ == '__main__':
    unittest.main()
