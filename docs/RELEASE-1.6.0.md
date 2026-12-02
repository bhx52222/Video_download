# 拾影 1.6.0 发布说明

本版在 1.5.1 独立运行环境的基础上，整合了**播放列表 / 合集下载**、**抖音独立浏览器备用解析（含短链与精选 `modal_id`）**，并将 Windows 备用下载器由 IDM 替换为免费内置 `aria2`。

## 主要改动

### 1. 播放列表 / 合集下载
- macOS App 与命令行增加播放列表 / 合集识别与下载（支持只下当前一条、整表下载、勾选部分、序号命名、列表总表和断点续跑），用法见 [使用说明](USAGE.md)。
- 列表任务由内核统一调度，不会误转交外部下载器。

### 2. 抖音独立浏览器备用解析与短链修复
- 新增 `vx_douyin.py`：常规 yt-dlp 解析遇 403 等失败时，启动独立无头 Chromium（Chrome / Edge）临时会话获取作品详情与直链，不读取已登录浏览器 Cookie。
- 支持标准作品链接、分享短链（`v.douyin.com` 安全展开）、`m.douyin.com`、`/note/<id>` 及精选/主页 `?modal_id=<id>`。
- 修复竖屏视频按短边筛选画质上限。
- 补全 Windows 多路径浏览器探测（含用户级 `%LOCALAPPDATA%` Chrome/Edge），并在作品不可访问或图文无视频流时提前中止等待。
- Windows 界面新增「抖音直连（代理不可用时）」选项，仅对本次抖音请求生效，不修改系统代理。

### 3. Windows 免费内置 `aria2`（支持 YouTube DASH 混流）与播放列表弹窗
- Windows 端以内置 `aria2` 替代 IDM，移除废弃 `idm_bridge.py` / `test_idm.py`。
- `aria2_bridge.py` 支持单文件与 YouTube DASH 分离流（视频轨 + 音频轨分别下载后调用包内 `ffmpeg` 无损混流），优先使用包内 `ffprobe` 校验媒体，取消或失败自动清理临时文件，导入成功后释放 `.external-aria2` 临时视频副本。
- Windows 界面 (`Shiying.cs`) 补齐播放列表/合集探测与勾选弹窗，并对齐 macOS 新增抽帧精度与视频切片下拉。

### 4. 统一短网址、结构化文字导出与精细化视频切片
- **统一短网址**（`vx_shortlink.py`）：全平台短链（`b23.tv`、`v.douyin.com`、`xhslink.com`、`t.cn`、`v.kuaishou.com`、`youtu.be`、`vt/vm.tiktok.com`）白名单安全展开与规范化，防恶意跳转与 SSRF；抖音备用解析新增多 CDN 候选容错重试；macOS 界面补齐「抖音直连（代理不可用时）」选项。
- **结构化文字导出**（`vx_text.py`）：在保留原始 `subs/transcript.srt` 基础上，自动产出自然分段 `notes/transcript.txt`、带元数据与时间戳的 `notes/transcript.md` 和结构化 `notes/transcript.json`（可通过 `--text-format` 控制）。
- **精细化抽帧与视频切片**（`vx_slice.py`）：抽帧新增 4 档精细度预设（`coarse` 30s / `standard` 15s / `fine` 5s / `ultra` 2s）、最小间隔去重、最大帧数与缩放宽度；新增 4 种视频切片模式（`range` 指定时间段、`fixed` 定长、`scene` 场景分镜、`subtitle` 字幕语义停顿），支持无损快切与 `--slice-accurate` 帧级重编码，输出 `clips/*.mp4` 与 `clips/clips.json`。

## 验证状态

### 自动化与主源码回归（2026-12-02）
- 统一测试入口 `python3 scripts/run_tests.py` 全量通过：涵盖 18 项 Python 回归测试（含 `test_shortlink.py`、`test_text_and_slice.py`、`test_douyin.py`、`test_aria2.py`、`test_playlist.py`、`test_app.py` 等）、`macos-app/check_backend.py` 17 个核心文件逐字节哈希校验，以及 Swift `test_links.swift` 编译运行测试。
- Swift 编译零警告（已清理 `App.swift` 未使用变量）。

### 历史实测记录（沿用 1.5.1 及 11–12 月实测）
- **播放列表（2026-11-04）**：YouTube 10 条列表整表、勾选、续跑与单条链接真实下载通过；B 站合集（61 条）与分P（2 条）清单识别通过，**尚未完成 B 站列表真实下载验收**；App 选择窗口经程序驱动检查，尚未人工点按验收。
- **抖音解析（2026-11-30 ~ 12-01）**：Mac 独立版完成标准链接（`7713630327713474402`）与分享短链（`7714171723537850347`）真实下载与全片音画解码；Windows 11 ARM 虚拟机完成直连公开作品（`7713695795840634121`）下载。
- **1.6.0 双端安装包状态**：
  - **macOS `1.6.0` 独立版（2026-12-02 已完成）**：已完整重建 `outputs/拾影视频下载器-1.6.0独立版.app`，通过 `verify_macos.py`（新 HOME、受限 PATH、本地视频处理与全片解码、Mach-O 外部路径审计）、`codesign --verify --deep --strict` 严格签名检查及 `scripts/shiying-cli --runtime-info` 验证。
  - **Windows `1.6.0` 安装包（待构建）**：源码已同步（含短链、`modal_id`、多路径浏览器探测与 `aria2` 清理），**尚未重新构建与实机验收**，需合入 `main` 触发 GitHub Actions 或在 Windows VM 构建验收后再发布 Release。

## 使用及限制

见 [安装说明](INSTALL-1.6.0.md)。无需另外安装 Python、FFmpeg 或配置 `~/.vx`；转写模型首次使用联网下载。

- macOS 14+、Apple Silicon；Windows x64 安装包，Windows 11 ARM64 通过 x64 兼容层运行。
- 当前为公开测试版，Mac 本地签名未公证；Windows 未进行发布者签名。
- Downie 4 需用户自行安装授权，未打包。`aria2` 仅适用于可解析出单文件 HTTP 地址的样本，YouTube 分离流（DASH）尚未通过真实平台端到端验收。
- 视频号无链接卡片采集、真实中文转写和全平台完整回归仍未完成。
- 本版不修改代理、系统证书、登录态或用户媒体库。

第三方组件按各自许可使用，见 [第三方来源](../THIRD_PARTY_NOTICES.md)。项目整包不是无附加条件的 MIT；视频号连接组件包含 Commons Clause。
