"""Structured text extraction and multi-format export from SRT transcripts."""
import json
import re
from pathlib import Path

_TS_RE = re.compile(r"(\d{2}):(\d{2}):(\d{2})[,.](\d{3})")
_SENTENCE_END = ("。", "！", "？", ".", "!", "?", "；", ";")


def _parse_ts(raw):
    m = _TS_RE.fullmatch(raw.strip())
    if not m:
        return None
    h, mn, s, ms = (int(x) for x in m.groups())
    return h * 3600 + mn * 60 + s + ms / 1000.0


def fmt_clock(sec):
    sec = max(0.0, float(sec))
    total = int(sec)
    h, rem = divmod(total, 3600)
    m, s = divmod(rem, 60)
    return f"{h:02d}:{m:02d}:{s:02d}" if h else f"{m:02d}:{s:02d}"


def parse_srt(srt_path):
    """Parse an SRT file into normalized segment dicts."""
    path = Path(srt_path)
    if not path.is_file():
        return []
    raw = path.read_text(encoding="utf-8", errors="replace").lstrip("\ufeff")
    blocks = re.split(r"\r?\n\s*\r?\n", raw.strip())
    segs = []
    for block in blocks:
        lines = [ln.strip() for ln in block.splitlines() if ln.strip()]
        if len(lines) < 2:
            continue
        ts_idx = 1 if "-->" in lines[1] else (0 if "-->" in lines[0] else -1)
        if ts_idx < 0:
            continue
        parts = lines[ts_idx].split("-->")
        if len(parts) != 2:
            continue
        start = _parse_ts(parts[0])
        end = _parse_ts(parts[1])
        if start is None or end is None:
            continue
        text = " ".join(lines[ts_idx + 1 :]).strip()
        if not text:
            continue
        segs.append({
            "index": len(segs) + 1,
            "start": round(start, 3),
            "end": round(max(end, start), 3),
            "duration": round(max(0.0, end - start), 3),
            "text": text,
        })
    return segs


def _join_text(chunks):
    out = ""
    for chunk in chunks:
        c = chunk.strip()
        if not c:
            continue
        if not out:
            out = c
            continue
        # Add space between ASCII word boundaries, avoid extra space for CJK.
        if out[-1].isascii() and out[-1].isalnum() and c[0].isascii() and c[0].isalnum():
            out += " " + c
        else:
            out += c
    return out


def merge_paragraphs(segs, pause_gap=2.0, max_chars=240):
    """Group short subtitle segments into readable paragraphs preserving timestamps."""
    if not segs:
        return []
    paragraphs = []
    buf = []
    cur_start = segs[0]["start"]
    cur_end = segs[0]["end"]
    cur_len = 0

    def flush():
        nonlocal buf
        if not buf:
            return
        paragraphs.append({
            "index": len(paragraphs) + 1,
            "start": round(cur_start, 3),
            "end": round(cur_end, 3),
            "text": _join_text(buf),
        })
        buf = []

    for seg in segs:
        gap = seg["start"] - cur_end if buf else 0.0
        ends_sentence = bool(buf) and buf[-1].rstrip().endswith(_SENTENCE_END)
        should_break = bool(buf) and (
            gap >= pause_gap
            or (cur_len >= max_chars and ends_sentence)
            or cur_len >= int(max_chars * 1.4)
        )
        if should_break:
            flush()
            cur_start = seg["start"]
            cur_len = 0
        if not buf:
            cur_start = seg["start"]
        buf.append(seg["text"])
        cur_end = max(cur_end, seg["end"])
        cur_len += len(seg["text"])
    flush()
    return paragraphs


def export_text_artifacts(srt_path, outdir, meta=None, fmt="all", pause_gap=2.0, max_chars=240):
    """Export transcript.txt, transcript.md, and transcript.json under outdir/notes/.

    Returns dict of written paths and summary stats. Never modifies the source SRT.
    """
    segs = parse_srt(srt_path)
    if not segs:
        return {"files": {}, "stats": {"segments": 0, "paragraphs": 0, "chars": 0}}

    fmt = (fmt or "all").lower()
    want = {"txt", "md", "json"} if fmt == "all" else ({fmt} & {"txt", "md", "json"})
    paragraphs = merge_paragraphs(segs, pause_gap=pause_gap, max_chars=max_chars)
    total_chars = sum(len(re.sub(r"\s+", "", s["text"])) for s in segs)
    total_dur = max((s["end"] for s in segs), default=0.0)
    stats = {
        "segments": len(segs),
        "paragraphs": len(paragraphs),
        "chars": total_chars,
        "duration_sec": round(total_dur, 2),
        "chars_per_min": round(total_chars / (total_dur / 60.0), 1) if total_dur > 0 else 0.0,
    }

    notes_dir = Path(outdir) / "notes"
    notes_dir.mkdir(parents=True, exist_ok=True)
    written = {}

    if "txt" in want:
        txt_path = notes_dir / "transcript.txt"
        txt_path.write_text("\n\n".join(p["text"] for p in paragraphs) + "\n", encoding="utf-8")
        written["txt"] = str(txt_path)

    if "md" in want:
        md_path = notes_dir / "transcript.md"
        meta = meta or {}
        title = meta.get("title") or Path(outdir).name
        lines = [f"# {title}", ""]
        info = []
        if meta.get("uploader"):
            info.append(f"- 作者：{meta['uploader']}")
        if meta.get("platform"):
            info.append(f"- 平台：{meta['platform']}")
        if meta.get("source_url"):
            info.append(f"- 来源：{meta['source_url']}")
        text_meta = meta.get("text") or {}
        if text_meta.get("source") or text_meta.get("engine"):
            src_desc = " / ".join(x for x in (text_meta.get("source"), text_meta.get("engine")) if x)
            info.append(f"- 文字来源：{src_desc}")
        info.append(f"- 统计：{stats['chars']} 字 · {stats['paragraphs']} 段 · {stats['segments']} 条字幕")
        lines.extend(info)
        lines.extend(["", "## 正文", ""])
        for p in paragraphs:
            lines.append(f"**[{fmt_clock(p['start'])}]** {p['text']}")
            lines.append("")
        md_path.write_text("\n".join(lines), encoding="utf-8")
        written["md"] = str(md_path)

    if "json" in want:
        json_path = notes_dir / "transcript.json"
        payload = {
            "title": (meta or {}).get("title"),
            "source_url": (meta or {}).get("source_url"),
            "platform": (meta or {}).get("platform"),
            "stats": stats,
            "paragraphs": paragraphs,
            "segments": segs,
        }
        json_path.write_text(json.dumps(payload, ensure_ascii=False, indent=2), encoding="utf-8")
        written["json"] = str(json_path)

    return {"files": written, "stats": stats}
