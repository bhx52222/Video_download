import AppKit

struct AppTheme {
    let id: String
    let title: String
    let isDark: Bool
    let windowBg: NSColor
    let cardBg: NSColor
    let cardBorder: NSColor
    let inputBg: NSColor
    let accent: NSColor
    let danger: NSColor
    let titleText: NSColor
    let bodyText: NSColor
    let mutedText: NSColor
    let logText: NSColor

    static func hex(_ v: Int, alpha: CGFloat = 1.0) -> NSColor {
        NSColor(
            red: CGFloat((v >> 16) & 0xFF) / 255.0,
            green: CGFloat((v >> 8) & 0xFF) / 255.0,
            blue: CGFloat(v & 0xFF) / 255.0,
            alpha: alpha
        )
    }

    static let all: [AppTheme] = [
        AppTheme(
            id: "green-red",
            title: "绿红 · 霓虹",
            isDark: true,
            windowBg: hex(0x0B1110),
            cardBg: hex(0x111A18),
            cardBorder: hex(0x10B981, alpha: 0.35),
            inputBg: hex(0x090E0D),
            accent: hex(0x10B981),
            danger: hex(0xEF4444),
            titleText: hex(0xECFDF5),
            bodyText: hex(0xD1FAE5),
            mutedText: hex(0x6EE7B7, alpha: 0.72),
            logText: hex(0xA7F3D0)
        ),
        AppTheme(
            id: "cyber-blue",
            title: "青蓝 · 深空",
            isDark: true,
            windowBg: hex(0x0A0F1A),
            cardBg: hex(0x111827),
            cardBorder: hex(0x06B6D4, alpha: 0.35),
            inputBg: hex(0x070B14),
            accent: hex(0x06B6D4),
            danger: hex(0xF43F5E),
            titleText: hex(0xECFEFF),
            bodyText: hex(0xCFFAFE),
            mutedText: hex(0x67E8F9, alpha: 0.72),
            logText: hex(0xA5F3FC)
        ),
        AppTheme(
            id: "aurora-purple",
            title: "紫金 · 极光",
            isDark: true,
            windowBg: hex(0x100B18),
            cardBg: hex(0x191226),
            cardBorder: hex(0xA855F7, alpha: 0.38),
            inputBg: hex(0x0B0712),
            accent: hex(0xA855F7),
            danger: hex(0xF59E0B),
            titleText: hex(0xFAF5FF),
            bodyText: hex(0xE9D5FF),
            mutedText: hex(0xC084FC, alpha: 0.75),
            logText: hex(0xDDD6FE)
        ),
        AppTheme(
            id: "clean-light",
            title: "素白 · 极简",
            isDark: false,
            windowBg: hex(0xF4F6F5),
            cardBg: hex(0xFFFFFF),
            cardBorder: hex(0x059669, alpha: 0.25),
            inputBg: hex(0xFAFAFA),
            accent: hex(0x059669),
            danger: hex(0xDC2626),
            titleText: hex(0x111827),
            bodyText: hex(0x1F2937),
            mutedText: hex(0x4B5563),
            logText: hex(0x111827)
        ),
    ]

    static func byId(_ id: String?) -> AppTheme {
        all.first(where: { $0.id == id }) ?? all[0]
    }
}

final class AppDelegate: NSObject, NSApplicationDelegate, NSWindowDelegate {
    var window: NSWindow!
    let input = NSTextView(), logView = NSTextView()
    let themePicker = NSPopUpButton()
    let cookie = NSPopUpButton(), language = NSPopUpButton(), quality = NSPopUpButton()
    let youtubeBackend = NSPopUpButton(), framePrecision = NSPopUpButton(), sliceMode = NSPopUpButton()
    var wxPanel: WxPanel?
    var handoffToken = ""

    // 核心独立功能开关（全不勾 = 仅下载）
    let optText = NSButton(checkboxWithTitle: "提取文字（字幕 / 转写 → TXT / MD / JSON）", target: nil, action: nil)
    let optOcr = NSButton(checkboxWithTitle: "抽帧与画面 OCR 互校", target: nil, action: nil)
    let optSlice = NSButton(checkboxWithTitle: "视频切片（导出 MP4 片段）", target: nil, action: nil)
    let modeSummary = NSTextField(labelWithString: "当前模式：仅下载")

    // 高级与平台选项（默认折叠）
    let advToggle = NSButton(title: "▸ 高级与平台选项", target: nil, action: nil)
    let advCard = NSView()
    var advExpanded = false
    let youtubeCookies = NSButton(checkboxWithTitle: "YouTube 优先使用登录态", target: nil, action: nil)
    let douyinDirect = NSButton(checkboxWithTitle: "抖音直连（绕过代理）", target: nil, action: nil)
    let noteToVideo = NSButton(checkboxWithTitle: "抖音图文合成 MP4", target: nil, action: nil)
    let fallback = NSButton(checkboxWithTitle: "TikTok 备用解析 (TikWM)", target: nil, action: nil)
    let force = NSButton(checkboxWithTitle: "重跑文字 / 抽帧 / 切片", target: nil, action: nil)
    let redownload = NSButton(checkboxWithTitle: "重下视频（旧文件备份）", target: nil, action: nil)
    let collect = NSButton(checkboxWithTitle: "监听剪贴板", target: nil, action: nil)

    var clipboardTimer: Timer?
    var clipboardChange = 0
    let folderLabel = NSTextField(labelWithString: "")
    let statusDot = NSView()
    let status = NSTextField(labelWithString: "准备就绪")
    let start = NSButton(title: "开始下载", target: nil, action: nil)
    let cancel = NSButton(title: "取消任务", target: nil, action: nil)
    let progress = NSProgressIndicator()

    // 主题样式收集引用
    var styledCards: [NSView] = []
    var titleLabels: [NSTextField] = []
    var bodyLabels: [NSTextField] = []
    var mutedLabels: [NSTextField] = []
    var badgeView = NSView()
    var currentTheme: AppTheme = AppTheme.byId(UserDefaults.standard.string(forKey: "appTheme"))

    var folder = FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent("VideoExtract")
    var task: Process?
    var outputPipe: Pipe?
    var cancelRequested = false
    var pendingOutput = Data()
    var probing = false
    var probeResult = ""
    static let playlistMarker = "@@VX_PLAYLISTS@@"

    func label(_ text: String, size: CGFloat = 13, bold: Bool = false, muted: Bool = false, isTitle: Bool = false) -> NSTextField {
        let v = NSTextField(labelWithString: text)
        v.font = bold ? .systemFont(ofSize: size, weight: .semibold) : .systemFont(ofSize: size)
        v.lineBreakMode = .byTruncatingMiddle
        if isTitle { titleLabels.append(v) }
        else if muted { mutedLabels.append(v) }
        else { bodyLabels.append(v) }
        return v
    }

    func row(_ views: [NSView], spacing: CGFloat = 10) -> NSStackView {
        let s = NSStackView(views: views)
        s.orientation = .horizontal
        s.spacing = spacing
        s.alignment = .centerY
        return s
    }

    func spacer() -> NSView {
        let v = NSView()
        v.setContentHuggingPriority(.defaultLow, for: .horizontal)
        v.setContentCompressionResistancePriority(.defaultLow, for: .horizontal)
        return v
    }

    func button(_ title: String, _ action: Selector) -> NSButton {
        let b = NSButton(title: title, target: self, action: action)
        b.bezelStyle = .rounded
        return b
    }

    func makeCard(_ content: NSView) -> NSView {
        let card = NSView()
        card.wantsLayer = true
        card.layer?.cornerRadius = 10
        card.layer?.borderWidth = 1
        card.translatesAutoresizingMaskIntoConstraints = false
        content.translatesAutoresizingMaskIntoConstraints = false
        card.addSubview(content)
        NSLayoutConstraint.activate([
            content.leadingAnchor.constraint(equalTo: card.leadingAnchor, constant: 14),
            content.trailingAnchor.constraint(equalTo: card.trailingAnchor, constant: -14),
            content.topAnchor.constraint(equalTo: card.topAnchor, constant: 12),
            content.bottomAnchor.constraint(equalTo: card.bottomAnchor, constant: -12),
        ])
        styledCards.append(card)
        return card
    }

    func scroll(_ text: NSTextView, editable: Bool, height: CGFloat) -> NSScrollView {
        let s = NSScrollView()
        s.hasVerticalScroller = true
        s.borderType = .noBorder
        s.wantsLayer = true
        s.layer?.cornerRadius = 8
        s.layer?.borderWidth = 1
        s.drawsBackground = true
        text.isEditable = editable
        text.isRichText = false
        text.isAutomaticQuoteSubstitutionEnabled = false
        text.isAutomaticDashSubstitutionEnabled = false
        text.font = .monospacedSystemFont(ofSize: 12, weight: .regular)
        text.textContainerInset = NSSize(width: 12, height: 10)
        text.autoresizingMask = [.width]
        text.isVerticallyResizable = true
        text.isHorizontallyResizable = false
        text.textContainer?.widthTracksTextView = true
        s.documentView = text
        s.heightAnchor.constraint(equalToConstant: height).isActive = true
        styledCards.append(s)
        return s
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        if let saved = UserDefaults.standard.string(forKey: "outputFolder") {
            folder = URL(fileURLWithPath: saved)
        }
        window = NSWindow(
            contentRect: NSRect(x: 0, y: 0, width: 880, height: 790),
            styleMask: [.titled, .closable, .miniaturizable, .resizable],
            backing: .buffered,
            defer: false
        )
        window.title = "拾影 · 视频下载器 1.6.0"
        window.minSize = NSSize(width: 780, height: 740)
        window.delegate = self
        window.contentView?.wantsLayer = true

        let root = NSStackView()
        root.orientation = .vertical
        root.alignment = .leading
        root.spacing = 12
        root.translatesAutoresizingMaskIntoConstraints = false
        window.contentView!.addSubview(root)
        NSLayoutConstraint.activate([
            root.leadingAnchor.constraint(equalTo: window.contentView!.leadingAnchor, constant: 22),
            root.trailingAnchor.constraint(equalTo: window.contentView!.trailingAnchor, constant: -22),
            root.topAnchor.constraint(equalTo: window.contentView!.topAnchor, constant: 18),
            root.bottomAnchor.constraint(lessThanOrEqualTo: window.contentView!.bottomAnchor, constant: -16),
        ])

        // 顶部品牌栏 + 皮肤切换
        badgeView.wantsLayer = true
        badgeView.layer?.cornerRadius = 5
        badgeView.translatesAutoresizingMaskIntoConstraints = false
        NSLayoutConstraint.activate([
            badgeView.widthAnchor.constraint(equalToConstant: 10),
            badgeView.heightAnchor.constraint(equalToConstant: 28),
        ])
        let title = label("拾影", size: 26, bold: true, isTitle: true)
        let subtitle = label("把视频存下来，把内容留下来。", size: 13, muted: true)
        themePicker.addItems(withTitles: AppTheme.all.map { $0.title })
        if let idx = AppTheme.all.firstIndex(where: { $0.id == currentTheme.id }) {
            themePicker.selectItem(at: idx)
        }
        themePicker.target = self
        themePicker.action = #selector(changeTheme)
        let headerRow = row([badgeView, title, subtitle, spacer(), label("皮肤", size: 12, muted: true), themePicker])
        root.addArrangedSubview(headerRow)

        // 输入区卡片
        let inputScroll = scroll(input, editable: true, height: 102)
        collect.target = self
        collect.action = #selector(toggleCollection)
        let inputToolbar = row([
            button("粘贴链接", #selector(pasteLinks)),
            button("添加本地视频", #selector(addFiles)),
            button("清空输入", #selector(clearInput)),
            collect,
            spacer(),
            button("平台与帮助", #selector(help)),
        ])
        let inputStack = NSStackView(views: [
            label("粘贴视频、播放列表、短链接或文章链接（支持多行批量），也可添加本地视频。", size: 12, muted: true),
            inputScroll,
            inputToolbar,
        ])
        inputStack.orientation = .vertical
        inputStack.alignment = .leading
        inputStack.spacing = 8
        inputScroll.widthAnchor.constraint(equalTo: inputStack.widthAnchor).isActive = true
        inputToolbar.widthAnchor.constraint(equalTo: inputStack.widthAnchor).isActive = true
        let inputCard = makeCard(inputStack)
        root.addArrangedSubview(inputCard)

        // 核心任务卡片（全不勾 = 仅下载）
        quality.addItems(withTitles: ["1080p", "720p", "2160p / 4K"])
        language.addItems(withTitles: ["自动语种", "中文", "英文"])
        framePrecision.addItems(withTitles: ["标准抽帧 (15s)", "粗略抽帧 (30s)", "精细抽帧 (5s)", "超精细 (2s)"])
        sliceMode.addItems(withTitles: ["定长切片 (60s)", "按场景分镜切片", "按字幕语义切片"])

        for cb in [optText, optOcr, optSlice] {
            cb.target = self
            cb.action = #selector(syncTaskControls)
        }
        sliceMode.target = self
        sliceMode.action = #selector(syncTaskControls)
        modeSummary.font = .systemFont(ofSize: 12, weight: .semibold)

        let coreHeader = row([label("核心任务", size: 13, bold: true, isTitle: true), label("（以下附加项全不勾 = 仅下载）", size: 12, muted: true), spacer(), modeSummary])
        let coreBase = row([label("画质上限", size: 12, muted: true), quality])
        let coreText = row([optText, spacer(), label("语种", size: 12, muted: true), language])
        let coreOcr = row([optOcr, spacer(), label("抽帧精度", size: 12, muted: true), framePrecision])
        let coreSlice = row([optSlice, spacer(), label("切片方式", size: 12, muted: true), sliceMode])
        let coreStack = NSStackView(views: [coreHeader, coreBase, coreText, coreOcr, coreSlice])
        coreStack.orientation = .vertical
        coreStack.alignment = .leading
        coreStack.spacing = 8
        for r in [coreHeader, coreText, coreOcr, coreSlice] {
            r.widthAnchor.constraint(equalTo: coreStack.widthAnchor).isActive = true
        }
        let coreCard = makeCard(coreStack)
        root.addArrangedSubview(coreCard)

        // 可折叠：高级与平台选项（默认收起）
        advToggle.bezelStyle = .recessed
        advToggle.isBordered = false
        advToggle.font = .systemFont(ofSize: 13, weight: .semibold)
        advToggle.target = self
        advToggle.action = #selector(toggleAdvanced)
        root.addArrangedSubview(advToggle)

        cookie.addItems(withTitles: ["Edge → Chrome", "Chrome → Edge", "仅 Edge", "仅 Chrome", "不使用 Cookie"])
        youtubeBackend.addItems(withTitles: ["内核下载", "失败后用 Downie 4", "直接用 Downie 4"])
        let advRow1 = row([label("登录浏览器", size: 12, muted: true), cookie, force, redownload])
        let advRow2 = row([label("YouTube", size: 12, muted: true), youtubeBackend, youtubeCookies])
        let advRow3 = row([label("抖音 / TikTok", size: 12, muted: true), douyinDirect, noteToVideo, fallback])
        let advRow4 = row([label("微信视频号", size: 12, muted: true), button("打开视频号采集窗口（试验）…", #selector(showWx)), label("需分享链接与元宝登录态", size: 11, muted: true)])
        let advStack = NSStackView(views: [advRow1, advRow2, advRow3, advRow4])
        advStack.orientation = .vertical
        advStack.alignment = .leading
        advStack.spacing = 8
        advCard.wantsLayer = true
        advCard.layer?.cornerRadius = 10
        advCard.layer?.borderWidth = 1
        advCard.translatesAutoresizingMaskIntoConstraints = false
        advStack.translatesAutoresizingMaskIntoConstraints = false
        advCard.addSubview(advStack)
        NSLayoutConstraint.activate([
            advStack.leadingAnchor.constraint(equalTo: advCard.leadingAnchor, constant: 14),
            advStack.trailingAnchor.constraint(equalTo: advCard.trailingAnchor, constant: -14),
            advStack.topAnchor.constraint(equalTo: advCard.topAnchor, constant: 10),
            advStack.bottomAnchor.constraint(equalTo: advCard.bottomAnchor, constant: -10),
        ])
        styledCards.append(advCard)
        advCard.isHidden = true
        root.addArrangedSubview(advCard)

        // 保存目录 + 操作栏
        folderLabel.stringValue = folder.path
        folderLabel.lineBreakMode = .byTruncatingMiddle
        bodyLabels.append(folderLabel)
        let folderRow = row([label("保存到", size: 12, muted: true), folderLabel, button("更改…", #selector(chooseFolder)), button("打开目录", #selector(openFolder))])
        folderLabel.setContentCompressionResistancePriority(.defaultLow, for: .horizontal)
        root.addArrangedSubview(folderRow)

        start.target = self
        start.action = #selector(runTask)
        start.bezelStyle = .rounded
        start.keyEquivalent = "\r"
        cancel.target = self
        cancel.action = #selector(cancelTask)
        cancel.bezelStyle = .rounded
        cancel.isEnabled = false
        progress.style = .spinning
        progress.controlSize = .small
        progress.isDisplayedWhenStopped = false
        statusDot.wantsLayer = true
        statusDot.layer?.cornerRadius = 4
        statusDot.translatesAutoresizingMaskIntoConstraints = false
        NSLayoutConstraint.activate([
            statusDot.widthAnchor.constraint(equalToConstant: 8),
            statusDot.heightAnchor.constraint(equalToConstant: 8),
        ])
        bodyLabels.append(status)
        let actionRow = row([start, cancel, progress, statusDot, status, spacer(), label("本机处理 · 独立运行环境", size: 11, muted: true)])
        root.addArrangedSubview(actionRow)

        // 日志终端区
        let logScroll = scroll(logView, editable: false, height: 185)
        root.addArrangedSubview(logScroll)

        for v in [headerRow, inputCard, coreCard, advCard, folderRow, actionRow, logScroll] {
            v.widthAnchor.constraint(equalTo: root.widthAnchor).isActive = true
        }

        // 菜单栏
        let menu = NSMenu()
        let appItem = NSMenuItem()
        menu.addItem(appItem)
        let appMenu = NSMenu()
        appItem.submenu = appMenu
        appMenu.addItem(withTitle: "关于拾影", action: #selector(about), keyEquivalent: "").target = self
        appMenu.addItem(.separator())
        appMenu.addItem(withTitle: "退出拾影", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        let editItem = NSMenuItem()
        editItem.title = "编辑"
        menu.addItem(editItem)
        let edit = NSMenu(title: "编辑")
        editItem.submenu = edit
        for (name, action, key) in [("撤销", "undo:", "z"), ("剪切", "cut:", "x"), ("复制", "copy:", "c"), ("粘贴", "paste:", "v"), ("全选", "selectAll:", "a")] {
            edit.addItem(withTitle: name, action: Selector(action), keyEquivalent: key)
        }
        NSApp.mainMenu = menu

        syncTaskControls()
        applyTheme(currentTheme)
        window.center()
        window.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
        append("准备就绪：粘贴链接后点击「开始下载」。\n不勾选附加任务即执行快速「仅下载」；展开「高级与平台选项」可调整平台排障与视频号采集。\n")
    }

    @objc func changeTheme() {
        let idx = themePicker.indexOfSelectedItem
        guard idx >= 0 && idx < AppTheme.all.count else { return }
        currentTheme = AppTheme.all[idx]
        UserDefaults.standard.set(currentTheme.id, forKey: "appTheme")
        applyTheme(currentTheme)
    }

    func applyTheme(_ t: AppTheme) {
        window.appearance = NSAppearance(named: t.isDark ? .darkAqua : .aqua)
        window.backgroundColor = t.windowBg
        window.contentView?.layer?.backgroundColor = t.windowBg.cgColor
        badgeView.layer?.backgroundColor = t.accent.cgColor
        for card in styledCards {
            if let sv = card as? NSScrollView {
                sv.backgroundColor = t.inputBg
                sv.layer?.backgroundColor = t.inputBg.cgColor
                sv.layer?.borderColor = t.cardBorder.cgColor
            } else {
                card.layer?.backgroundColor = t.cardBg.cgColor
                card.layer?.borderColor = t.cardBorder.cgColor
            }
        }
        input.backgroundColor = t.inputBg
        input.textColor = t.bodyText
        input.insertionPointColor = t.accent
        logView.backgroundColor = t.inputBg
        logView.textColor = t.logText
        for l in titleLabels { l.textColor = t.titleText }
        for l in bodyLabels { l.textColor = t.bodyText }
        for l in mutedLabels { l.textColor = t.mutedText }
        modeSummary.textColor = t.accent
        advToggle.contentTintColor = t.accent
        start.bezelColor = t.accent
        cancel.bezelColor = t.danger
        statusDot.layer?.backgroundColor = (task == nil ? t.accent : t.danger).cgColor
    }

    @objc func toggleAdvanced() {
        advExpanded.toggle()
        advCard.isHidden = !advExpanded
        advToggle.title = advExpanded ? "▾ 高级与平台选项" : "▸ 高级与平台选项"
    }

    @objc func syncTaskControls() {
        // 勾选 OCR 或 字幕语义切片时自动联动开启提取文字
        if optOcr.state == .on && optText.state == .off {
            optText.state = .on
        }
        if optSlice.state == .on && sliceMode.indexOfSelectedItem == 2 && optText.state == .off {
            optText.state = .on
        }
        language.isEnabled = (optText.state == .on)
        framePrecision.isEnabled = (optOcr.state == .on)
        sliceMode.isEnabled = (optSlice.state == .on)

        var parts: [String] = []
        if optText.state == .on { parts.append("提取文字") }
        if optOcr.state == .on { parts.append("OCR 互校") }
        if optSlice.state == .on { parts.append("视频切片") }
        modeSummary.stringValue = parts.isEmpty ? "当前模式：仅下载" : "当前模式：下载 + " + parts.joined(separator: " + ")
    }

    func consume(_ data: Data, final: Bool = false) {
        pendingOutput.append(data)
        if probing {
            guard let last = final ? pendingOutput.indices.last : pendingOutput.lastIndex(of: 10) else { return }
            let end = pendingOutput.index(after: last)
            for line in String(decoding: pendingOutput[..<end], as: UTF8.self).components(separatedBy: "\n") where !line.isEmpty {
                if line.hasPrefix(Self.playlistMarker) { probeResult = String(line.dropFirst(Self.playlistMarker.count)) }
                else { append(line + "\n") }
            }
            pendingOutput.removeSubrange(..<end)
            return
        }
        if final { append(String(decoding: pendingOutput, as: UTF8.self)); pendingOutput.removeAll(); return }
        if let last = pendingOutput.lastIndex(of: 10) {
            let end = pendingOutput.index(after: last)
            append(String(decoding: pendingOutput[..<end], as: UTF8.self))
            pendingOutput.removeSubrange(..<end)
        }
    }

    func append(_ text: String) {
        if text.hasPrefix("@@VX_DOWNIE@@"), let data = String(text.dropFirst(13)).data(using: .utf8),
           let job = try? JSONSerialization.jsonObject(with: data) as? [String: String], job["token"] == handoffToken,
           let source = job["url"], let destination = job["destination"],
           let u = URL(string: source), u.scheme == "https", let host = u.host,
           (host == "youtu.be" || host == "youtube.com" || host.hasSuffix(".youtube.com")),
           destination.hasPrefix(folder.appendingPathComponent(".external-downie").path + "/") {
            var c = URLComponents(); c.scheme = "downie"; c.host = "XUOpenURL"
            c.queryItems = [URLQueryItem(name: "url", value: source), URLQueryItem(name: "destination", value: destination), URLQueryItem(name: "postprocessing", value: "mp4")]
            let allowed = CharacterSet(charactersIn: "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-._~")
            c.percentEncodedQuery = c.queryItems?.map { "\($0.name)=\(($0.value ?? "").addingPercentEncoding(withAllowedCharacters: allowed) ?? "")" }.joined(separator: "&")
            if let link = c.url, let application = NSWorkspace.shared.urlForApplication(toOpen: link),
               Bundle(url: application)?.bundleIdentifier == "com.charliemonroe.Downie-4" {
                if NSWorkspace.shared.open(link) { append("已向 Downie 4 发送请求；等待实际视频后才计为完成。\n") }
                else { append("Downie 未接受打开请求，请取消等待。\n") }
            } else { append("downie:// 当前未关联到 Downie 4，请取消等待并检查应用关联。\n") }
            return
        }
        let trimmed = text.replacingOccurrences(of: "\r", with: "\n")
        logView.textStorage?.append(NSAttributedString(string: trimmed, attributes: [.font: NSFont.monospacedSystemFont(ofSize: 11.5, weight: .regular), .foregroundColor: currentTheme.logText]))
        if let storage = logView.textStorage, storage.length > 120000 {
            storage.deleteCharacters(in: NSRange(location: 0, length: storage.length - 100000))
        }
        logView.scrollToEndOfDocument(nil)
    }

    func alert(_ title: String, _ text: String) {
        let a = NSAlert()
        a.messageText = title
        a.informativeText = text
        a.runModal()
    }

    func clipboardText() -> String {
        let p = NSPasteboard.general
        return [p.string(forType: .string), p.string(forType: .URL), p.string(forType: .html)].compactMap { $0 }.joined(separator: "\n")
    }

    func addLinks(_ links: [String]) {
        let existing = Set(LinkTools.extractAny(input.string))
        let fresh = links.filter { !existing.contains($0) }
        if !fresh.isEmpty {
            input.string += (input.string.isEmpty ? "" : "\n") + fresh.joined(separator: "\n")
            append("已加入 \(fresh.count) 条链接；点击开始下载时处理。\n")
        }
    }

    @objc func pasteLinks() {
        let links = LinkTools.extractAny(clipboardText())
        if links.isEmpty {
            alert("剪贴板里没有网址", "视频号卡片或 #视频号 口令不等于分享网址。请在视频的分享菜单寻找“复制链接”。")
            return
        }
        addLinks(links)
        let unknown = LinkTools.unknownPlatform(links)
        if !unknown.isEmpty { append("其中 \(unknown.count) 条不在已知平台列表内，将交给内核通用解析尝试，未必成功。\n") }
    }

    @objc func toggleCollection() {
        clipboardTimer?.invalidate()
        clipboardTimer = nil
        if collect.state == .on {
            clipboardChange = NSPasteboard.general.changeCount
            clipboardTimer = Timer.scheduledTimer(withTimeInterval: 1, repeats: true) { [weak self] _ in
                guard let self = self else { return }
                let count = NSPasteboard.general.changeCount
                if count != self.clipboardChange {
                    self.clipboardChange = count
                    self.addLinks(LinkTools.extract(self.clipboardText()))
                }
            }
            status.stringValue = "正在收集复制的链接"
            append("已开启链接收集：仅加入支持平台的网址，不会自动下载。\n")
            addLinks(LinkTools.extract(clipboardText()))
        } else {
            status.stringValue = "准备就绪"
            append("已停止链接收集。\n")
        }
    }

    @objc func addFiles() {
        let p = NSOpenPanel()
        p.allowsMultipleSelection = true
        p.canChooseDirectories = false
        if p.runModal() == .OK {
            let paths = p.urls.map { $0.path }.joined(separator: "\n")
            input.string = (input.string.isEmpty ? "" : input.string + "\n") + paths
        }
    }

    @objc func clearInput() { input.string = "" }

    @objc func chooseFolder() {
        let p = NSOpenPanel()
        p.canChooseFiles = false
        p.canChooseDirectories = true
        p.canCreateDirectories = true
        p.directoryURL = folder
        if p.runModal() == .OK, let url = p.url {
            folder = url
            folderLabel.stringValue = url.path
            UserDefaults.standard.set(url.path, forKey: "outputFolder")
        }
    }

    @objc func openFolder() {
        try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        NSWorkspace.shared.open(folder)
    }

    @objc func help() {
        if let u = Bundle.main.url(forResource: "使用说明", withExtension: "html") { NSWorkspace.shared.open(u) }
    }

    @objc func showWx() {
        if wxPanel == nil { wxPanel = WxPanel(onLink: { [weak self] link in self?.addLinks([link]) }) }
        wxPanel?.show()
    }

    @objc func about() {
        alert("拾影 · 视频下载器 1.6.0 测试版", "为这台 Mac 构建，内置独立运行环境。支持链接队列、统一短链、结构化文字导出、精细化视频切片、转写与 OCR。\n第三方代码来源及许可见应用帮助。")
    }

    func selectedCookies() -> String {
        ["edge,chrome", "chrome,edge", "edge", "chrome", "none"][cookie.indexOfSelectedItem]
    }

    func computedMode() -> Int {
        if optOcr.state == .on { return 2 }
        if optText.state == .on { return 1 }
        return 0
    }

    func computedSliceMode() -> String {
        guard optSlice.state == .on else { return "none" }
        return ["fixed", "scene", "subtitle"][sliceMode.indexOfSelectedItem]
    }

    @objc func runTask() {
        guard task == nil else { return }
        if input.string.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
            alert("还没有链接或视频", "先粘贴链接，或点击“添加本地视频”。")
            return
        }
        logView.string = ""
        probeResult = ""
        launch([
            "action": "probe",
            "text": input.string,
            "folder": folder.path,
            "cookies": selectedCookies(),
            "youtube_cookies": youtubeCookies.state == .on,
            "douyin_direct": douyinDirect.state == .on,
            "note_to_video": noteToVideo.state == .on,
        ], probing: true, status: "正在检查列表…")
    }

    func finishProbe() {
        var chosen: [[String: Any]] = []
        if let data = probeResult.data(using: .utf8),
           let items = (try? JSONSerialization.jsonObject(with: data)) as? [[String: Any]], !items.isEmpty {
            for item in items {
                guard let selection = PlaylistPicker.ask(item, window: window) else {
                    status.stringValue = "已取消"
                    append("已取消列表下载。\n")
                    return
                }
                chosen.append(selection)
            }
        }
        handoffToken = UUID().uuidString
        launch([
            "youtube_backend": ["core", "auto", "downie"][youtubeBackend.indexOfSelectedItem],
            "handoff_token": handoffToken,
            "text": input.string,
            "folder": folder.path,
            "mode": computedMode(),
            "cookies": selectedCookies(),
            "language": ["auto", "zh", "en"][language.indexOfSelectedItem],
            "tiktok": fallback.state == .on ? "tikwm" : "direct",
            "force": force.state == .on,
            "redownload": redownload.state == .on,
            "max_res": [1080, 720, 2160][quality.indexOfSelectedItem],
            "youtube_cookies": youtubeCookies.state == .on,
            "douyin_direct": douyinDirect.state == .on,
            "note_to_video": noteToVideo.state == .on,
            "frame_precision": ["standard", "coarse", "fine", "ultra"][framePrecision.indexOfSelectedItem],
            "slice_mode": computedSliceMode(),
            "playlists": chosen,
        ], probing: false, status: "正在处理…")
    }

    func launch(_ payload: [String: Any], probing isProbe: Bool, status text: String) {
        let python = Bundle.main.resourceURL!.appendingPathComponent("runtime/bin/python3")
        guard FileManager.default.isExecutableFile(atPath: python.path),
              let runner = Bundle.main.url(forResource: "runner", withExtension: "py") else {
            alert("处理环境不可用", "安装包内运行环境缺失，请重新下载完整安装包。")
            return
        }
        let p = Process(), stdin = Pipe(), stdout = Pipe()
        p.executableURL = python
        p.arguments = ["-B", "-u", runner.path]
        var env = ProcessInfo.processInfo.environment
        env["PATH"] = "/usr/bin:/bin:/usr/sbin:/sbin"
        env["PYTHONUNBUFFERED"] = "1"
        env["PYTHONDONTWRITEBYTECODE"] = "1"
        env["LANG"] = "en_US.UTF-8"
        p.environment = env
        p.standardInput = stdin
        p.standardOutput = stdout
        p.standardError = stdout
        outputPipe = stdout
        cancelRequested = false
        probing = isProbe
        pendingOutput.removeAll()
        stdout.fileHandleForReading.readabilityHandler = { handle in
            let data = handle.availableData
            if !data.isEmpty { DispatchQueue.main.async { self.consume(data) } }
        }
        p.terminationHandler = { process in
            stdout.fileHandleForReading.readabilityHandler = nil
            let remaining = stdout.fileHandleForReading.readDataToEndOfFile()
            DispatchQueue.main.async {
                self.consume(remaining, final: true)
                self.task = nil
                self.outputPipe = nil
                self.start.isEnabled = true
                self.cancel.isEnabled = false
                self.progress.stopAnimation(nil)
                self.statusDot.layer?.backgroundColor = self.currentTheme.accent.cgColor
                if isProbe && !self.cancelRequested { self.probing = false; self.finishProbe(); return }
                self.probing = false
                let code = process.terminationStatus
                self.status.stringValue = (self.cancelRequested || code == 130) ? "已取消" : (code == 0 ? "全部完成" : "部分未完成，请看日志")
            }
        }
        do {
            try p.run()
            let json = try JSONSerialization.data(withJSONObject: payload)
            stdin.fileHandleForWriting.write(json)
            stdin.fileHandleForWriting.closeFile()
            task = p
            start.isEnabled = false
            cancel.isEnabled = true
            status.stringValue = text
            statusDot.layer?.backgroundColor = currentTheme.danger.cgColor
            progress.startAnimation(nil)
        } catch {
            alert("启动失败", error.localizedDescription)
        }
    }

    @objc func cancelTask() {
        cancelRequested = true
        task?.terminate()
        status.stringValue = "正在取消…"
    }

    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        clipboardTimer?.invalidate()
        wxPanel?.shutdown()
        if let p = task { cancelRequested = true; p.terminate() }
        return .terminateNow
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { return true }
}

@main
struct Main {
    static func main() {
        let app = NSApplication.shared
        app.setActivationPolicy(.regular)
        let delegate = AppDelegate()
        app.delegate = delegate
        app.run()
    }
}
