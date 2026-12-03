import json
import subprocess
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent / "src"))
from vx_text import export_text_artifacts, merge_paragraphs, parse_srt
from vx_slice import (
    filter_frame_timestamps,
    parse_ranges,
    parse_timecode,
    plan_fixed_slices,
    plan_scene_slices,
    plan_subtitle_slices,
    resolve_frame_profile,
    slice_video,
)

with tempfile.TemporaryDirectory() as td:
    root = Path(td)
    srt = root / "sample.srt"
    srt.write_text(
        "1\n00:00:00,000 --> 00:00:02,000\n大家好，欢迎来到拾影测试。\n\n"
        "2\n00:00:02,200 --> 00:00:04,500\n今天演示文字导出与视频切片。\n\n"
        "3\n00:00:07,500 --> 00:00:09,500\n停顿三秒后进入第二段内容。\n",
        encoding="utf-8",
    )

    # 1. 结构化文字解析与多格式导出
    segs = parse_srt(srt)
    assert len(segs) == 3
    paras = merge_paragraphs(segs, pause_gap=2.0, max_chars=240)
    assert len(paras) == 2
    assert "欢迎来到拾影测试" in paras[0]["text"] and "今天演示文字导出" in paras[0]["text"]
    assert "第二段内容" in paras[1]["text"]

    exp = export_text_artifacts(srt, root, meta={"title": "演示视频", "platform": "douyin", "source_url": "https://www.douyin.com/video/1"}, fmt="all")
    assert set(exp["files"].keys()) == {"txt", "md", "json"}
    assert "[00:00]" in (root / "notes/transcript.md").read_text(encoding="utf-8")
    jdata = json.loads((root / "notes/transcript.json").read_text(encoding="utf-8"))
    assert jdata["stats"]["paragraphs"] == 2 and jdata["stats"]["segments"] == 3

    # 2. 抽帧精细度档位、近邻去重（优先保留 scene 帧）与上限采样
    prof = resolve_frame_profile("fine", max_frames=20, frame_width=1280)
    assert prof["interval"] == 5 and prof["scene"] == 0.20 and prof["max_frames"] == 20 and prof["frame_width"] == 1280
    filtered = filter_frame_timestamps([(0.0, "interval", "a"), (0.4, "scene", "b"), (5.0, "interval", "c"), (10.0, "scene", "d")], min_gap=1.0, max_frames=2)
    assert len(filtered) == 2 and filtered[0][1] == "scene"

    # 3. 切片规划逻辑（时间码、range、fixed、scene、subtitle）
    assert parse_timecode("01:02:03.5") == 3723.5
    assert parse_ranges("00:01-00:04, 00:05-00:08", duration=10.0) == [(1.0, 4.0), (5.0, 8.0)]
    assert plan_fixed_slices(10.0, chunk_sec=4.0, overlap_sec=0.0, min_sec=1.0) == [(0.0, 4.0), (4.0, 8.0), (8.0, 10.0)]
    assert len(plan_scene_slices(30.0, [2.0, 10.0, 22.0], min_sec=5.0, max_sec=15.0)) == 3
    sub_plan = plan_subtitle_slices(segs, duration=10.0, target_sec=4.0, pause_gap=2.0, min_sec=2.0, max_sec=8.0)
    assert len(sub_plan) == 2

    # 4. 真实 ffmpeg 生成 6 秒视频并执行 range / fixed / subtitle 切片验收
    video = root / "demo.mp4"
    subprocess.run(
        [
            "ffmpeg", "-y", "-v", "error",
            "-f", "lavfi", "-i", "color=c=navy:s=320x240:d=6",
            "-f", "lavfi", "-i", "sine=frequency=440:duration=6",
            "-c:v", "libx264", "-g", "15", "-c:a", "aac", str(video),
        ],
        check=True,
    )
    clips_fixed = slice_video(video, root / "out_fixed", mode="fixed", chunk_sec=3.0, min_sec=1.0, srt_path=srt)
    assert len(clips_fixed) == 2
    assert (root / "out_fixed/clips/clips.json").is_file()
    for c in clips_fixed:
        assert (root / "out_fixed/clips" / c["file"]).stat().st_size > 0

    clips_range = slice_video(video, root / "out_range", mode="range", ranges="00:01-00:03,00:03-00:05", accurate=True, srt_path=srt)
    assert len(clips_range) == 2 and all(c["accurate"] for c in clips_range)

# 5. OCR 模糊去重与同轮失效 Cookie 记忆
import vx
merged = vx.merge_ocr([(0, "今天讲教培机构退费维权"), (3, "今天讲教培机构退费维权。"), (6, "今天讲教培机构退费维权！"), (10, "第二点看合同条款")])
assert len(merged) == 2 and merged[0][2].endswith("。") or merged[0][2].endswith("！")
assert merged[1][2] == "第二点看合同条款"

vx._FAILED_COOKIE_BROWSERS.clear()
calls = []
def _fake_fetch(url, browser, attempts=4):
    calls.append(browser)
    if browser == "edge":
        return None, "ERROR: Fresh cookies are needed"
    return {"id": "BV1", "title": "ok"}, None

from unittest.mock import patch
with patch.object(vx, "fetch_meta", side_effect=_fake_fetch):
    r1, _, b1 = vx.fetch_meta_multi("https://www.bilibili.com/video/BV1", "edge,chrome")
    r2, _, b2 = vx.fetch_meta_multi("https://www.bilibili.com/video/BV2", "edge,chrome")
assert r1 and r2 and b1 == "chrome" and b2 == "chrome"
# 第二条同平台任务应直接跳过已失效的 edge
assert calls == ["edge", "chrome", "chrome"], calls
vx._FAILED_COOKIE_BROWSERS.clear()

print("PASS 结构化文字导出、抽帧精细度控制、多模式真实视频切片、OCR 模糊去重与 Cookie 失效记忆")
