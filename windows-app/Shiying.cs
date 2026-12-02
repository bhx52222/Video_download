using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;

class ThemeSpec {
    public string Name;
    public Color Bg, Card, Input, Accent, Danger, Text, Muted;
    public static readonly ThemeSpec[] All = new[]{
        new ThemeSpec{Name="绿红 · 霓虹", Bg=Color.FromArgb(11,17,16), Card=Color.FromArgb(17,26,24), Input=Color.FromArgb(9,14,13), Accent=Color.FromArgb(16,185,129), Danger=Color.FromArgb(239,68,68), Text=Color.FromArgb(236,253,245), Muted=Color.FromArgb(110,231,183)},
        new ThemeSpec{Name="青蓝 · 深空", Bg=Color.FromArgb(10,15,26), Card=Color.FromArgb(17,24,39), Input=Color.FromArgb(7,11,20), Accent=Color.FromArgb(6,182,212), Danger=Color.FromArgb(244,63,94), Text=Color.FromArgb(236,254,255), Muted=Color.FromArgb(103,232,249)},
        new ThemeSpec{Name="紫金 · 极光", Bg=Color.FromArgb(16,11,24), Card=Color.FromArgb(25,18,38), Input=Color.FromArgb(11,7,18), Accent=Color.FromArgb(168,85,247), Danger=Color.FromArgb(245,158,11), Text=Color.FromArgb(250,245,255), Muted=Color.FromArgb(192,132,252)},
        new ThemeSpec{Name="素白 · 极简", Bg=Color.FromArgb(244,246,245), Card=Color.White, Input=Color.FromArgb(250,250,250), Accent=Color.FromArgb(5,150,105), Danger=Color.FromArgb(220,38,38), Text=Color.FromArgb(17,24,39), Muted=Color.FromArgb(75,85,99)}
    };
}

class Shiying : Form {
    TextBox input=new TextBox(), log=new TextBox(), folder=new TextBox();
    ComboBox themeBox=new ComboBox(), quality=new ComboBox(), cookies=new ComboBox(), strategy=new ComboBox(), language=new ComboBox(), framePrecision=new ComboBox(), sliceMode=new ComboBox();
    CheckBox optText=new CheckBox(), optOcr=new CheckBox(), optSlice=new CheckBox();
    CheckBox force=new CheckBox(), redownload=new CheckBox(), collect=new CheckBox(), tikwm=new CheckBox(), douyinDirect=new CheckBox();
    Button start=new Button(), cancel=new Button(), advToggle=new Button();
    Label modeSummary=new Label();
    Panel advPanel=new Panel();
    List<Panel> cards=new List<Panel>();
    Process running;
    string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"resources");
    JavaScriptSerializer json=new JavaScriptSerializer(); Timer clipboard=new Timer(); string lastClipboard="";
    [STAThread] static void Main(){Application.EnableVisualStyles();Application.Run(new Shiying());}

    public Shiying(){
        Text="拾影视频下载器 1.6.0 · Windows 测试版"; Width=940; Height=820;
        var panel=new TableLayoutPanel(){Dock=DockStyle.Fill,ColumnCount=1,RowCount=8,Padding=new Padding(14)}; Controls.Add(panel);

        // 顶部标题与皮肤切换
        var header=new FlowLayoutPanel(){AutoSize=true,Dock=DockStyle.Fill};
        header.Controls.Add(new Label(){Text="拾影  ·  把视频存下来，把内容留下来。",Font=new Font("Microsoft YaHei UI",13,FontStyle.Bold),AutoSize=true,Margin=new Padding(0,4,24,4)});
        header.Controls.Add(new Label(){Text="皮肤：",AutoSize=true,Margin=new Padding(0,8,4,0)});
        Setup(header,themeBox,new[]{"绿红 · 霓虹","青蓝 · 深空","紫金 · 极光","素白 · 极简"},120);
        themeBox.SelectedIndexChanged+=(s,e)=>ApplyTheme(ThemeSpec.All[Math.Max(0,themeBox.SelectedIndex)]);
        panel.Controls.Add(header);

        // 输入区
        input.Multiline=true; input.ScrollBars=ScrollBars.Vertical; input.Dock=DockStyle.Fill; input.Height=120; input.BorderStyle=BorderStyle.FixedSingle;
        panel.Controls.Add(input);
        var buttons=new FlowLayoutPanel(){AutoSize=true,Dock=DockStyle.Fill}; panel.Controls.Add(buttons);
        AddButton(buttons,"粘贴链接",()=>{if(Clipboard.ContainsText())Append(Clipboard.GetText());});
        AddButton(buttons,"添加本地视频",()=>{using(var d=new OpenFileDialog(){Multiselect=true,Filter="视频/书签|*.mp4;*.mkv;*.webm;*.mov;*.webloc;*.url|所有文件|*.*"})if(d.ShowDialog()==DialogResult.OK)foreach(string f in d.FileNames)Append(f);});
        AddButton(buttons,"清空输入",()=>input.Clear());
        collect.Text="监听剪贴板"; collect.AutoSize=true; collect.Margin=new Padding(10,6,10,0); buttons.Controls.Add(collect);
        AddButton(buttons,"平台与帮助",()=>MessageBox.Show("无需选择平台：粘贴抖音、B站、YouTube、快手、小红书、视频号分享链接或短链接，拾影自动识别。不勾选附加任务即执行快速「仅下载」。", "平台与帮助"));
        clipboard.Interval=1000; clipboard.Tick+=(s,e)=>{try{if(collect.Checked && Clipboard.ContainsText()){string t=Clipboard.GetText();if(t!=lastClipboard){lastClipboard=t;foreach(string u in SafeLinks(t))Append(u);}}}catch{}}; clipboard.Start();

        // 核心任务卡片（不勾 = 仅下载）
        var coreCard=new FlowLayoutPanel(){AutoSize=true,Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(10)};
        cards.Add(coreCard); panel.Controls.Add(coreCard);
        var coreRow0=new FlowLayoutPanel(){AutoSize=true};
        coreRow0.Controls.Add(new Label(){Text="画质上限：",AutoSize=true,Margin=new Padding(0,6,4,0)});
        Setup(coreRow0,quality,new[]{"720p","1080p","2160p"},100); quality.SelectedIndex=1;
        modeSummary.Text="当前模式：仅下载"; modeSummary.AutoSize=true; modeSummary.Font=new Font("Microsoft YaHei UI",9,FontStyle.Bold); modeSummary.Margin=new Padding(20,6,0,0);
        coreRow0.Controls.Add(modeSummary); coreCard.Controls.Add(coreRow0);

        var coreRow1=new FlowLayoutPanel(){AutoSize=true};
        optText.Text="提取文字（字幕/转写 → TXT/MD/JSON）"; optText.AutoSize=true; optText.Width=290; optText.CheckedChanged+=(s,e)=>SyncTaskControls();
        coreRow1.Controls.Add(optText); Setup(coreRow1,language,new[]{"自动语种","中文","英文"},120); coreCard.Controls.Add(coreRow1);

        var coreRow2=new FlowLayoutPanel(){AutoSize=true};
        optOcr.Text="抽帧与画面 OCR 互校"; optOcr.AutoSize=true; optOcr.Width=290; optOcr.CheckedChanged+=(s,e)=>SyncTaskControls();
        coreRow2.Controls.Add(optOcr); Setup(coreRow2,framePrecision,new[]{"标准抽帧(15s)","粗略抽帧(30s)","精细抽帧(5s)","超精细(2s)"},140); coreCard.Controls.Add(coreRow2);

        var coreRow3=new FlowLayoutPanel(){AutoSize=true};
        optSlice.Text="视频切片（导出 MP4 片段）"; optSlice.AutoSize=true; optSlice.Width=290; optSlice.CheckedChanged+=(s,e)=>SyncTaskControls();
        coreRow3.Controls.Add(optSlice); Setup(coreRow3,sliceMode,new[]{"定长切片(60s)","按场景切片","按字幕语义切片"},140);
        sliceMode.SelectedIndexChanged+=(s,e)=>SyncTaskControls(); coreCard.Controls.Add(coreRow3);

        // 可折叠：高级与平台选项
        var advWrap=new FlowLayoutPanel(){AutoSize=true,Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false};
        advToggle.Text="▸ 高级与平台选项（点击展开）"; advToggle.AutoSize=true; advToggle.FlatStyle=FlatStyle.Flat;
        advToggle.Click+=(s,e)=>{advPanel.Visible=!advPanel.Visible; advToggle.Text=advPanel.Visible?"▾ 高级与平台选项":"▸ 高级与平台选项（点击展开）";};
        advWrap.Controls.Add(advToggle);
        var advFlow=new FlowLayoutPanel(){AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(8)};
        var advR1=new FlowLayoutPanel(){AutoSize=true};
        advR1.Controls.Add(new Label(){Text="登录浏览器：",AutoSize=true,Margin=new Padding(0,6,4,0)});
        Setup(advR1,cookies,new[]{"Edge、Chrome","Chrome、Edge","Edge","Chrome","不使用登录态"},140);
        force.Text="重跑文字/切片"; force.AutoSize=true; redownload.Text="重下视频(备份旧版)"; redownload.AutoSize=true;
        advR1.Controls.Add(force); advR1.Controls.Add(redownload); advFlow.Controls.Add(advR1);
        var advR2=new FlowLayoutPanel(){AutoSize=true};
        advR2.Controls.Add(new Label(){Text="YouTube：",AutoSize=true,Margin=new Padding(0,6,4,0)});
        Setup(advR2,strategy,new[]{"内核下载","失败后用 aria2","直接用 aria2"},140);
        douyinDirect.Text="抖音直连（代理不可用时）"; douyinDirect.AutoSize=true; tikwm.Text="TikTok 备用 (TikWM)"; tikwm.AutoSize=true;
        advR2.Controls.Add(douyinDirect); advR2.Controls.Add(tikwm); advFlow.Controls.Add(advR2);
        var advR3=new FlowLayoutPanel(){AutoSize=true};
        advR3.Controls.Add(new Label(){Text="微信视频号：",AutoSize=true,Margin=new Padding(0,6,4,0)});
        AddButton(advR3,"打开视频号采集窗口（试验）…",()=>new WxWindow(root).Show());
        advFlow.Controls.Add(advR3);
        advPanel.AutoSize=true; advPanel.Visible=false; advPanel.Controls.Add(advFlow); cards.Add(advPanel);
        advWrap.Controls.Add(advPanel); panel.Controls.Add(advWrap);

        // 保存路径与操作按钮
        var path=new FlowLayoutPanel(){AutoSize=true,Dock=DockStyle.Fill}; panel.Controls.Add(path);
        folder.Width=540; folder.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"VideoExtract"); path.Controls.Add(folder);
        AddButton(path,"保存目录",()=>{using(var d=new FolderBrowserDialog())if(d.ShowDialog()==DialogResult.OK)folder.Text=d.SelectedPath;});
        AddButton(path,"打开结果",()=>{Directory.CreateDirectory(folder.Text);Process.Start("explorer.exe",Quote(folder.Text));});
        start.Text="开始下载"; start.AutoSize=true; start.FlatStyle=FlatStyle.Flat; start.Click+=async(s,e)=>await Run(); path.Controls.Add(start);
        cancel.Text="取消"; cancel.AutoSize=true; cancel.FlatStyle=FlatStyle.Flat; cancel.Enabled=false; cancel.Click+=(s,e)=>Stop(); path.Controls.Add(cancel);

        // 日志终端
        log.Multiline=true; log.ReadOnly=true; log.ScrollBars=ScrollBars.Both; log.Dock=DockStyle.Fill; log.BorderStyle=BorderStyle.FixedSingle; log.Font=new Font("Consolas",9.5f);
        panel.Controls.Add(log);
        panel.Controls.Add(new Label(){Text="支持统一短链、结构化文字导出、精细化视频切片；aria2 免费内置支持 DASH 无损混流。",AutoSize=true});
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize)); panel.RowStyles.Add(new RowStyle(SizeType.Absolute,120));
        for(int i=0;i<4;i++) panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent,100)); panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        SyncTaskControls();
        ApplyTheme(ThemeSpec.All[0]);
        FormClosing+=(s,e)=>{Stop();clipboard.Stop();};
    }

    void ApplyTheme(ThemeSpec t){
        BackColor=t.Bg; ForeColor=t.Text;
        ApplyRecurse(this,t);
        foreach(var c in cards){c.BackColor=t.Card; c.ForeColor=t.Text;}
        input.BackColor=t.Input; input.ForeColor=t.Text;
        log.BackColor=t.Input; log.ForeColor=t.Muted;
        folder.BackColor=t.Input; folder.ForeColor=t.Text;
        start.BackColor=t.Accent; start.ForeColor=Color.White;
        cancel.BackColor=t.Danger; cancel.ForeColor=Color.White;
        modeSummary.ForeColor=t.Accent;
        advToggle.ForeColor=t.Accent; advToggle.BackColor=t.Card;
    }

    void ApplyRecurse(Control parent, ThemeSpec t){
        foreach(Control c in parent.Controls){
            if(c is Label || c is CheckBox){c.ForeColor=t.Text; c.BackColor=Color.Transparent;}
            else if(c is Button && c!=start && c!=cancel && c!=advToggle){c.BackColor=t.Card; c.ForeColor=t.Text;}
            else if(c is ComboBox){c.BackColor=t.Input; c.ForeColor=t.Text;}
            if(c.HasChildren) ApplyRecurse(c,t);
        }
    }

    void SyncTaskControls(){
        if(optOcr.Checked && !optText.Checked) optText.Checked=true;
        if(optSlice.Checked && sliceMode.SelectedIndex==2 && !optText.Checked) optText.Checked=true;
        language.Enabled=optText.Checked;
        framePrecision.Enabled=optOcr.Checked;
        sliceMode.Enabled=optSlice.Checked;
        var parts=new List<string>();
        if(optText.Checked) parts.Add("提取文字");
        if(optOcr.Checked) parts.Add("OCR 互校");
        if(optSlice.Checked) parts.Add("视频切片");
        modeSummary.Text=parts.Count==0?"当前模式：仅下载":"当前模式：下载 + "+string.Join(" + ",parts.ToArray());
    }

    static void Setup(Control p,ComboBox box,string[] items,int width=140){box.DropDownStyle=ComboBoxStyle.DropDownList;box.Items.AddRange(items);box.SelectedIndex=0;box.Width=width;p.Controls.Add(box);}
    public static void AddButton(Control p,string title,Action action){var b=new Button(){Text=title,AutoSize=true,FlatStyle=FlatStyle.Flat};b.Click+=(s,e)=>action();p.Controls.Add(b);}
    void Append(string s){if(!Array.Exists(input.Lines,x=>x==s))input.AppendText((input.Text.Length==0?"":Environment.NewLine)+s);}
    static IEnumerable<string> SafeLinks(string text){
        foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text,@"https?://[^\s<>""“”]+")){
            string value=m.Value.TrimEnd('，','。','；','！','、','）',')',']','}','】','》','？','!','?');Uri u;
            if(!Uri.TryCreate(value,UriKind.Absolute,out u)||u.UserInfo.Length>0)continue;
            foreach(string domain in new[]{"youtube.com","youtu.be","bilibili.com","b23.tv","douyin.com","xiaohongshu.com","xhslink.com","weibo.com","weibo.cn","kuaishou.com","instagram.com","tiktok.com","x.com","twitter.com","weixin.qq.com","channels.weixin.qq.com","mp.weixin.qq.com"})
                if(u.Host==domain||u.Host.EndsWith("."+domain)){yield return value;break;}
        }
    }
    public static string Quote(string value){
        var b=new StringBuilder();b.Append('"');int slashes=0;
        foreach(char c in value){
            if(c=='\\'){slashes++;continue;}
            if(c=='"'){b.Append('\\',slashes*2+1);b.Append(c);slashes=0;continue;}
            b.Append('\\',slashes);slashes=0;b.Append(c);
        }
        b.Append('\\',slashes*2);b.Append('"');return b.ToString();
    }
    async Task Run(){
        if(running!=null)return;log.Clear();
        int computedMode=optOcr.Checked?2:(optText.Checked?1:0);
        string computedSlice=optSlice.Checked?new[]{"fixed","scene","subtitle"}[sliceMode.SelectedIndex]:"none";
        var basePayload=new Dictionary<string,object>{{"text",input.Text},{"folder",folder.Text},{"mode",computedMode},{"max_res",new[]{720,1080,2160}[quality.SelectedIndex]},{"cookies",new[]{"edge,chrome","chrome,edge","edge","chrome","none"}[cookies.SelectedIndex]},{"youtube_backend",new[]{"core","auto","aria2"}[strategy.SelectedIndex]},{"language",new[]{"auto","zh","en"}[language.SelectedIndex]},{"force",force.Checked},{"redownload",redownload.Checked},{"douyin_direct",douyinDirect.Checked},{"tiktok",tikwm.Checked?"auto":"direct"},{"frame_precision",new[]{"standard","coarse","fine","ultra"}[framePrecision.SelectedIndex]},{"slice_mode",computedSlice}};
        try{
            start.Enabled=false;cancel.Enabled=true;
            var probePayload=new Dictionary<string,object>(basePayload);probePayload["action"]="probe";
            string marker="@@VX_PLAYLISTS@@";string probeJson=null;
            var probeCode=await RunRunner(probePayload,line=>{if(line!=null&&line.StartsWith(marker))probeJson=line.Substring(marker.Length);else Print(line);});
            if(probeCode==130){Print("已取消。");return;}
            var chosen=new List<object>();
            if(!string.IsNullOrEmpty(probeJson)){
                var found=json.Deserialize<List<object>>(probeJson);
                if(found!=null&&found.Count>0){
                    foreach(Dictionary<string,object> item in found){
                        var picked=PlaylistDialog.Pick(this,item);
                        if(picked==null){Print("已取消列表下载。");return;}
                        chosen.Add(picked);
                    }
                }
            }
            basePayload["playlists"]=chosen;
            var exitCode=await RunRunner(basePayload,Print);
            Print("任务进程退出码："+exitCode);
        }catch(Exception e){Print(e.Message);}finally{running=null;start.Enabled=true;cancel.Enabled=false;}
    }
    async Task<int> RunRunner(Dictionary<string,object> payload,Action<string> onLine){
        var psi=new ProcessStartInfo(Path.Combine(root,"runtime","python.exe"),"-X utf8 -B -u "+Quote(Path.Combine(root,"runner.py"))){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=root};
        psi.EnvironmentVariables["PYTHONUTF8"]="1";psi.EnvironmentVariables["PYTHONDONTWRITEBYTECODE"]="1";
        running=new Process(){StartInfo=psi};
        running.OutputDataReceived+=(s,e)=>{if(e.Data!=null)onLine(e.Data);};
        running.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)Print(e.Data);};
        running.Start();running.BeginOutputReadLine();running.BeginErrorReadLine();
        running.StandardInput.Write(json.Serialize(payload));running.StandardInput.Close();
        var proc=running;await Task.Run(()=>proc.WaitForExit());return proc.ExitCode;
    }
    void Print(string s){if(s==null||IsDisposed)return;BeginInvoke(new Action(()=>log.AppendText(s+Environment.NewLine)));}
    void Stop(){if(running==null)return;try{Process.Start(new ProcessStartInfo("taskkill.exe","/PID "+running.Id+" /T /F"){UseShellExecute=false,CreateNoWindow=true}).WaitForExit();Print("已取消拾影处理。");}catch{}}
}
class WxWindow:Form {
    string root;TextBox log=new TextBox();ComboBox history=new ComboBox();Process service;List<Dictionary<string,object>> items=new List<Dictionary<string,object>>();JavaScriptSerializer json=new JavaScriptSerializer();
    public WxWindow(string r){root=r;Text="视频号采集 · 试验";Width=760;Height=440;var top=new FlowLayoutPanel(){Dock=DockStyle.Top,AutoSize=true};Controls.Add(top);log.Multiline=true;log.ReadOnly=true;log.Dock=DockStyle.Fill;log.ScrollBars=ScrollBars.Vertical;Controls.Add(log);log.BringToFront();
        Shiying.AddButton(top,"启动服务",()=>{if(service!=null&&!service.HasExited)return;service=Process.Start(Info("serve --port 2022 --state "+Shiying.Quote(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Shiying","WxBridge")),false));log.Text="服务启动请求已发送。不会安装证书或修改代理；仍需检查页面连接。";});
        Shiying.AddButton(top,"停止本窗口服务",()=>{StopService();});
        Shiying.AddButton(top,"检查连接",async()=>log.Text=await Call("status --port 2022"));
        Shiying.AddButton(top,"最近观看",async()=>{string text=await Call("history --port 2022");log.Text=text;var d=json.Deserialize<Dictionary<string,object>>(text);items.Clear();history.Items.Clear();if(d.ContainsKey("items"))foreach(var o in (System.Collections.IEnumerable)d["items"]){var item=(Dictionary<string,object>)o;items.Add(item);history.Items.Add(item["author"]+" · "+item["title"]);}if(items.Count>0)history.SelectedIndex=0;});
        history.Width=450;top.Controls.Add(history);Shiying.AddButton(top,"取得并复制链接",async()=>{if(history.SelectedIndex<0)return;string text=await Call("share --port 2022 --oid "+Shiying.Quote(Convert.ToString(items[history.SelectedIndex]["id"])));log.Text=text;var d=json.Deserialize<Dictionary<string,object>>(text);if(d.ContainsKey("share_url"))Clipboard.SetText(Convert.ToString(d["share_url"]));});
        FormClosed+=(s,e)=>{StopService();};
    }
    void StopService(){if(service!=null&&!service.HasExited)Process.Start(new ProcessStartInfo("taskkill.exe","/PID "+service.Id+" /T /F"){UseShellExecute=false,CreateNoWindow=true}).WaitForExit();}
    ProcessStartInfo Info(string args,bool capture){return new ProcessStartInfo(Path.Combine(root,"runtime","python.exe"),"-X utf8 -B "+Shiying.Quote(Path.Combine(root,"wx_bridge.py"))+" "+args) {UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=capture,RedirectStandardError=capture,StandardOutputEncoding=capture?Encoding.UTF8:null,WorkingDirectory=root};}
    async Task<string> Call(string args){try{return await Task.Run(()=>{using(var p=Process.Start(Info(" "+args,true))){string s=p.StandardOutput.ReadToEnd();string e=p.StandardError.ReadToEnd();p.WaitForExit();return s.Length>0?s:e;}});}catch(Exception e){return e.Message;}}
}
class PlaylistDialog {
    public static Dictionary<string,object> Pick(IWin32Window owner, Dictionary<string,object> info){
        var entries=info.ContainsKey("entries")?(System.Collections.IList)info["entries"]:new List<object>();
        string title=info.ContainsKey("title")?Convert.ToString(info["title"]):"播放列表";
        bool hasCurrent=info.ContainsKey("current_url")&&!string.IsNullOrEmpty(Convert.ToString(info["current_url"]));
        using(var dlg=new Form(){Text="发现播放列表 / 合集",Width=640,Height=500,StartPosition=FormStartPosition.CenterParent}){
            var layout=new TableLayoutPanel(){Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(10)};dlg.Controls.Add(layout);
            layout.Controls.Add(new Label(){Text=title+"（共 "+entries.Count+" 条）— 勾选需要下载的条目：",AutoSize=true});
            var list=new CheckedListBox(){Dock=DockStyle.Fill,CheckOnClick=true};
            var idxs=new List<int>();
            foreach(Dictionary<string,object> e in entries){
                int idx=Convert.ToInt32(e["index"]);idxs.Add(idx);
                list.Items.Add(idx+". "+Convert.ToString(e["title"]),true);
            }
            layout.Controls.Add(list);
            var bar=new FlowLayoutPanel(){Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.RightToLeft};layout.Controls.Add(bar);
            Dictionary<string,object> result=null;
            var btnCancel=new Button(){Text="取消",AutoSize=true};btnCancel.Click+=(s,e)=>{dlg.DialogResult=DialogResult.Cancel;dlg.Close();};bar.Controls.Add(btnCancel);
            var btnSelected=new Button(){Text="下载勾选",AutoSize=true};btnSelected.Click+=(s,e)=>{
                var sel=new List<int>();for(int i=0;i<list.Items.Count;i++)if(list.GetItemChecked(i))sel.Add(idxs[i]);
                if(sel.Count==0){MessageBox.Show("请至少勾选 1 条。");return;}
                result=new Dictionary<string,object>(info);result["choice"]="selected";result["selected"]=sel;dlg.DialogResult=DialogResult.OK;dlg.Close();
            };bar.Controls.Add(btnSelected);
            if(hasCurrent){
                var btnSingle=new Button(){Text="仅下载当前条",AutoSize=true};btnSingle.Click+=(s,e)=>{
                    result=new Dictionary<string,object>(info);result["choice"]="single";dlg.DialogResult=DialogResult.OK;dlg.Close();
                };bar.Controls.Add(btnSingle);
            }
            var btnNone=new Button(){Text="全不选",AutoSize=true};btnNone.Click+=(s,e)=>{for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,false);};bar.Controls.Add(btnNone);
            var btnAll=new Button(){Text="全选",AutoSize=true};btnAll.Click+=(s,e)=>{for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,true);};bar.Controls.Add(btnAll);
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            return dlg.ShowDialog(owner)==DialogResult.OK?result:null;
        }
    }
}
