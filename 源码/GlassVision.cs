using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections;
using System.Collections.Generic;
using System.Web.Script.Serialization;

class GlassVisionPanel : Form {
    readonly Label status = new Label();
    readonly CheckBox toggle = new CheckBox();
    readonly DataGridView grid = new DataGridView();
    readonly string modRoot;
    bool updating;
    public GlassVisionPanel(string installedModRoot) {
        Text = "酒鬼女神的酒诡 · 酒精度数透视";
        Size = new Size(670, 500); MinimumSize = Size;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft YaHei UI", 10);
        BackColor = Color.FromArgb(24, 28, 37); ForeColor = Color.WhiteSmoke;
        modRoot = installedModRoot;
        var title = new Label { Text = "酒精度数透视", Font = new Font(Font.FontFamily, 19, FontStyle.Bold), AutoSize=true, Location=new Point(24,22) };
        Controls.Add(title);
        status.SetBounds(26, 70, 595, 28); Controls.Add(status);
        toggle.Text = "显示每杯酒的酒精度数  ·  游戏内 F2 切换";
        toggle.SetBounds(26, 109, 590, 38);
        toggle.CheckedChanged += delegate {
            if (updating) return;
            try { File.WriteAllText(Path.Combine(modRoot,"enabled.cfg"),toggle.Checked?"1":"0"); }
            catch(Exception e) { MessageBox.Show(e.Message,"无法切换"); }
        };
        Controls.Add(toggle);
        grid.SetBounds(26,160,600,225); grid.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;
        grid.ReadOnly=true; grid.AllowUserToAddRows=false; grid.AllowUserToDeleteRows=false;
        grid.RowHeadersVisible=false; grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor=Color.FromArgb(33,39,51); grid.BorderStyle=BorderStyle.None;
        grid.DefaultCellStyle.BackColor=grid.BackgroundColor; grid.DefaultCellStyle.ForeColor=Color.WhiteSmoke;
        grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(64,83,112);
        grid.EnableHeadersVisualStyles=false;
        grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(44,53,70);
        grid.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;
        grid.Columns.Add("cup","酒杯"); grid.Columns.Add("alcohol","酒精度数"); grid.Columns.Add("visible","游戏内显示");
        Controls.Add(grid);
        var launch = new Button { Text="启动游戏", Location=new Point(26,403), Size=new Size(120,34), Anchor=AnchorStyles.Left|AnchorStyles.Bottom, BackColor=Color.FromArgb(52,76,109), FlatStyle=FlatStyle.Flat };
        launch.Click += delegate { Process.Start(new ProcessStartInfo("steam://rungameid/4150720") { UseShellExecute=true }); };
        Controls.Add(launch);
        var note=new Label { Text="进入对局后自动读取酒杯；关闭面板不退出游戏。", Location=new Point(162,411), AutoSize=true, Anchor=AnchorStyles.Left|AnchorStyles.Bottom };
        Controls.Add(note);
        var timer=new Timer { Interval=500 }; timer.Tick += delegate { RefreshState(); }; timer.Start();
        RefreshState();
    }
    void RefreshState() {
        try {
            string file=Path.Combine(modRoot,"status.json");
            if (!File.Exists(file) || (DateTime.Now-File.GetLastWriteTime(file)).TotalSeconds>4) {
                status.Text="等待游戏连接 · 请启动游戏并进入对局"; return;
            }
            var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
            bool active=Convert.ToBoolean(data["enabled"]);
            updating=true; toggle.Checked=active; updating=false;
            var cups=(ICollection)data["cups"];
            status.Text="已连接 · 透视"+(active?"开启":"关闭")+" · 桌上酒杯 "+cups.Count;
            grid.Rows.Clear(); int i=0;
            foreach(Dictionary<string,object> cup in cups) {
                i++; string label=Convert.ToString(cup["label"]);
                if(string.IsNullOrWhiteSpace(label)) label="酒杯 "+i;
                grid.Rows.Add(label,Convert.ToString(cup["alcohol"])+"°",Convert.ToBoolean(cup["opened"])?"可见":"隐藏");
            }
        } catch { updating=false; /* A partial status write is retried on the next tick. */ }
    }
    [STAThread] static int Main(string[] args) {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        try {
            if(args.Length==2 && args[0]=="--verify-bundle") { Installer.VerifyBundle(args[1]); return 0; }
            string installed=Installer.EnsureInstalled();
            if(installed==null) return 0;
            Application.Run(new GlassVisionPanel(installed)); return 0;
        } catch(Exception error) {
            if(args.Length==2 && args[0]=="--verify-bundle") { File.WriteAllText(args[1],error.ToString()); return 1; }
            MessageBox.Show(error.Message,"DrunkGodTrainer",MessageBoxButtons.OK,MessageBoxIcon.Information); return 1;
        }
    }
}
