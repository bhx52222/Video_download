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
    def __init__(self, polls, returncode=0, on_start=None):
        self._polls = list(polls)
        self.returncode = returncode
        self.terminated = False
        self.killed = False
        if on_start:
            on_start()

    def poll(self):
        if self._polls:
            return self._polls.pop(0)
        return self.returncode

    def terminate(self):
        self.terminated = True

    def wait(self, timeout=None):
        return self.returncode

    def kill(self):
        self.killed = True


class Tests(unittest.TestCase):
    def test_resolve_rejects_playlist_and_unsafe_urls(self):
        core = {'ytdlp_base': lambda u, c: ['yt-dlp']}
        bad_payloads = [
            {'_type': 'playlist', 'url': 'https://cdn.example/a.mp4'},
            {'_type': 'multi_video', 'url': 'https://cdn.example/a.mp4'},
            {'url': 'file:///tmp/test.mp4'},
            {'url': 'https://user:pass@cdn.example/a.mp4'},
            {'url': ''},
        ]
        for payload in bad_payloads:
            with patch.object(b.subprocess, 'run', return_value=SimpleNamespace(returncode=0, stdout=json.dumps(payload))):
                with self.assertRaises(RuntimeError):
                    b.resolve('https://youtube.com/watch?v=a', {}, core)

    def test_resolve_failure_and_bad_json(self):
        core = {'ytdlp_base': lambda u, c: ['yt-dlp']}
        with patch.object(b.subprocess, 'run', return_value=SimpleNamespace(returncode=1, stdout='')):
            with self.assertRaises(RuntimeError):
                b.resolve('https://youtube.com/watch?v=a', {}, core)
        with patch.object(b.subprocess, 'run', return_value=SimpleNamespace(returncode=0, stdout='not-json')):
            with self.assertRaises(RuntimeError):
                b.resolve('https://youtube.com/watch?v=a', {}, core)

    def test_ffprobe_prefers_vx_bin_when_no_local_tools(self):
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
            meta = {
                'title': 'Sample',
                'http_headers': {
                    'Referer': 'https://www.youtube.com/',
                    'User-Agent': 'Bad\r\nInjected: 1',
                },
            }
            captured_opts = []

            def fake_popen(opts, **kwargs):
                captured_opts.extend(opts)
                out_dir = Path(opts[opts.index('--dir') + 1])
                (out_dir / 'video.mp4').write_bytes(b'partial')
                (out_dir / 'video.mp4.aria2').write_bytes(b'meta')
                return FakeProc([None, None], returncode=None)

            states = iter([False, True])
            with patch.object(b, 'executable', return_value=fake_exe), \
                 patch.object(b, 'resolve', return_value=('https://cdn.example/v.mp4', meta)), \
                 patch.object(b.subprocess, 'Popen', side_effect=fake_popen):
                media, _ = b.download('https://youtube.com/watch?v=a', {'folder': td}, {}, lambda: next(states), lambda m: None)
            self.assertIsNone(media)
            self.assertIn('--no-conf', captured_opts)
            self.assertIn('--', captured_opts)
            self.assertIn('Referer: https://www.youtube.com/', captured_opts)
            self.assertFalse(any('Injected' in a for a in captured_opts))
            # 取消后临时文件和目录应被清理
            self.assertEqual(list((Path(td) / '.external-aria2').rglob('*')), [])

    def test_download_success_with_ffprobe(self):
        with tempfile.TemporaryDirectory() as td:
            fake_exe = Path(td) / 'aria2c'
            fake_exe.write_text('', encoding='utf-8')

            def fake_popen(opts, **kwargs):
                out_dir = Path(opts[opts.index('--dir') + 1])
                (out_dir / 'video.mp4').write_bytes(b'fake-mp4')
                return FakeProc([0], returncode=0)

            probe_ok = SimpleNamespace(
                returncode=0,
                stdout=json.dumps({'streams': [{'codec_type': 'video'}], 'format': {'duration': '12.5'}}),
            )
            with patch.object(b, 'executable', return_value=fake_exe), \
                 patch.object(b, 'resolve', return_value=('https://cdn.example/v.mp4', {'title': 'OK'})), \
                 patch.object(b, 'ffprobe_executable', return_value='/bundled/ffprobe'), \
                 patch.object(b.subprocess, 'Popen', side_effect=fake_popen), \
                 patch.object(b.subprocess, 'run', return_value=probe_ok) as run_mock:
                media, data = b.download('https://youtube.com/watch?v=a', {'folder': td}, {}, lambda: False, lambda m: None)
            self.assertIsNotNone(media)
            self.assertTrue(media.is_file())
            self.assertEqual(data['title'], 'OK')
            self.assertEqual(run_mock.call_args.args[0][0], '/bundled/ffprobe')


if __name__ == '__main__':
    unittest.main()
