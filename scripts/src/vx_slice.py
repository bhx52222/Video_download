"""Precision frame-extraction profiles and multi-mode video slicing."""
import json
import os
import re
import subprocess
from pathlib import Path

from vx_text import fmt_clock, parse_srt

FRAME_PRESETS = {
    "coarse": {"interval": 30, "scene": 0.40, "min_gap": 5.0},
    "standard": {"interval": 15, "scene": 0.30, "min_gap": 1.0},
    "fine": {"interval": 5, "scene": 0.20, "min_gap": 1.0},
    "ultra": {"interval": 2, "scene": 0.12, "min_gap": 0.5},
}


def resolve_frame_profile(precision="standard", interval=None, scene=None, min_gap=None, max_frames=None, frame_width=None):
    key = (precision or "standard").lower()
    if key not in FRAME_PRESETS:
        raise ValueError(f"不支持的抽帧精细度档位：{precision}（可选：{', '.join(FRAME_PRESETS)}）")
    base = dict(FRAME_PRESETS[key])
    if interval is not None:
        base["interval"] = max(1, int(interval))
    if scene is not None:
        base["scene"] = max(0.01, min(0.99, float(scene)))
    if min_gap is not None:
        base["min_gap"] = max(0.0, float(min_gap))
    base["precision"] = key
    base["max_frames"] = int(max_frames) if max_frames and int(max_frames) > 0 else None
    base["frame_width"] = int(frame_width) if frame_width and int(frame_width) > 0 else None
    return base


def filter_frame_timestamps(items, min_gap=1.0, max_frames=None):
    """Deduplicate (timestamp_sec, kind, path) within min_gap, preferring 'scene' frames."""
    if not items:
        return []
    ordered = sorted(items, key=lambda x: (x[0], 0 if x[1] == "scene" else 1))
    kept = []
    for ts, kind, path in ordered:
        if kept and (ts - kept[-1][0]) < min_gap:
            # Prefer scene frame over interval frame if they collide closely.
            if kept[-1][1] != "scene" and kind == "scene":
                kept[-1] = (ts, kind, path)
            continue
        kept.append((ts, kind, path))
    if max_frames and len(kept) > max_frames:
        if max_frames == 1:
            return [kept[0]]
        step = (len(kept) - 1) / (max_frames - 1)
        idxs = sorted({round(i * step) for i in range(max_frames)})
        kept = [kept[i] for i in idxs]
    return kept


def parse_timecode(text):
    """Parse SS, MM:SS, or HH:MM:SS(.ms) into seconds."""
    s = (text or "").strip()
    if not s:
        raise ValueError("空时间码")
    parts = s.split(":")
    if len(parts) > 3:
        raise ValueError(f"无效时间码：{text}")
    try:
        nums = [float(p) for p in parts]
    except ValueError as e:
        raise ValueError(f"无效时间码：{text}") from e
    if any(n < 0 for n in nums):
        raise ValueError(f"时间码不能为负：{text}")
    if len(nums) == 1:
        return nums[0]
    if len(nums) == 2:
        return nums[0] * 60 + nums[1]
    return nums[0] * 3600 + nums[1] * 60 + nums[2]


def parse_ranges(spec, duration=None):
    """Parse comma-separated 'start-end' ranges into [(start, end), ...]."""
    if not spec or not spec.strip():
        raise ValueError("请通过 --slice-ranges 提供时间段，例如 00:10-00:45,01:20-02:00")
    out = []
    for raw in re.split(r"[,，;\n]+", spec.strip()):
        token = raw.strip()
        if not token:
            continue
        if "-" not in token:
            raise ValueError(f"时间段缺少分隔符 '-'：{token}")
        left, right = token.split("-", 1)
        st = parse_timecode(left)
        en = parse_timecode(right)
        if duration is not None:
            st = min(st, duration)
            en = min(en, duration)
        if en <= st:
            raise ValueError(f"结束时间必须大于开始时间：{token}")
        out.append((round(st, 3), round(en, 3)))
    if not out:
        raise ValueError("未解析到有效切片时间段")
    return out


def plan_fixed_slices(duration, chunk_sec=60.0, overlap_sec=0.0, min_sec=3.0):
    duration = float(duration)
    chunk_sec = max(1.0, float(chunk_sec))
    overlap_sec = max(0.0, min(float(overlap_sec), chunk_sec * 0.5))
    if duration <= 0:
        return []
    step = chunk_sec - overlap_sec
    slices = []
    cur = 0.0
    while cur < duration:
        end = min(duration, cur + chunk_sec)
        if slices and (end - cur) < min_sec:
            # Merge tiny trailing tail into previous slice.
            prev_st, _ = slices[-1]
            slices[-1] = (prev_st, round(duration, 3))
            break
        slices.append((round(cur, 3), round(end, 3)))
        if end >= duration:
            break
        cur += step
    return slices


def plan_scene_slices(duration, scene_times, min_sec=5.0, max_sec=120.0):
    """Build contiguous slices from scene change timestamps with min/max duration bounds."""
    duration = float(duration)
    if duration <= 0:
        return []
    min_sec = max(1.0, float(min_sec))
    max_sec = max(min_sec, float(max_sec))
    cuts = sorted(t for t in (scene_times or []) if 0.0 < t < duration)
    boundaries = [0.0]
    for t in cuts:
        if (t - boundaries[-1]) >= min_sec and (duration - t) >= min_sec:
            boundaries.append(t)
    boundaries.append(duration)

    slices = []
    for st, en in zip(boundaries, boundaries[1:]):
        span = en - st
        if span <= max_sec:
            slices.append((round(st, 3), round(en, 3)))
        else:
            n = max(2, int((span + max_sec - 0.001) // max_sec))
            part = span / n
            for i in range(n):
                p_st = st + i * part
                p_en = en if i == n - 1 else st + (i + 1) * part
                slices.append((round(p_st, 3), round(p_en, 3)))
    return slices


def plan_subtitle_slices(segs, duration, target_sec=60.0, pause_gap=2.0, min_sec=5.0, max_sec=120.0):
    """Slice along subtitle pauses/sentence boundaries without cutting mid-sentence."""
    duration = float(duration)
    if not segs:
        return plan_fixed_slices(duration, chunk_sec=target_sec, min_sec=min_sec)
    min_sec = max(1.0, float(min_sec))
    target_sec = max(min_sec, float(target_sec))
    max_sec = max(target_sec, float(max_sec))
    pause_gap = max(0.2, float(pause_gap))

    slices = []
    cur_start = max(0.0, segs[0]["start"])
    cur_end = segs[0]["end"]
    for i, seg in enumerate(segs):
        cur_end = max(cur_end, seg["end"])
        span = cur_end - cur_start
        next_seg = segs[i + 1] if i + 1 < len(segs) else None
        gap = (next_seg["start"] - cur_end) if next_seg else 999.0
        ends_sent = seg["text"].rstrip().endswith(("。", "！", "？", ".", "!", "?"))
        should_cut = next_seg is not None and (
            (span >= target_sec and (gap >= pause_gap or ends_sent))
            or span >= max_sec
        )
        if should_cut and span >= min_sec:
            cut_at = min(duration, cur_end + min(0.25, max(0.0, gap / 2.0)))
            slices.append((round(cur_start, 3), round(cut_at, 3)))
            cur_start = max(cut_at, next_seg["start"] - min(0.15, max(0.0, gap / 2.0)))
            cur_end = next_seg["end"]
    tail_end = min(duration, max(cur_end, segs[-1]["end"]))
    if tail_end > cur_start:
        if slices and (tail_end - cur_start) < min_sec:
            prev_st, _ = slices[-1]
            slices[-1] = (prev_st, round(tail_end, 3))
        else:
            slices.append((round(cur_start, 3), round(tail_end, 3)))
    return slices


def _tool_bin(name):
    exe = f"{name}.exe" if os.name == "nt" else name
    vx_bin = os.environ.get("VX_BIN")
    if vx_bin:
        cand = Path(vx_bin) / exe
        if cand.is_file():
            return str(cand)
    return name


def probe_duration(video):
    r = subprocess.run(
        [_tool_bin("ffprobe"), "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(video)],
        capture_output=True, text=True, timeout=30,
    )
    try:
        return float((r.stdout or "").strip())
    except ValueError:
        return 0.0


def detect_scene_times(video, threshold=0.30):
    r = subprocess.run(
        [
            _tool_bin("ffmpeg"), "-v", "info", "-i", str(video),
            "-vf", f"select='gt(scene,{threshold})',showinfo",
            "-f", "null", "-",
        ],
        capture_output=True, text=True, errors="replace", timeout=300,
    )
    return [float(m.group(1)) for m in re.finditer(r"pts_time:([0-9.]+)", r.stderr or "")]


def _slug_ts(sec):
    total = int(max(0.0, sec))
    h, rem = divmod(total, 3600)
    m, s = divmod(rem, 60)
    return f"{h:02d}h{m:02d}m{s:02d}s" if h else f"{m:02d}m{s:02d}s"


def _excerpt_for_range(segs, start, end):
    if not segs:
        return ""
    texts = [s["text"] for s in segs if s["end"] > start and s["start"] < end]
    joined = " ".join(texts).strip()
    return joined[:200] + ("…" if len(joined) > 200 else "")


def slice_video(
    video,
    outdir,
    mode="none",
    *,
    ranges=None,
    chunk_sec=60.0,
    overlap_sec=0.0,
    scene_threshold=0.30,
    pause_gap=2.0,
    min_sec=5.0,
    max_sec=120.0,
    accurate=False,
    srt_path=None,
):
    """Export video clips to outdir/clips/ and write clips/clips.json."""
    mode = (mode or "none").lower()
    if mode == "none":
        return []
    if mode not in ("range", "fixed", "scene", "subtitle"):
        raise ValueError(f"不支持的切片模式：{mode}（可选：none, range, fixed, scene, subtitle）")

    video = Path(video)
    duration = probe_duration(video)
    if duration <= 0:
        raise RuntimeError("无法读取视频时长，无法执行视频切片")

    segs = parse_srt(srt_path) if srt_path and Path(srt_path).is_file() else []

    if mode == "range":
        plan = parse_ranges(ranges, duration=duration)
    elif mode == "fixed":
        plan = plan_fixed_slices(duration, chunk_sec=chunk_sec, overlap_sec=overlap_sec, min_sec=min_sec)
    elif mode == "scene":
        scenes = detect_scene_times(video, threshold=scene_threshold)
        plan = plan_scene_slices(duration, scenes, min_sec=min_sec, max_sec=max_sec)
    else:
        plan = plan_subtitle_slices(segs, duration, target_sec=chunk_sec, pause_gap=pause_gap, min_sec=min_sec, max_sec=max_sec)

    clips_dir = Path(outdir) / "clips"
    clips_dir.mkdir(parents=True, exist_ok=True)
    ffmpeg = _tool_bin("ffmpeg")
    manifest = []

    for idx, (st, en) in enumerate(plan, 1):
        span = round(max(0.1, en - st), 3)
        fname = f"clip_{idx:03d}_{_slug_ts(st)}-{_slug_ts(en)}.mp4"
        dest = clips_dir / fname
        if accurate:
            cmd = [
                ffmpeg, "-y", "-v", "error",
                "-ss", f"{st:.3f}", "-i", str(video), "-t", f"{span:.3f}",
                "-c:v", "libx264", "-preset", "veryfast", "-crf", "20",
                "-c:a", "aac", "-movflags", "+faststart", str(dest),
            ]
        else:
            cmd = [
                ffmpeg, "-y", "-v", "error",
                "-ss", f"{st:.3f}", "-i", str(video), "-t", f"{span:.3f}",
                "-c", "copy", "-avoid_negative_ts", "make_zero",
                "-movflags", "+faststart", str(dest),
            ]
        r = subprocess.run(cmd, capture_output=True, text=True, timeout=300)
        if r.returncode != 0 or not dest.is_file() or dest.stat().st_size == 0:
            raise RuntimeError(f"第 {idx} 段切片失败（{fmt_clock(st)}-{fmt_clock(en)}）：{(r.stderr or '').strip()[:200]}")
        manifest.append({
            "index": idx,
            "file": fname,
            "start": st,
            "end": en,
            "start_clock": fmt_clock(st),
            "end_clock": fmt_clock(en),
            "duration": span,
            "mode": mode,
            "accurate": bool(accurate),
            "excerpt": _excerpt_for_range(segs, st, en),
        })

    (clips_dir / "clips.json").write_text(
        json.dumps({"source": video.name, "duration": round(duration, 3), "mode": mode, "accurate": bool(accurate), "clips": manifest}, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    return manifest
