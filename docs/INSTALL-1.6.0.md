# 拾影 1.6.0 一体化安装包

此说明对应当前 1.6.0 安装包。最终验收状态见 `RELEASE-1.6.0.md`。

## Windows

下载 `Shiying-1.6.0-Windows-x64-Setup.exe`，双击安装，然后从开始菜单打开“拾影视频下载器”。安装到当前用户目录，不要求手动安装 Python、FFmpeg、Go 或配置 PATH。安装器包含程序、Python、下载工具、音视频处理工具和识别依赖。

默认程序目录：`%LOCALAPPDATA%\Programs\Shiying`。默认视频目录：`%USERPROFILE%\VideoExtract`，可在界面更改。模型和运行数据：`%LOCALAPPDATA%\Shiying`。卸载程序不会主动删除媒体库或用户模型。

Windows 包为 x64。Windows 11 ARM64 使用系统的 x64 兼容运行能力，必须以虚拟机实测为准，不能只根据架构设置判断兼容。

## macOS

下载 `Shiying-1.6.0-macOS-arm64.zip`，解压后将完整 App 拖入“应用程序”，再打开。面向 Apple Silicon；不是 Intel 通用包。不要拆开 App 内部文件。

运行环境放在 App 内，无需安装 Homebrew 或准备 `~/.vx`。默认媒体库为 `~/VideoExtract`，模型和数据保存在 `~/Library/Application Support/拾影`。开发机打包过程使用的工具不等于使用者需要配置的环境。

### 命令行和 Agent 调用

使用 `scripts/shiying-cli` 调用独立包内的 Python、内核和下载工具。不要用旧的 `~/.vx/venv/bin/python scripts/src/vx.py` 代替独立包入口。入口优先查找“应用程序”中的 1.6.0 独立版（向下兼容 1.5.1），再查找仓库 `outputs/`；App 放在其他位置时设置 `SHIYING_APP` 为完整 `.app` 路径。

```sh
sh scripts/shiying-cli --runtime-info
sh scripts/shiying-cli '作品链接' --lib '媒体保存目录' --no-frames
```

在维护旧命令的开发机上，可将此启动脚本复制为 `~/.local/bin/shiying` 和 `~/.vx/bin/vx`。将它命名为 `yt-dlp` 时会转调独立包的下载模块，适合替换指向已删除 Python 的旧用户级入口；安装前应备份原文件。此兼容入口不修改 App 内容，也不需要修改 Homebrew 安装。

## 首次使用

先选“仅下载”，粘贴一个作品链接并开始。主页、推荐页不能当成单个作品链接。需要登录的平台可能仍需要浏览器登录态；这是网站访问条件，不属于运行环境安装。

选择转写时，语音模型首次使用联网自动下载，之后使用本地缓存。当前一体化包包含识别代码和依赖，但不是“所有模型都预置、首次完全离线”的版本。首次模型下载可能较大、较慢。

Mac 使用系统 Vision OCR、FunASR 和 parakeet-mlx。Windows 使用 RapidOCR、FunASR 和 faster-whisper；输出结果可能有所不同。

## 外部下载器

Mac 的 Downie 4 为可选商业软件，未包含其安装包或许可证；不安装也可正常使用内核下载和本地视频处理。

Windows 已内置免费 `aria2`，无需额外安装或授权第三方下载器。拾影先解析可用的单文件媒体地址，再交给 `aria2` 传输并校验；若页面地址解析本身失败或站点仅提供分离流，不会误报成功。

视频号无分享链接采集仍是试验功能；需要页面桥接等条件，安装 App 本身不代表真实采集已通过。不会自动修改代理、系统证书或登录态。

## 签名与反馈

当前测试包未完成 Apple 公证或 Windows 发布者签名，系统可能提示无法验证发布者。只使用本仓库提供的产物并核对 SHA-256。反馈时提供系统版本、选择的模式和日志；不要公开 Cookie 或账户凭据。
