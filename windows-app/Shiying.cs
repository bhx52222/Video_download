using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;

class ThemeSpec {
    public string Id;
    public string Title;
    public bool IsDark;
    public Color WindowBg;
    public Color CardBg;
    public Color CardBorder;
    public Color InputBg;
    public Color Accent;
    public Color Danger;
    public Color TitleText;
    public Color BodyText;
    public Color MutedText;
    public Color LogText;

    public static readonly ThemeSpec[] All = new ThemeSpec[] {
        new ThemeSpec {
            Id = "green-red",
            Title = "绿红 · 霓虹",
            IsDark = true,
            WindowBg = Color.FromArgb(11, 17, 16),
            CardBg = Color.FromArgb(17, 26, 24),
            CardBorder = Color.FromArgb(17, 82, 61),
            InputBg = Color.FromArgb(9, 14, 13),
            Accent = Color.FromArgb(16, 185, 129),
            Danger = Color.FromArgb(239, 68, 68),
            TitleText = Color.FromArgb(236, 253, 245),
            BodyText = Color.FromArgb(209, 250, 229),
            MutedText = Color.FromArgb(110, 231, 183),
            LogText = Color.FromArgb(167, 243, 208)
        },
        new ThemeSpec {
            Id = "cyber-blue",
            Title = "青蓝 · 深空",
            IsDark = true,
            WindowBg = Color.FromArgb(10, 15, 26),
            CardBg = Color.FromArgb(17, 24, 39),
            CardBorder = Color.FromArgb(13, 79, 100),
            InputBg = Color.FromArgb(7, 11, 20),
            Accent = Color.FromArgb(6, 182, 212),
            Danger = Color.FromArgb(244, 63, 94),
            TitleText = Color.FromArgb(236, 254, 255),
            BodyText = Color.FromArgb(207, 250, 254),
            MutedText = Color.FromArgb(103, 232, 249),
            LogText = Color.FromArgb(165, 243, 252)
        },
        new ThemeSpec {
            Id = "aurora-purple",
            Title = "紫金 · 极光",
            IsDark = true,
            WindowBg = Color.FromArgb(16, 11, 24),
            CardBg = Color.FromArgb(25, 18, 38),
            CardBorder = Color.FromArgb(79, 43, 117),
            InputBg = Color.FromArgb(11, 7, 18),
            Accent = Color.FromArgb(168, 85, 247),
            Danger = Color.FromArgb(245, 158, 11),
            TitleText = Color.FromArgb(250, 245, 255),
            BodyText = Color.FromArgb(233, 213, 255),
            MutedText = Color.FromArgb(192, 132, 252),
            LogText = Color.FromArgb(221, 214, 254)
        },
        new ThemeSpec {
            Id = "clean-light",
            Title = "素白 · 极简",
            IsDark = false,
            WindowBg = Color.FromArgb(244, 246, 245),
            CardBg = Color.White,
            CardBorder = Color.FromArgb(193, 229, 218),
            InputBg = Color.FromArgb(250, 250, 250),
            Accent = Color.FromArgb(5, 150, 105),
            Danger = Color.FromArgb(220, 38, 38),
            TitleText = Color.FromArgb(17, 24, 39),
            BodyText = Color.FromArgb(31, 41, 55),
            MutedText = Color.FromArgb(75, 85, 99),
            LogText = Color.FromArgb(17, 24, 39)
        }
    };

    public static ThemeSpec ById(string id) {
        if (!string.IsNullOrEmpty(id)) {
            foreach (ThemeSpec t in All) {
                if (string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase)) return t;
            }
        }
        return All[0];
    }

    public static int IndexOfId(string id) {
        for (int i = 0; i < All.Length; i++) {
            if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase)) return i;
        }
        return 0;
    }
}

class CardPanel : Panel {
    public Color FillColor;
    public Color BorderColor;
    public int Radius;

    public CardPanel() {
        DoubleBuffered = true;
        ResizeRedraw = true;
        FillColor = Color.FromArgb(17, 26, 24);
        BorderColor = Color.FromArgb(17, 82, 61);
        Radius = 10;
    }

    protected override void OnPaintBackground(PaintEventArgs e) {
        Color parentBg = Parent != null ? Parent.BackColor : BackColor;
        using (SolidBrush bg = new SolidBrush(parentBg)) {
            e.Graphics.FillRectangle(bg, ClientRectangle);
        }
    }

    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (rect.Width <= 0 || rect.Height <= 0) return;
        using (GraphicsPath path = RoundedRect(rect, Radius)) {
            using (SolidBrush brush = new SolidBrush(FillColor)) {
                e.Graphics.FillPath(brush, path);
            }
            using (Pen pen = new Pen(BorderColor, 1f)) {
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    public static GraphicsPath RoundedRect(Rectangle bounds, int radius) {
        int d = radius * 2;
        GraphicsPath path = new GraphicsPath();
        if (radius <= 0) {
            path.AddRectangle(bounds);
            return path;
        }
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

class StatusDot : Control {
    public Color DotColor;

    public StatusDot() {
        DoubleBuffered = true;
        DotColor = Color.FromArgb(16, 185, 129);
        Size = new Size(10, 10);
    }

    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush b = new SolidBrush(DotColor)) {
            e.Graphics.FillEllipse(b, 1, 1, Width - 3, Height - 3);
        }
    }
}

class LinkTools {
    static readonly string Trailing = "，。；！？、）)]}】》」』…,.;!?";
    static readonly string[] PlatformDomains = new string[] {
        "youtube.com", "youtu.be", "bilibili.com", "b23.tv",
        "douyin.com", "iesdouyin.com", "xiaohongshu.com", "xhslink.com",
        "weibo.com", "weibo.cn", "t.cn", "kuaishou.com", "kwai.com", "kwaicdn.com",
        "tiktok.com", "tiktokv.com", "instagram.com", "x.com", "twitter.com",
        "mp.weixin.qq.com", "channels.weixin.qq.com", "weixin.qq.com"
    };

    public static bool IsPlatform(string host) {
        if (string.IsNullOrEmpty(host)) return false;
        string lower = host.ToLowerInvariant();
        foreach (string domain in PlatformDomains) {
            if (lower == domain || lower.EndsWith("." + domain)) return true;
        }
        return false;
    }

    static List<KeyValuePair<string, string>> Candidates(string text) {
        List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
        if (string.IsNullOrEmpty(text)) return list;
        string clean = text.Replace("&amp;", "&").Replace("&#38;", "&");
        foreach (Match m in Regex.Matches(clean, @"https?://[^\s<>""“”【】（）]+")) {
            string value = m.Value;
            while (value.Length > 0 && Trailing.IndexOf(value[value.Length - 1]) >= 0) {
                value = value.Substring(0, value.Length - 1);
            }
            Uri u;
            if (!Uri.TryCreate(value, UriKind.Absolute, out u)) continue;
            if (string.IsNullOrEmpty(u.Host) || !string.IsNullOrEmpty(u.UserInfo)) continue;
            string host = u.Host.ToLowerInvariant();
            if (host == "weixin.qq.com" && !u.AbsolutePath.StartsWith("/sph/")) continue;
            list.Add(new KeyValuePair<string, string>(value, host));
        }
        return list;
    }

    public static List<string> ExtractKnown(string text) {
        List<string> result = new List<string>();
        foreach (KeyValuePair<string, string> item in Candidates(text)) {
            if (IsPlatform(item.Value) && !result.Contains(item.Key)) result.Add(item.Key);
        }
        return result;
    }

    public static List<string> ExtractAny(string text) {
        List<string> result = new List<string>();
        foreach (KeyValuePair<string, string> item in Candidates(text)) {
            if (!result.Contains(item.Key)) result.Add(item.Key);
        }
        return result;
    }

    public static List<string> UnknownPlatform(List<string> links) {
        List<string> unknown = new List<string>();
        foreach (string link in links) {
            Uri u;
            if (!Uri.TryCreate(link, UriKind.Absolute, out u) || !IsPlatform(u.Host)) {
                unknown.Add(link);
            }
        }
        return unknown;
    }
}

class AppSettings {
    public string ThemeId;
    public string OutputFolder;

    static string SettingsPath() {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Shiying");
        return Path.Combine(dir, "settings.json");
    }

    public static AppSettings Load() {
        AppSettings s = new AppSettings();
        s.ThemeId = "green-red";
        s.OutputFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "VideoExtract");
        try {
            string path = SettingsPath();
            if (File.Exists(path)) {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                Dictionary<string, object> d = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(path, Encoding.UTF8));
                if (d != null) {
                    if (d.ContainsKey("appTheme") && d["appTheme"] != null) s.ThemeId = Convert.ToString(d["appTheme"]);
                    if (d.ContainsKey("outputFolder") && d["outputFolder"] != null) {
                        string f = Convert.ToString(d["outputFolder"]);
                        if (!string.IsNullOrWhiteSpace(f)) s.OutputFolder = f;
                    }
                }
            }
        } catch { }
        return s;
    }

    public void Save() {
        try {
            string path = SettingsPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            JavaScriptSerializer ser = new JavaScriptSerializer();
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["appTheme"] = ThemeId;
            d["outputFolder"] = OutputFolder;
            File.WriteAllText(path, ser.Serialize(d), Encoding.UTF8);
        } catch { }
    }
}

class Shiying : Form {
    TextBox input = new TextBox();
    TextBox log = new TextBox();
    TextBox folder = new TextBox();
    ComboBox themeBox = new ComboBox();
    ComboBox quality = new ComboBox();
    ComboBox cookies = new ComboBox();
    ComboBox strategy = new ComboBox();
    ComboBox language = new ComboBox();
    ComboBox framePrecision = new ComboBox();
    ComboBox sliceMode = new ComboBox();

    // 核心独立功能开关（全不勾 = 仅下载）
    CheckBox optText = new CheckBox();
    CheckBox optOcr = new CheckBox();
    CheckBox optSlice = new CheckBox();
    Label modeSummary = new Label();

    // 高级与平台选项（默认折叠）
    Button advToggle = new Button();
    CardPanel advCard = new CardPanel();
    bool advExpanded = false;
    CheckBox youtubeCookies = new CheckBox();
    CheckBox douyinDirect = new CheckBox();
    CheckBox noteToVideo = new CheckBox();
    CheckBox fallback = new CheckBox();
    CheckBox force = new CheckBox();
    CheckBox redownload = new CheckBox();
    CheckBox collect = new CheckBox();

    // 状态与操作栏
    Panel badgeBar = new Panel();
    StatusDot statusDot = new StatusDot();
    Label statusLabel = new Label();
    Button start = new Button();
    Button cancel = new Button();

    // 主题样式集合
    List<CardPanel> contentCards = new List<CardPanel>();
    List<CardPanel> inputFrames = new List<CardPanel>();
    List<Label> titleLabels = new List<Label>();
    List<Label> bodyLabels = new List<Label>();
    List<Label> mutedLabels = new List<Label>();
    List<Button> normalButtons = new List<Button>();
    List<ComboBox> comboBoxes = new List<ComboBox>();
    List<CheckBox> checkBoxes = new List<CheckBox>();

    AppSettings settings;
    ThemeSpec currentTheme;
    Process running;
    bool cancelRequested = false;
    string root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "resources");
    JavaScriptSerializer json = new JavaScriptSerializer();
    Timer clipboard = new Timer();
    string lastClipboard = "";

    [STAThread]
    static void Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Shiying());
    }

    public Shiying() {
        settings = AppSettings.Load();
        currentTheme = ThemeSpec.ById(settings.ThemeId);

        Text = "拾影 · 视频下载器 1.6.0";
        Font = new Font("Microsoft YaHei UI", 9.5f);
        Width = 920;
        Height = 820;
        MinimumSize = new Size(800, 740);
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;

        TableLayoutPanel rootLayout = new TableLayoutPanel();
        rootLayout.Dock = DockStyle.Fill;
        rootLayout.ColumnCount = 1;
        rootLayout.RowCount = 7;
        rootLayout.Padding = new Padding(18, 14, 18, 14);
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        Controls.Add(rootLayout);

        // 1. 顶部品牌栏 + 皮肤切换
        TableLayoutPanel headerRow = new TableLayoutPanel();
        headerRow.Dock = DockStyle.Fill;
        headerRow.AutoSize = true;
        headerRow.ColumnCount = 5;
        headerRow.RowCount = 1;
        headerRow.Margin = new Padding(0, 0, 0, 8);
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        badgeBar.Width = 8;
        badgeBar.Height = 28;
        badgeBar.Margin = new Padding(0, 3, 10, 3);
        headerRow.Controls.Add(badgeBar, 0, 0);

        Label brandTitle = MakeLabel("拾影", 18f, true, false, true);
        brandTitle.Margin = new Padding(0, 0, 10, 0);
        headerRow.Controls.Add(brandTitle, 1, 0);

        Label brandSub = MakeLabel("把视频存下来，把内容留下来。", 9.5f, false, true, false);
        brandSub.Anchor = AnchorStyles.Left;
        brandSub.Margin = new Padding(0, 6, 0, 0);
        headerRow.Controls.Add(brandSub, 2, 0);

        Label skinLbl = MakeLabel("皮肤", 9f, false, true, false);
        skinLbl.Anchor = AnchorStyles.Right;
        skinLbl.Margin = new Padding(0, 6, 6, 0);
        headerRow.Controls.Add(skinLbl, 3, 0);

        string[] themeNames = new string[ThemeSpec.All.Length];
        for (int i = 0; i < ThemeSpec.All.Length; i++) themeNames[i] = ThemeSpec.All[i].Title;
        SetupCombo(themeBox, themeNames, 130);
        themeBox.SelectedIndex = ThemeSpec.IndexOfId(currentTheme.Id);
        themeBox.Anchor = AnchorStyles.Right;
        themeBox.Margin = new Padding(0, 3, 0, 0);
        themeBox.SelectedIndexChanged += delegate {
            int idx = themeBox.SelectedIndex;
            if (idx >= 0 && idx < ThemeSpec.All.Length) {
                currentTheme = ThemeSpec.All[idx];
                settings.ThemeId = currentTheme.Id;
                settings.Save();
                ApplyTheme(currentTheme);
            }
        };
        headerRow.Controls.Add(themeBox, 4, 0);
        rootLayout.Controls.Add(headerRow, 0, 0);

        // 2. 输入区卡片
        CardPanel inputCard = MakeContentCard(new Padding(14, 10, 14, 10));
        inputCard.Margin = new Padding(0, 0, 0, 10);
        TableLayoutPanel inputStack = new TableLayoutPanel();
        inputStack.Dock = DockStyle.Fill;
        inputStack.AutoSize = true;
        inputStack.ColumnCount = 1;
        inputStack.RowCount = 3;
        inputStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        inputStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 108f));
        inputStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputCard.Controls.Add(inputStack);

        Label inputHint = MakeLabel("粘贴视频、播放列表、短链接或文章链接（支持多行批量），也可添加本地视频。", 8.8f, false, true, false);
        inputHint.Margin = new Padding(0, 0, 0, 6);
        inputStack.Controls.Add(inputHint, 0, 0);

        CardPanel inputBoxFrame = MakeInputFrame();
        inputBoxFrame.Dock = DockStyle.Fill;
        inputBoxFrame.Margin = new Padding(0, 0, 0, 8);
        input.Multiline = true;
        input.ScrollBars = ScrollBars.Vertical;
        input.Dock = DockStyle.Fill;
        input.BorderStyle = BorderStyle.None;
        input.Font = new Font("Consolas", 9.5f);
        inputBoxFrame.Controls.Add(input);
        inputStack.Controls.Add(inputBoxFrame, 0, 1);

        TableLayoutPanel inputBar = new TableLayoutPanel();
        inputBar.Dock = DockStyle.Fill;
        inputBar.AutoSize = true;
        inputBar.ColumnCount = 2;
        inputBar.RowCount = 1;
        inputBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        inputBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        FlowLayoutPanel inputLeft = new FlowLayoutPanel();
        inputLeft.AutoSize = true;
        inputLeft.Dock = DockStyle.Fill;
        inputLeft.WrapContents = false;
        inputLeft.Margin = new Padding(0);
        AddNormalButton(inputLeft, "粘贴链接", delegate { PasteLinks(); });
        AddNormalButton(inputLeft, "添加本地视频", delegate { AddLocalFiles(); });
        AddNormalButton(inputLeft, "清空输入", delegate { input.Clear(); });
        SetupCheck(collect, "监听剪贴板");
        collect.Margin = new Padding(8, 5, 4, 0);
        collect.CheckedChanged += delegate { ToggleCollection(); };
        inputLeft.Controls.Add(collect);
        inputBar.Controls.Add(inputLeft, 0, 0);

        Button btnHelp = CreateNormalButton("平台与帮助", delegate { ShowHelp(); });
        btnHelp.Anchor = AnchorStyles.Right;
        inputBar.Controls.Add(btnHelp, 1, 0);
        inputStack.Controls.Add(inputBar, 0, 2);
        rootLayout.Controls.Add(inputCard, 0, 1);

        clipboard.Interval = 1000;
        clipboard.Tick += delegate {
            try {
                if (collect.Checked && Clipboard.ContainsText()) {
                    string t = Clipboard.GetText();
                    if (t != lastClipboard) {
                        lastClipboard = t;
                        AddLinks(LinkTools.ExtractKnown(t));
                    }
                }
            } catch { }
        };

        // 3. 核心任务卡片（全不勾 = 仅下载）
        CardPanel coreCard = MakeContentCard(new Padding(14, 10, 14, 10));
        coreCard.Margin = new Padding(0, 0, 0, 8);
        TableLayoutPanel coreGrid = new TableLayoutPanel();
        coreGrid.Dock = DockStyle.Fill;
        coreGrid.AutoSize = true;
        coreGrid.ColumnCount = 2;
        coreGrid.RowCount = 5;
        coreGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        coreGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        coreCard.Controls.Add(coreGrid);

        FlowLayoutPanel coreTitleFlow = new FlowLayoutPanel();
        coreTitleFlow.AutoSize = true;
        coreTitleFlow.WrapContents = false;
        coreTitleFlow.Margin = new Padding(0, 0, 0, 6);
        coreTitleFlow.Controls.Add(MakeLabel("核心任务", 10f, true, false, true));
        Label coreNote = MakeLabel("（以下附加项全不勾 = 仅下载）", 8.8f, false, true, false);
        coreNote.Margin = new Padding(4, 2, 0, 0);
        coreTitleFlow.Controls.Add(coreNote);
        coreGrid.Controls.Add(coreTitleFlow, 0, 0);

        modeSummary.Text = "当前模式：仅下载";
        modeSummary.AutoSize = true;
        modeSummary.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        modeSummary.Anchor = AnchorStyles.Right;
        modeSummary.Margin = new Padding(0, 2, 0, 6);
        coreGrid.Controls.Add(modeSummary, 1, 0);

        FlowLayoutPanel qRow = new FlowLayoutPanel();
        qRow.AutoSize = true;
        qRow.WrapContents = false;
        qRow.Margin = new Padding(0, 2, 0, 4);
        Label qLbl = MakeLabel("画质上限", 9f, false, true, false);
        qLbl.Margin = new Padding(0, 5, 8, 0);
        qRow.Controls.Add(qLbl);
        SetupCombo(quality, new string[] { "1080p", "720p", "2160p / 4K" }, 130);
        qRow.Controls.Add(quality);
        coreGrid.Controls.Add(qRow, 0, 1);

        SetupCheck(optText, "提取文字（字幕 / 转写 → TXT / MD / JSON）");
        optText.CheckedChanged += delegate { SyncTaskControls(); };
        coreGrid.Controls.Add(optText, 0, 2);
        SetupCombo(language, new string[] { "自动语种", "中文", "英文" }, 140);
        coreGrid.Controls.Add(MakeRightOption("语种", language), 1, 2);

        SetupCheck(optOcr, "抽帧与画面 OCR 互校");
        optOcr.CheckedChanged += delegate { SyncTaskControls(); };
        coreGrid.Controls.Add(optOcr, 0, 3);
        SetupCombo(framePrecision, new string[] { "标准抽帧 (15s)", "粗略抽帧 (30s)", "精细抽帧 (5s)", "超精细 (2s)" }, 140);
        coreGrid.Controls.Add(MakeRightOption("抽帧精度", framePrecision), 1, 3);

        SetupCheck(optSlice, "视频切片（导出 MP4 片段）");
        optSlice.CheckedChanged += delegate { SyncTaskControls(); };
        coreGrid.Controls.Add(optSlice, 0, 4);
        SetupCombo(sliceMode, new string[] { "定长切片 (60s)", "按场景分镜切片", "按字幕语义切片" }, 140);
        sliceMode.SelectedIndexChanged += delegate { SyncTaskControls(); };
        coreGrid.Controls.Add(MakeRightOption("切片方式", sliceMode), 1, 4);
        rootLayout.Controls.Add(coreCard, 0, 2);

        // 4. 可折叠：高级与平台选项（默认收起）
        TableLayoutPanel advWrap = new TableLayoutPanel();
        advWrap.Dock = DockStyle.Fill;
        advWrap.AutoSize = true;
        advWrap.ColumnCount = 1;
        advWrap.RowCount = 2;
        advWrap.Margin = new Padding(0, 0, 0, 8);
        advWrap.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        advToggle.Text = "▸ 高级与平台选项";
        advToggle.AutoSize = true;
        advToggle.FlatStyle = FlatStyle.Flat;
        advToggle.FlatAppearance.BorderSize = 0;
        advToggle.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        advToggle.Cursor = Cursors.Hand;
        advToggle.Margin = new Padding(0, 0, 0, 4);
        advToggle.Click += delegate { ToggleAdvanced(); };
        advWrap.Controls.Add(advToggle, 0, 0);

        advCard.Dock = DockStyle.Fill;
        advCard.AutoSize = true;
        advCard.Padding = new Padding(14, 10, 14, 10);
        advCard.Visible = false;
        contentCards.Add(advCard);

        TableLayoutPanel advGrid = new TableLayoutPanel();
        advGrid.Dock = DockStyle.Fill;
        advGrid.AutoSize = true;
        advGrid.ColumnCount = 1;
        advGrid.RowCount = 4;
        advGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        advCard.Controls.Add(advGrid);

        // 高级行 1：登录浏览器 + 重跑/重下
        FlowLayoutPanel advRow1 = MakeAdvRow();
        advRow1.Controls.Add(MakeFieldLabel("登录浏览器"));
        SetupCombo(cookies, new string[] { "Edge → Chrome", "Chrome → Edge", "仅 Edge", "仅 Chrome", "不使用 Cookie" }, 145);
        advRow1.Controls.Add(cookies);
        SetupCheck(force, "重跑文字 / 抽帧 / 切片");
        force.Margin = new Padding(14, 4, 8, 0);
        SetupCheck(redownload, "重下视频（旧文件备份）");
        redownload.Margin = new Padding(6, 4, 0, 0);
        advRow1.Controls.Add(force);
        advRow1.Controls.Add(redownload);
        advGrid.Controls.Add(advRow1, 0, 0);

        // 高级行 2：YouTube
        FlowLayoutPanel advRow2 = MakeAdvRow();
        advRow2.Controls.Add(MakeFieldLabel("YouTube"));
        SetupCombo(strategy, new string[] { "内核下载", "失败后用 aria2", "直接用 aria2" }, 145);
        advRow2.Controls.Add(strategy);
        SetupCheck(youtubeCookies, "YouTube 优先使用登录态");
        youtubeCookies.Margin = new Padding(14, 4, 0, 0);
        advRow2.Controls.Add(youtubeCookies);
        advGrid.Controls.Add(advRow2, 0, 1);

        // 高级行 3：抖音 / TikTok
        FlowLayoutPanel advRow3 = MakeAdvRow();
        advRow3.Controls.Add(MakeFieldLabel("抖音 / TikTok"));
        SetupCheck(douyinDirect, "抖音直连（绕过代理）");
        douyinDirect.Margin = new Padding(0, 4, 14, 0);
        SetupCheck(noteToVideo, "抖音图文合成 MP4");
        noteToVideo.Margin = new Padding(0, 4, 14, 0);
        SetupCheck(fallback, "TikTok 备用解析 (TikWM)");
        fallback.Margin = new Padding(0, 4, 0, 0);
        advRow3.Controls.Add(douyinDirect);
        advRow3.Controls.Add(noteToVideo);
        advRow3.Controls.Add(fallback);
        advGrid.Controls.Add(advRow3, 0, 2);

        // 高级行 4：微信视频号
        FlowLayoutPanel advRow4 = MakeAdvRow();
        advRow4.Margin = new Padding(0, 2, 0, 0);
        advRow4.Controls.Add(MakeFieldLabel("微信视频号"));
        AddNormalButton(advRow4, "打开视频号采集窗口（试验）…", delegate {
            WxWindow w = new WxWindow(root, currentTheme);
            w.Show(this);
        });
        Label wxHint = MakeLabel("需分享链接与元宝登录态", 8.5f, false, true, false);
        wxHint.Margin = new Padding(8, 6, 0, 0);
        advRow4.Controls.Add(wxHint);
        advGrid.Controls.Add(advRow4, 0, 3);

        advWrap.Controls.Add(advCard, 0, 1);
        rootLayout.Controls.Add(advWrap, 0, 3);

        // 5. 保存目录行
        TableLayoutPanel folderRow = new TableLayoutPanel();
        folderRow.Dock = DockStyle.Fill;
        folderRow.AutoSize = true;
        folderRow.ColumnCount = 4;
        folderRow.RowCount = 1;
        folderRow.Margin = new Padding(0, 0, 0, 8);
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        Label saveLbl = MakeLabel("保存到", 9f, false, true, false);
        saveLbl.Anchor = AnchorStyles.Left;
        saveLbl.Margin = new Padding(0, 5, 8, 0);
        folderRow.Controls.Add(saveLbl, 0, 0);

        CardPanel folderFrame = MakeInputFrame();
        folderFrame.Dock = DockStyle.Fill;
        folderFrame.Padding = new Padding(8, 4, 8, 4);
        folderFrame.Margin = new Padding(0, 1, 8, 1);
        folder.Text = settings.OutputFolder;
        folder.Dock = DockStyle.Fill;
        folder.BorderStyle = BorderStyle.None;
        folder.Font = new Font("Microsoft YaHei UI", 9.2f);
        folderFrame.Controls.Add(folder);
        folderRow.Controls.Add(folderFrame, 1, 0);

        Button btnBrowse = CreateNormalButton("更改…", delegate { ChooseFolder(); });
        btnBrowse.Margin = new Padding(0, 0, 6, 0);
        folderRow.Controls.Add(btnBrowse, 2, 0);

        Button btnOpen = CreateNormalButton("打开目录", delegate { OpenFolder(); });
        btnOpen.Margin = new Padding(0);
        folderRow.Controls.Add(btnOpen, 3, 0);
        rootLayout.Controls.Add(folderRow, 0, 4);

        // 6. 操作栏 + 状态指示灯
        TableLayoutPanel actionRow = new TableLayoutPanel();
        actionRow.Dock = DockStyle.Fill;
        actionRow.AutoSize = true;
        actionRow.ColumnCount = 6;
        actionRow.RowCount = 1;
        actionRow.Margin = new Padding(0, 0, 0, 8);
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        start.Text = "开始下载";
        start.AutoSize = true;
        start.FlatStyle = FlatStyle.Flat;
        start.FlatAppearance.BorderSize = 0;
        start.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        start.Padding = new Padding(12, 4, 12, 4);
        start.Cursor = Cursors.Hand;
        start.Margin = new Padding(0, 0, 8, 0);
        start.Click += async (s, e) => { await Run(); };
        actionRow.Controls.Add(start, 0, 0);

        cancel.Text = "取消任务";
        cancel.AutoSize = true;
        cancel.FlatStyle = FlatStyle.Flat;
        cancel.FlatAppearance.BorderSize = 0;
        cancel.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        cancel.Padding = new Padding(10, 4, 10, 4);
        cancel.Enabled = false;
        cancel.Margin = new Padding(0, 0, 14, 0);
        cancel.Click += delegate { Stop(); };
        actionRow.Controls.Add(cancel, 1, 0);

        statusDot.Margin = new Padding(0, 10, 6, 0);
        actionRow.Controls.Add(statusDot, 2, 0);

        statusLabel = MakeLabel("准备就绪", 9.5f, false, false, false);
        statusLabel.Anchor = AnchorStyles.Left;
        statusLabel.Margin = new Padding(0, 6, 0, 0);
        actionRow.Controls.Add(statusLabel, 3, 0);

        Label footerNote = MakeLabel("本机处理 · 独立运行环境（内置 aria2 / ffmpeg）", 8.5f, false, true, false);
        footerNote.Anchor = AnchorStyles.Right;
        footerNote.Margin = new Padding(0, 7, 0, 0);
        actionRow.Controls.Add(footerNote, 5, 0);
        rootLayout.Controls.Add(actionRow, 0, 5);

        // 7. 日志终端区
        CardPanel logFrame = MakeInputFrame();
        logFrame.Dock = DockStyle.Fill;
        logFrame.Margin = new Padding(0);
        log.Multiline = true;
        log.ReadOnly = true;
        log.ScrollBars = ScrollBars.Both;
        log.Dock = DockStyle.Fill;
        log.BorderStyle = BorderStyle.None;
        log.Font = new Font("Consolas", 9.5f);
        logFrame.Controls.Add(log);
        rootLayout.Controls.Add(logFrame, 0, 6);

        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        AcceptButton = start;
        SyncTaskControls();
        ApplyTheme(currentTheme);

        Print("准备就绪：粘贴链接后点击「开始下载」。");
        Print("不勾选附加任务即执行快速「仅下载」；展开「高级与平台选项」可调整平台排障、aria2 加速与视频号采集。");

        FormClosing += delegate {
            Stop();
            clipboard.Stop();
            SaveFolderSetting();
        };
    }

    CardPanel MakeContentCard(Padding pad) {
        CardPanel c = new CardPanel();
        c.Dock = DockStyle.Fill;
        c.AutoSize = true;
        c.Padding = pad;
        c.Radius = 10;
        contentCards.Add(c);
        return c;
    }

    CardPanel MakeInputFrame() {
        CardPanel c = new CardPanel();
        c.Padding = new Padding(8, 6, 8, 6);
        c.Radius = 8;
        inputFrames.Add(c);
        return c;
    }

    Label MakeLabel(string text, float size, bool bold, bool muted, bool isTitle) {
        Label l = new Label();
        l.Text = text;
        l.AutoSize = true;
        l.BackColor = Color.Transparent;
        l.Font = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
        if (isTitle) titleLabels.Add(l);
        else if (muted) mutedLabels.Add(l);
        else bodyLabels.Add(l);
        return l;
    }

    Label MakeFieldLabel(string text) {
        Label l = MakeLabel(text, 9f, false, true, false);
        l.Width = 86;
        l.AutoSize = false;
        l.TextAlign = ContentAlignment.MiddleLeft;
        l.Margin = new Padding(0, 3, 4, 0);
        return l;
    }

    FlowLayoutPanel MakeRightOption(string caption, ComboBox box) {
        FlowLayoutPanel f = new FlowLayoutPanel();
        f.AutoSize = true;
        f.WrapContents = false;
        f.Anchor = AnchorStyles.Right;
        f.Margin = new Padding(0, 2, 0, 2);
        Label l = MakeLabel(caption, 9f, false, true, false);
        l.Margin = new Padding(0, 5, 6, 0);
        f.Controls.Add(l);
        f.Controls.Add(box);
        return f;
    }

    FlowLayoutPanel MakeAdvRow() {
        FlowLayoutPanel f = new FlowLayoutPanel();
        f.AutoSize = true;
        f.Dock = DockStyle.Fill;
        f.WrapContents = true;
        f.Margin = new Padding(0, 2, 0, 4);
        return f;
    }

    void SetupCombo(ComboBox box, string[] items, int width) {
        box.DropDownStyle = ComboBoxStyle.DropDownList;
        box.FlatStyle = FlatStyle.Flat;
        box.Items.AddRange(items);
        box.SelectedIndex = 0;
        box.Width = width;
        box.Margin = new Padding(0, 1, 0, 1);
        comboBoxes.Add(box);
    }

    void SetupCheck(CheckBox cb, string text) {
        cb.Text = text;
        cb.AutoSize = true;
        cb.BackColor = Color.Transparent;
        cb.Margin = new Padding(0, 4, 8, 4);
        checkBoxes.Add(cb);
    }

    Button CreateNormalButton(string title, Action action) {
        Button b = new Button();
        b.Text = title;
        b.AutoSize = true;
        b.FlatStyle = FlatStyle.Flat;
        b.Padding = new Padding(6, 2, 6, 2);
        b.Cursor = Cursors.Hand;
        b.Margin = new Padding(0, 0, 6, 0);
        b.Click += delegate { action(); };
        normalButtons.Add(b);
        return b;
    }

    void AddNormalButton(Control parent, string title, Action action) {
        parent.Controls.Add(CreateNormalButton(title, action));
    }

    public static void AddButton(Control p, string title, Action action) {
        Button b = new Button();
        b.Text = title;
        b.AutoSize = true;
        b.FlatStyle = FlatStyle.Flat;
        b.Click += delegate { action(); };
        p.Controls.Add(b);
    }

    void ApplyTheme(ThemeSpec t) {
        BackColor = t.WindowBg;
        ForeColor = t.BodyText;
        badgeBar.BackColor = t.Accent;

        foreach (CardPanel c in contentCards) {
            c.FillColor = t.CardBg;
            c.BorderColor = t.CardBorder;
            c.BackColor = t.CardBg;
            c.Invalidate();
        }
        foreach (CardPanel f in inputFrames) {
            f.FillColor = t.InputBg;
            f.BorderColor = t.CardBorder;
            f.BackColor = t.InputBg;
            f.Invalidate();
        }
        input.BackColor = t.InputBg;
        input.ForeColor = t.BodyText;
        log.BackColor = t.InputBg;
        log.ForeColor = t.LogText;
        folder.BackColor = t.InputBg;
        folder.ForeColor = t.BodyText;

        foreach (Label l in titleLabels) l.ForeColor = t.TitleText;
        foreach (Label l in bodyLabels) l.ForeColor = t.BodyText;
        foreach (Label l in mutedLabels) l.ForeColor = t.MutedText;
        foreach (CheckBox cb in checkBoxes) cb.ForeColor = t.BodyText;
        foreach (ComboBox box in comboBoxes) {
            box.BackColor = t.InputBg;
            box.ForeColor = t.BodyText;
        }
        foreach (Button b in normalButtons) {
            b.BackColor = t.CardBg;
            b.ForeColor = t.BodyText;
            b.FlatAppearance.BorderColor = t.CardBorder;
            b.FlatAppearance.BorderSize = 1;
        }

        modeSummary.ForeColor = t.Accent;
        advToggle.ForeColor = t.Accent;
        advToggle.BackColor = t.WindowBg;

        start.BackColor = t.Accent;
        start.ForeColor = Color.White;
        cancel.BackColor = t.Danger;
        cancel.ForeColor = Color.White;

        statusDot.DotColor = (running == null) ? t.Accent : t.Danger;
        statusDot.Invalidate();
    }

    void ToggleAdvanced() {
        advExpanded = !advExpanded;
        advCard.Visible = advExpanded;
        advToggle.Text = advExpanded ? "▾ 高级与平台选项" : "▸ 高级与平台选项";
    }

    void SyncTaskControls() {
        if (optOcr.Checked && !optText.Checked) optText.Checked = true;
        if (optSlice.Checked && sliceMode.SelectedIndex == 2 && !optText.Checked) optText.Checked = true;
        language.Enabled = optText.Checked;
        framePrecision.Enabled = optOcr.Checked;
        sliceMode.Enabled = optSlice.Checked;

        List<string> parts = new List<string>();
        if (optText.Checked) parts.Add("提取文字");
        if (optOcr.Checked) parts.Add("OCR 互校");
        if (optSlice.Checked) parts.Add("视频切片");
        modeSummary.Text = parts.Count == 0 ? "当前模式：仅下载" : "当前模式：下载 + " + string.Join(" + ", parts.ToArray());
    }

    void AddLinks(List<string> links) {
        if (links == null || links.Count == 0) return;
        HashSet<string> existing = new HashSet<string>(LinkTools.ExtractAny(input.Text));
        List<string> fresh = new List<string>();
        foreach (string link in links) {
            if (!existing.Contains(link)) {
                existing.Add(link);
                fresh.Add(link);
            }
        }
        if (fresh.Count > 0) {
            string prefix = string.IsNullOrEmpty(input.Text) ? "" : Environment.NewLine;
            input.AppendText(prefix + string.Join(Environment.NewLine, fresh.ToArray()));
            Print(string.Format("已加入 {0} 条链接；点击「开始下载」时处理。", fresh.Count));
        }
    }

    void PasteLinks() {
        if (!Clipboard.ContainsText()) {
            MessageBox.Show(this, "视频号卡片或 #视频号 口令不等于分享网址。请在视频的分享菜单寻找“复制链接”。", "剪贴板里没有网址", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        List<string> links = LinkTools.ExtractAny(Clipboard.GetText());
        if (links.Count == 0) {
            MessageBox.Show(this, "视频号卡片或 #视频号 口令不等于分享网址。请在视频的分享菜单寻找“复制链接”。", "剪贴板里没有网址", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        AddLinks(links);
        List<string> unknown = LinkTools.UnknownPlatform(links);
        if (unknown.Count > 0) {
            Print(string.Format("其中 {0} 条不在已知平台列表内，将交给内核通用解析尝试，未必成功。", unknown.Count));
        }
    }

    void ToggleCollection() {
        if (collect.Checked) {
            try { lastClipboard = Clipboard.ContainsText() ? Clipboard.GetText() : ""; } catch { lastClipboard = ""; }
            clipboard.Start();
            if (running == null) statusLabel.Text = "正在收集复制的链接";
            Print("已开启链接收集：仅加入支持平台的网址，不会自动下载。");
            if (!string.IsNullOrEmpty(lastClipboard)) AddLinks(LinkTools.ExtractKnown(lastClipboard));
        } else {
            clipboard.Stop();
            if (running == null) statusLabel.Text = "准备就绪";
            Print("已停止链接收集。");
        }
    }

    void AddLocalFiles() {
        using (OpenFileDialog d = new OpenFileDialog()) {
            d.Multiselect = true;
            d.Filter = "视频/书签|*.mp4;*.mkv;*.webm;*.mov;*.webloc;*.url|所有文件|*.*";
            if (d.ShowDialog(this) == DialogResult.OK) {
                foreach (string f in d.FileNames) {
                    if (!Array.Exists(input.Lines, delegate(string x) { return x == f; })) {
                        input.AppendText((input.Text.Length == 0 ? "" : Environment.NewLine) + f);
                    }
                }
            }
        }
    }

    void ChooseFolder() {
        using (FolderBrowserDialog d = new FolderBrowserDialog()) {
            if (Directory.Exists(folder.Text)) d.SelectedPath = folder.Text;
            if (d.ShowDialog(this) == DialogResult.OK) {
                folder.Text = d.SelectedPath;
                SaveFolderSetting();
            }
        }
    }

    void SaveFolderSetting() {
        if (!string.IsNullOrWhiteSpace(folder.Text)) {
            settings.OutputFolder = folder.Text.Trim();
            settings.Save();
        }
    }

    void OpenFolder() {
        try {
            string target = folder.Text.Trim();
            if (string.IsNullOrEmpty(target)) return;
            Directory.CreateDirectory(target);
            Process.Start("explorer.exe", Quote(target));
        } catch (Exception ex) {
            MessageBox.Show(this, ex.Message, "无法打开目录", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    void ShowHelp() {
        string helpHtml = Path.Combine(root, "docs", "使用说明.html");
        if (File.Exists(helpHtml)) {
            try { Process.Start(new ProcessStartInfo(helpHtml) { UseShellExecute = true }); return; } catch { }
        }
        MessageBox.Show(this,
            "无需选择平台：粘贴抖音、B站、YouTube、快手、小红书、TikTok、微博、视频号分享链接或短链接，拾影自动识别。\n\n" +
            "• 附加项全不勾 = 快速「仅下载」\n" +
            "• 勾选「提取文字」自动导出 SRT / TXT / MD / JSON\n" +
            "• 勾选「抽帧与画面 OCR 互校」与「视频切片」可自由组合\n" +
            "• 展开「高级与平台选项」可配置登录浏览器、YouTube 登录态、aria2 加速（内置 DASH 无损混流）、抖音直连与视频号采集",
            "平台与帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public static string Quote(string value) {
        StringBuilder b = new StringBuilder();
        b.Append('"');
        int slashes = 0;
        foreach (char c in value) {
            if (c == '\\') { slashes++; continue; }
            if (c == '"') { b.Append('\\', slashes * 2 + 1); b.Append(c); slashes = 0; continue; }
            b.Append('\\', slashes);
            slashes = 0;
            b.Append(c);
        }
        b.Append('\\', slashes * 2);
        b.Append('"');
        return b.ToString();
    }

    async Task Run() {
        if (running != null) return;
        if (string.IsNullOrWhiteSpace(input.Text)) {
            MessageBox.Show(this, "先粘贴链接，或点击「添加本地视频」。", "还没有链接或视频", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        SaveFolderSetting();
        log.Clear();
        cancelRequested = false;

        int computedMode = optOcr.Checked ? 2 : (optText.Checked ? 1 : 0);
        string computedSlice = optSlice.Checked ? new string[] { "fixed", "scene", "subtitle" }[sliceMode.SelectedIndex] : "none";
        string selectedCookie = new string[] { "edge,chrome", "chrome,edge", "edge", "chrome", "none" }[cookies.SelectedIndex];

        Dictionary<string, object> basePayload = new Dictionary<string, object>();
        basePayload["text"] = input.Text;
        basePayload["folder"] = folder.Text.Trim();
        basePayload["mode"] = computedMode;
        basePayload["max_res"] = new int[] { 1080, 720, 2160 }[quality.SelectedIndex];
        basePayload["cookies"] = selectedCookie;
        basePayload["youtube_backend"] = new string[] { "core", "auto", "aria2" }[strategy.SelectedIndex];
        basePayload["youtube_cookies"] = youtubeCookies.Checked;
        basePayload["language"] = new string[] { "auto", "zh", "en" }[language.SelectedIndex];
        basePayload["force"] = force.Checked;
        basePayload["redownload"] = redownload.Checked;
        basePayload["douyin_direct"] = douyinDirect.Checked;
        basePayload["note_to_video"] = noteToVideo.Checked;
        basePayload["tiktok"] = fallback.Checked ? "tikwm" : "direct";
        basePayload["frame_precision"] = new string[] { "standard", "coarse", "fine", "ultra" }[framePrecision.SelectedIndex];
        basePayload["slice_mode"] = computedSlice;

        try {
            SetRunningState(true, "正在检查列表…");
            Dictionary<string, object> probePayload = new Dictionary<string, object>();
            probePayload["action"] = "probe";
            probePayload["text"] = input.Text;
            probePayload["folder"] = folder.Text.Trim();
            probePayload["cookies"] = selectedCookie;
            probePayload["youtube_cookies"] = youtubeCookies.Checked;
            probePayload["douyin_direct"] = douyinDirect.Checked;

            string marker = "@@VX_PLAYLISTS@@";
            string probeJson = null;
            int probeCode = await RunRunner(probePayload, delegate(string line) {
                if (line != null && line.StartsWith(marker)) probeJson = line.Substring(marker.Length);
                else Print(line);
            });
            if (cancelRequested || probeCode == 130) {
                SetRunningState(false, "已取消");
                Print("已取消。");
                return;
            }

            List<object> chosen = new List<object>();
            if (!string.IsNullOrEmpty(probeJson)) {
                List<object> found = json.Deserialize<List<object>>(probeJson);
                if (found != null && found.Count > 0) {
                    foreach (object obj in found) {
                        Dictionary<string, object> item = obj as Dictionary<string, object>;
                        if (item == null) continue;
                        Dictionary<string, object> picked = PlaylistDialog.Pick(this, item, currentTheme);
                        if (picked == null) {
                            SetRunningState(false, "已取消");
                            Print("已取消列表下载。");
                            return;
                        }
                        chosen.Add(picked);
                    }
                }
            }

            SetRunningState(true, "正在处理…");
            basePayload["playlists"] = chosen;
            int exitCode = await RunRunner(basePayload, Print);
            string finalStatus = (cancelRequested || exitCode == 130) ? "已取消" : (exitCode == 0 ? "全部完成" : "部分未完成，请看日志");
            SetRunningState(false, finalStatus);
            Print("任务进程退出码：" + exitCode);
        } catch (Exception e) {
            SetRunningState(false, "启动失败");
            Print(e.Message);
        } finally {
            running = null;
            start.Enabled = true;
            cancel.Enabled = false;
            statusDot.DotColor = currentTheme.Accent;
            statusDot.Invalidate();
        }
    }

    void SetRunningState(bool active, string statusText) {
        start.Enabled = !active;
        cancel.Enabled = active;
        statusLabel.Text = statusText;
        statusDot.DotColor = active ? currentTheme.Danger : currentTheme.Accent;
        statusDot.Invalidate();
    }

    async Task<int> RunRunner(Dictionary<string, object> payload, Action<string> onLine) {
        string pythonExe = Path.Combine(root, "runtime", "python.exe");
        string runnerPy = Path.Combine(root, "runner.py");
        if (!File.Exists(pythonExe) || !File.Exists(runnerPy)) {
            throw new FileNotFoundException("安装包内运行环境缺失，请重新下载完整安装包。");
        }
        ProcessStartInfo psi = new ProcessStartInfo(pythonExe, "-X utf8 -B -u " + Quote(runnerPy));
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardInput = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        psi.StandardOutputEncoding = Encoding.UTF8;
        psi.StandardErrorEncoding = Encoding.UTF8;
        psi.WorkingDirectory = root;
        psi.EnvironmentVariables["PYTHONUTF8"] = "1";
        psi.EnvironmentVariables["PYTHONDONTWRITEBYTECODE"] = "1";

        running = new Process();
        running.StartInfo = psi;
        running.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) onLine(e.Data); };
        running.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) Print(e.Data); };
        running.Start();
        running.BeginOutputReadLine();
        running.BeginErrorReadLine();
        running.StandardInput.Write(json.Serialize(payload));
        running.StandardInput.Close();

        Process proc = running;
        await Task.Run(delegate { proc.WaitForExit(); });
        return proc.ExitCode;
    }

    void Print(string s) {
        if (s == null || IsDisposed) return;
        string cleaned = s.Replace("\r", "");
        Action append = delegate {
            if (IsDisposed) return;
            if (log.TextLength > 120000) {
                log.Text = log.Text.Substring(log.TextLength - 100000);
            }
            log.AppendText(cleaned + Environment.NewLine);
        };
        if (InvokeRequired) BeginInvoke(append);
        else append();
    }

    void Stop() {
        if (running == null) return;
        cancelRequested = true;
        statusLabel.Text = "正在取消…";
        try {
            ProcessStartInfo psi = new ProcessStartInfo("taskkill.exe", "/PID " + running.Id + " /T /F");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            Process.Start(psi).WaitForExit();
            Print("已取消拾影处理。");
        } catch { }
    }
}

class WxWindow : Form {
    string root;
    TextBox log = new TextBox();
    ComboBox history = new ComboBox();
    Process service;
    List<Dictionary<string, object>> items = new List<Dictionary<string, object>>();
    JavaScriptSerializer json = new JavaScriptSerializer();

    public WxWindow(string r, ThemeSpec theme) {
        root = r;
        Text = "视频号采集 · 试验";
        Font = new Font("Microsoft YaHei UI", 9.2f);
        Width = 780;
        Height = 460;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = theme.WindowBg;
        ForeColor = theme.BodyText;

        FlowLayoutPanel top = new FlowLayoutPanel();
        top.Dock = DockStyle.Top;
        top.AutoSize = true;
        top.Padding = new Padding(10, 10, 10, 8);
        Controls.Add(top);

        log.Multiline = true;
        log.ReadOnly = true;
        log.Dock = DockStyle.Fill;
        log.ScrollBars = ScrollBars.Vertical;
        log.BorderStyle = BorderStyle.FixedSingle;
        log.Font = new Font("Consolas", 9.5f);
        log.BackColor = theme.InputBg;
        log.ForeColor = theme.LogText;
        Controls.Add(log);
        log.BringToFront();

        AddThemedButton(top, "启动服务", theme, delegate {
            if (service != null && !service.HasExited) return;
            string stateDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Shiying", "WxBridge");
            service = Process.Start(Info("serve --port 2022 --state " + Shiying.Quote(stateDir), false));
            log.Text = "服务启动请求已发送。不会安装证书或修改代理；仍需检查页面连接。";
        });
        AddThemedButton(top, "停止本窗口服务", theme, delegate { StopService(); });
        AddThemedButton(top, "检查连接", theme, async () => { log.Text = await Call("status --port 2022"); });
        AddThemedButton(top, "最近观看", theme, async () => {
            string text = await Call("history --port 2022");
            log.Text = text;
            try {
                Dictionary<string, object> d = json.Deserialize<Dictionary<string, object>>(text);
                items.Clear();
                history.Items.Clear();
                if (d != null && d.ContainsKey("items")) {
                    foreach (object o in (IEnumerable)d["items"]) {
                        Dictionary<string, object> item = (Dictionary<string, object>)o;
                        items.Add(item);
                        history.Items.Add(item["author"] + " · " + item["title"]);
                    }
                }
                if (items.Count > 0) history.SelectedIndex = 0;
            } catch { }
        });

        history.Width = 450;
        history.DropDownStyle = ComboBoxStyle.DropDownList;
        history.BackColor = theme.InputBg;
        history.ForeColor = theme.BodyText;
        top.Controls.Add(history);

        AddThemedButton(top, "取得并复制链接", theme, async () => {
            if (history.SelectedIndex < 0) return;
            string text = await Call("share --port 2022 --oid " + Shiying.Quote(Convert.ToString(items[history.SelectedIndex]["id"])));
            log.Text = text;
            try {
                Dictionary<string, object> d = json.Deserialize<Dictionary<string, object>>(text);
                if (d != null && d.ContainsKey("share_url")) Clipboard.SetText(Convert.ToString(d["share_url"]));
            } catch { }
        });

        FormClosed += delegate { StopService(); };
    }

    static void AddThemedButton(Control p, string title, ThemeSpec t, Action action) {
        Button b = new Button();
        b.Text = title;
        b.AutoSize = true;
        b.FlatStyle = FlatStyle.Flat;
        b.BackColor = t.CardBg;
        b.ForeColor = t.BodyText;
        b.FlatAppearance.BorderColor = t.CardBorder;
        b.Click += delegate { action(); };
        p.Controls.Add(b);
    }

    void StopService() {
        if (service != null && !service.HasExited) {
            try {
                ProcessStartInfo psi = new ProcessStartInfo("taskkill.exe", "/PID " + service.Id + " /T /F");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                Process.Start(psi).WaitForExit();
            } catch { }
        }
    }

    ProcessStartInfo Info(string args, bool capture) {
        ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(root, "runtime", "python.exe"), "-X utf8 -B " + Shiying.Quote(Path.Combine(root, "wx_bridge.py")) + " " + args);
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = capture;
        psi.RedirectStandardError = capture;
        psi.StandardOutputEncoding = capture ? Encoding.UTF8 : null;
        psi.WorkingDirectory = root;
        return psi;
    }

    async Task<string> Call(string args) {
        try {
            return await Task.Run(delegate {
                using (Process p = Process.Start(Info(" " + args, true))) {
                    string s = p.StandardOutput.ReadToEnd();
                    string e = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    return s.Length > 0 ? s : e;
                }
            });
        } catch (Exception e) {
            return e.Message;
        }
    }
}

class PlaylistDialog {
    public static Dictionary<string, object> Pick(IWin32Window owner, Dictionary<string, object> info, ThemeSpec theme) {
        IList entries = info.ContainsKey("entries") ? (IList)info["entries"] : new List<object>();
        string title = info.ContainsKey("title") ? Convert.ToString(info["title"]) : "播放列表";
        bool hasCurrent = info.ContainsKey("current_url") && !string.IsNullOrEmpty(Convert.ToString(info["current_url"]));

        using (Form dlg = new Form()) {
            dlg.Text = "发现播放列表 / 合集";
            dlg.Font = new Font("Microsoft YaHei UI", 9.5f);
            dlg.Width = 660;
            dlg.Height = 520;
            dlg.StartPosition = FormStartPosition.CenterParent;
            dlg.BackColor = theme.WindowBg;
            dlg.ForeColor = theme.BodyText;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.Padding = new Padding(14);
            dlg.Controls.Add(layout);

            Label header = new Label();
            header.Text = title + "（共 " + entries.Count + " 条）— 勾选需要下载的条目：";
            header.AutoSize = true;
            header.ForeColor = theme.TitleText;
            header.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            header.Margin = new Padding(0, 0, 0, 8);
            layout.Controls.Add(header);

            CheckedListBox list = new CheckedListBox();
            list.Dock = DockStyle.Fill;
            list.CheckOnClick = true;
            list.BackColor = theme.InputBg;
            list.ForeColor = theme.BodyText;
            list.BorderStyle = BorderStyle.FixedSingle;
            List<int> idxs = new List<int>();
            foreach (Dictionary<string, object> e in entries) {
                int idx = Convert.ToInt32(e["index"]);
                idxs.Add(idx);
                list.Items.Add(idx + ". " + Convert.ToString(e["title"]), true);
            }
            layout.Controls.Add(list);

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Fill;
            bar.AutoSize = true;
            bar.FlowDirection = FlowDirection.RightToLeft;
            bar.Margin = new Padding(0, 10, 0, 0);
            layout.Controls.Add(bar);

            Dictionary<string, object> result = null;
            Button btnCancel = MakeDlgButton("取消", theme, false);
            btnCancel.Click += delegate { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };
            bar.Controls.Add(btnCancel);

            Button btnSelected = MakeDlgButton("下载勾选", theme, true);
            btnSelected.Click += delegate {
                List<int> sel = new List<int>();
                for (int i = 0; i < list.Items.Count; i++) {
                    if (list.GetItemChecked(i)) sel.Add(idxs[i]);
                }
                if (sel.Count == 0) {
                    MessageBox.Show(dlg, "请至少勾选 1 条。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                result = new Dictionary<string, object>(info);
                result["choice"] = "selected";
                result["selected"] = sel;
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            };
            bar.Controls.Add(btnSelected);

            if (hasCurrent) {
                Button btnSingle = MakeDlgButton("仅下载当前条", theme, false);
                btnSingle.Click += delegate {
                    result = new Dictionary<string, object>(info);
                    result["choice"] = "single";
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };
                bar.Controls.Add(btnSingle);
            }

            Button btnNone = MakeDlgButton("全不选", theme, false);
            btnNone.Click += delegate { for (int i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, false); };
            bar.Controls.Add(btnNone);

            Button btnAll = MakeDlgButton("全选", theme, false);
            btnAll.Click += delegate { for (int i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, true); };
            bar.Controls.Add(btnAll);

            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            return dlg.ShowDialog(owner) == DialogResult.OK ? result : null;
        }
    }

    static Button MakeDlgButton(string text, ThemeSpec t, bool primary) {
        Button b = new Button();
        b.Text = text;
        b.AutoSize = true;
        b.FlatStyle = FlatStyle.Flat;
        b.Padding = new Padding(8, 3, 8, 3);
        if (primary) {
            b.BackColor = t.Accent;
            b.ForeColor = Color.White;
            b.FlatAppearance.BorderSize = 0;
        } else {
            b.BackColor = t.CardBg;
            b.ForeColor = t.BodyText;
            b.FlatAppearance.BorderColor = t.CardBorder;
        }
        return b;
    }
}
