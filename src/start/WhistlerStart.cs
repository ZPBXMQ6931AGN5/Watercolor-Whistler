using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Reflection;
using System.IO;

[assembly: AssemblyTitle("Whistler Start")]
[assembly: AssemblyProduct("Watercolor Whistler")]
[assembly: AssemblyDescription("Temporary, mouse-transparent Whistler Start button for matching themes")]
[assembly: AssemblyVersion("2.1.0.0")]

namespace Whistler {
    // A borderless owner-drawn surface. No subclassing or alteration of Explorer.
    internal sealed class Badge : Form {
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h,uint color,byte alpha,uint flags);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window,IntPtr position,int x,int y,int cx,int cy,uint flags);
        internal event Action Changed;
        Bitmap art;
        Rectangle shownAt;
        internal Badge(){
            FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;ControlBox=false;
            MinimizeBox=false;MaximizeBox=false;TabStop=false;Text="Whistler Start";
            SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|
                     ControlStyles.Opaque|ControlStyles.UserPaint,true);
            SetStyle(ControlStyles.Selectable,false);
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams{
            get{
                var param=base.CreateParams;
                // LAYERED | TRANSPARENT | TOOLWINDOW | NOACTIVATE.
                param.ExStyle|=0x00080000|0x20|0x80|0x08000000;
                param.ExStyle&=~0x40000;
                return param;
            }
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==0x84){m.Result=(IntPtr)(-1);return;} // HTTRANSPARENT
            if(m.Msg==0x21){m.Result=(IntPtr)3;return;}   // MA_NOACTIVATE
            bool refresh=m.Msg==0x31A||m.Msg==0x1A||m.Msg==0x7E||m.Msg==0x2E0||m.Msg==0x320||m.Msg==0x218;
            base.WndProc(ref m);
            if(refresh && Changed!=null)Changed();
        }
        protected override void OnPaint(PaintEventArgs e){
            if(art!=null)e.Graphics.DrawImageUnscaled(art,0,0);
        }
        internal void Clear(){
            if(IsDisposed)return;
            if(Visible)Hide();
            shownAt=Rectangle.Empty;
        }
        internal bool Present(Rectangle area,Bitmap face){
            if(area.IsEmpty||face==null||IsDisposed)return false;
            bool resize=area!=shownAt;
            if(!Visible || resize){
                Bounds=area;
                if(!SetLayeredWindowAttributes(Handle,0,255,2))return false;
            }
            bool repaint=art!=face;
            art=face;
            if(!Visible)Show();
            // Only ever move our own surface. Never resize the taskbar or its buttons.
            if(resize || repaint || Bounds!=area){
                if(!SetWindowPos(Handle,(IntPtr)(-1),area.X,area.Y,area.Width,area.Height,0x10|0x40|0x200))return false;
                shownAt=area;
            }
            if(repaint||resize)Refresh();
            return true;
        }
    }

    internal sealed class Faces : IDisposable {
        readonly Bitmap source=ButtonArt.Source();
        readonly Bitmap[] faces=new Bitmap[3];
        Edition last; bool lastFull; Size lastSize;
        internal Bitmap Get(Edition edition,bool full,Size size,int state){
            if(edition!=last||lastSize!=size||lastFull!=full||faces[0]==null){
                for(int n=0;n<faces.Length;n++){
                    using(Bitmap f=ButtonArt.Face(source,edition==Edition.Dark,full,n)){
                        Bitmap old=faces[n];faces[n]=ButtonArt.Scale(f,size.Width,size.Height);
                        if(old!=null)old.Dispose();
                    }
                }
                last=edition;lastSize=size;lastFull=full;
            }
            return faces[state];
        }
        public void Dispose(){foreach(var bitmap in faces)if(bitmap!=null)bitmap.Dispose();source.Dispose();}
    }

    internal sealed class Session : ApplicationContext {
        readonly Badge badge=new Badge();
        readonly Faces art=new Faces();
        readonly Gate gate=new Gate();
        readonly NotifyIcon trayIcon=new NotifyIcon();
        readonly ContextMenuStrip menu=new ContextMenuStrip();
        readonly ToolStripMenuItem[] options=new ToolStripMenuItem[3];
        readonly System.Windows.Forms.Timer ui=new System.Windows.Forms.Timer();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Icon icon;
        volatile Target last;
        volatile bool finished;
        long lastCheck=-1000,quietUntil=0;
        int choice;
        static string[] labels={"随按钮宽度自动选择","仅四色旗","四色旗和 Start"};
        internal Session(Edition edition){
            gate.Update(edition);
            // Create an unshown handle to receive preference broadcasts.
            IntPtr h=badge.Handle;
            badge.Changed+=Recheck;
            for(int i=0;i<options.Length;i++){
                int idx=i;
                options[i]=new ToolStripMenuItem(labels[i]);
                options[i].Checked=i==0;
                options[i].Click+=delegate{choice=idx;for(int j=0;j<options.Length;j++)options[j].Checked=idx==j;Recheck();};
                menu.Items.Add(options[i]);
            }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出并恢复系统按钮",null,delegate{ExitThread();});
            icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            trayIcon.Icon=icon;trayIcon.ContextMenuStrip=menu;
            trayIcon.Text="Whistler Start · 正在查找开始按钮";trayIcon.Visible=true;
            trayIcon.DoubleClick+=delegate{ExitThread();};
            var locate=new Thread(WatchButton);
            locate.IsBackground=true;locate.SetApartmentState(ApartmentState.MTA);locate.Start();
            ui.Interval=65;ui.Tick+=Tick;ui.Start();
        }
        void Recheck(){
            quietUntil=clock.ElapsedMilliseconds+280;
            lastCheck=-1000;
            last=null;
            badge.Clear();
        }
        void WatchButton(){
            while(!finished){
                last=ShellButton.Locate();
                Thread.Sleep(last==null?800:290);
            }
        }
        void Tick(object sender,EventArgs args){
            try{
                long now=clock.ElapsedMilliseconds;
                if(now-lastCheck>=125) {
                    lastCheck=now;
                    var was=gate.Active;
                    if(!gate.Update(ThemeScope.Current())) {
                        badge.Clear();
                        if(gate.ShouldQuit)ExitThread();
                        return;
                    }
                    if(was!=gate.Active)Recheck();
                }
                if(gate.Active==Edition.None || now<quietUntil||SystemInformation.HighContrast){
                    badge.Clear();return;
                }
                Target target=last;
                if(target==null || Stopwatch.GetTimestamp()-target.Stamp>Stopwatch.Frequency*3/2 ||
                   !ShellButton.Exposed(target,badge.Handle)){
                    badge.Clear();
                    if(now>2200 && trayIcon.Text!="Whistler Start · 等待可见的系统开始按钮")
                        trayIcon.Text="Whistler Start · 等待可见的系统开始按钮";
                    return;
                }
                string tip="Whistler Start · "+gate.Active+" · 右键选择样式，双击退出";
                if(trayIcon.Text!=tip)trayIcon.Text=tip;
                int dpi=ShellButton.Dpi(target.Tray);
                bool wide=choice==2 || (choice==0&&target.Button.Width>=59*dpi/96);
                var area=ShellButton.Layout(target.Button,dpi,wide);
                if(area.IsEmpty || !target.Button.Contains(area)){badge.Clear();return;}
                bool hover=target.Button.Contains(Cursor.Position);
                bool down=target.Open||(hover && (Control.MouseButtons&MouseButtons.Left)!=0);
                if(!badge.Present(area,art.Get(gate.Active,wide,area.Size,down?2:hover?1:0)))badge.Clear();
            }catch{badge.Clear();ExitThread();}
        }
        protected override void ExitThreadCore(){
            if(finished)return;
            finished=true;ui.Stop();badge.Clear();trayIcon.Visible=false;
            base.ExitThreadCore();
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                finished=true;ui.Stop();ui.Dispose();
                trayIcon.Visible=false;trayIcon.Dispose();menu.Dispose();
                badge.Changed-=Recheck;badge.Dispose();art.Dispose();if(icon!=null)icon.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    static class Program {
        [STAThread] static void Main(){
            ShellButton.EnableDpi();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            bool first;
            using(var single=new Mutex(false,@"Local\WhistlerStart-Watercolor-2-5EC147F9",out first)){
                if(!first)return;
                try{
                    var selected=ThemeScope.Current();
                    if(selected==Edition.None || SystemInformation.HighContrast){
                        MessageBox.Show("请先应用新版 Watercolor Whistler Light 或 Dark 主题。若系统重写了主题信息，请使用主题包内的手动安装版。此程序没有修改开始按钮。","Whistler Start",MessageBoxButtons.OK,MessageBoxIcon.Information);
                        return;
                    }
                    using(var app=new Session(selected))Application.Run(app);
                }catch(Exception){
                    MessageBox.Show("无法启动复古按钮。已保留系统按钮。","Whistler Start",MessageBoxButtons.OK,MessageBoxIcon.Information);
                }
            }
        }
    }
}
