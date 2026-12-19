using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Reflection;
using Whistler;
class Unit {
    [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetWindowLong(IntPtr hwnd,int index);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wparam,IntPtr lparam);
    [DllImport("user32.dll")]static extern bool GetLayeredWindowAttributes(IntPtr hwnd,out uint color,out byte alpha,out uint flags);
    static int count;
    static void Check(bool b,string err){if(!b)throw new Exception(err);count++;}
    static void ScopeTests(){
        int n=0;
        foreach(string dir in new[]{"check","release"}){
            foreach(string f in Directory.GetFiles(dir,"*.theme",SearchOption.AllDirectories)){
                var text=File.ReadAllText(f);var mode=f.Contains("Contrast")?Edition.None:f.Contains("Dark")?Edition.Dark:Edition.Light;
                Check(ThemeScope.ForFile(Path.GetFullPath(f))==mode,"profile "+f);n++;
                if(mode!=Edition.None){
                    string swapped=text.Replace("Whistler-"+mode+".png","Another.png");
                    Check(ThemeScope.Identify(swapped)==Edition.None,"wallpaper");
                    Check(ThemeScope.Identify(text.Replace("Watercolor Whistler","My other"))==Edition.None,"similar");
                    Check(ThemeScope.Identify(text.Replace("ThemeId=","ThemeId=0"))==Edition.None,"wrong GUID");
                    Check(ThemeScope.Identify(text.Replace("Aero.msstyles","NonStandard.msstyles"))==Edition.None,"unrelated style");
                    Check(ThemeScope.Identify(text.Replace("SystemMode=","SystemMode=Unknown"))==Edition.None,"mode");
                    Check(ThemeScope.Identify(text.Replace("SystemMode=","HighContrast=3\r\nSystemMode="))==Edition.None,"forced colors");
                    Check(ThemeScope.Identify(text+"\r\n[Theme]\r\nDisplayName=x")==Edition.None,"duplicates");
                    Check(ThemeScope.Identify(text.Replace("Arrow.cur","log.cur").Replace("Computer.ico","file.ico"))==Edition.None,"no anchor");
                }
            }
        }
        Check(n==6,"expected profiles");
        foreach(string f in Directory.GetFiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"Resources","Themes"),"*.theme"))
            Check(ThemeScope.ForFile(f)==Edition.None,"native theme should not match");
        var gate=new Gate();
        Check(!gate.Update(Edition.None),"inactive");
        Check(gate.Update(Edition.Dark)&&gate.Active==Edition.Dark,"dark");
        Check(!gate.Update(Edition.None)&&gate.Active==Edition.None&&!gate.ShouldQuit,"hide on first miss");
        Check(gate.Update(Edition.Light)&&gate.Misses==0,"resume other matched color");
        for(int i=0;i<10;i++)Check(!gate.Update(Edition.None)&&gate.Active==Edition.None,"no matches");
        Check(gate.ShouldQuit,"grace period expired");
        Console.WriteLine("Theme scope and state transitions passed: "+count+" checks");
    }
    static void LayoutTests(){
        using (var art=new Faces()){
            int n=0;
            foreach(int d in new[]{96,120,144,168,192,240,288,384})
            foreach(int edge in new[]{0,1})
            foreach(var raw in new[]{new Size(44,48),new Size(44,40),new Size(36,30),new Size(48,48),new Size(63,34),new Size(48,44)})
            foreach(int pos in new[]{0,960,-1260})
            foreach(bool full in new[]{false,true}){
                int w=raw.Width*d/96,h=raw.Height*d/96;
                var bar=edge==0?new Rectangle(-1400,250,4400,h):new Rectangle(pos,0,w,1920);
                var b=new Rectangle(pos,250,w,h);
                Check(ShellButton.Valid(bar,b,d),"invalid button");
                Rectangle r=ShellButton.Layout(b,d,full);
                Check(!r.IsEmpty && b.Contains(r)&&r.Top-b.Top>=2&&r.Left-b.Left>=2,"out of bounds");
                if(pos==0&&edge==0){
                    foreach(var edition in new[]{Edition.Light,Edition.Dark}){
                        for(int i=0;i<3;i++){
                            var face=art.Get(edition,full,r.Size,i);
                            Check(face.Width==r.Width && face.Height==r.Height,"different dimension");
                            Check(face.GetPixel(0,0).A==255,"window alpha");
                        }
                    }
                }
                n++;
            }
            Check(!ShellButton.Valid(new Rectangle(0,0,1920,48),new Rectangle(32,40,49,48),96),"bad y");
            Check(!ShellButton.Valid(new Rectangle(0,0,1920,48),new Rectangle(0,0,480,48),96),"too large");
            Console.WriteLine(n+" layout cases passed");
        }
    }
    static void NativeTests(){
        if(GetShellWindow()!=IntPtr.Zero){Console.WriteLine("Skipped test window on real shell");return;}
        using(var host=new Form())using(var overlay=new Badge())using(var art=new Faces()){
            host.FormBorderStyle=FormBorderStyle.None;host.StartPosition=FormStartPosition.Manual;host.ShowInTaskbar=false;
            host.Bounds=new Rectangle(32,32,280,128);host.BackColor=Color.Navy;
            host.Show();Application.DoEvents();
            var r=new Rectangle(host.Left+22,host.Top+32,39,34);
            var middle=new Point(r.Left+19,r.Top+17);
            var target=WindowFromPoint(middle);
            var before=GetForegroundWindow();
            Check(overlay.Present(r,art.Get(Edition.Light,false,r.Size,0)),"show");
            Application.DoEvents();
            int ex=GetWindowLong(overlay.Handle,-20);
            Check((ex&0x80800A0)==0x80800A0,"expected styles");
            Check(IsWindowVisible(overlay.Handle)&&overlay.Bounds==r,"geometry "+overlay.Bounds);
            Check(GetForegroundWindow()==before,"stole focus");
            uint key,flags;byte alpha;
            Check(GetLayeredWindowAttributes(overlay.Handle,out key,out alpha,out flags)&&alpha==255&&(flags&2)!=0,"layer");
            Check(SendMessage(overlay.Handle,0x84,IntPtr.Zero,IntPtr.Zero).ToInt32()==-1,"hit test pass");
            var at=WindowFromPoint(middle);
            Console.WriteLine("host hit before/after="+(target==host.Handle)+"/"+(at==host.Handle)+"; own badge hit="+(at==overlay.Handle));
            Check(at==target&&target==host.Handle,"pass-through");
            Check(overlay.Present(r,art.Get(Edition.Dark,false,r.Size,2)),"switch");
            Application.DoEvents();
            bool broadcast=false;
            overlay.Changed+=delegate{overlay.Clear();broadcast=true;};
            SendMessage(overlay.Handle,0x31A,IntPtr.Zero,IntPtr.Zero);
            Check(broadcast&&!IsWindowVisible(overlay.Handle),"did not hide on WM_THEMECHANGED");
            host.Hide();
            Console.WriteLine("Isolated native window: visual surface, point dispatch, no activation and hide passed");
        }
    }
    [STAThread]static int Main(){
        try{
            ShellButton.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            ScopeTests();LayoutTests();NativeTests();
            if(GetShellWindow()==IntPtr.Zero && ThemeScope.Current()==Edition.None){
                var watch=System.Diagnostics.Stopwatch.StartNew();
                using(var context=new Session(Edition.Dark)){
                    using(var limit=new System.Windows.Forms.Timer{Interval=5200}){
                        limit.Tick+=delegate{context.ExitThread();};limit.Start();
                        Application.Run(context);
                    }
                }
                Console.WriteLine("Gate exit on foreign theme in "+watch.ElapsedMilliseconds+"ms");
                Check(watch.ElapsedMilliseconds<4500 && watch.ElapsedMilliseconds>=850,"expected exit");
            }
            Console.WriteLine("Total assertions "+count);return 0;
        } catch(Exception ex){Console.WriteLine(ex.ToString());return 1;}
    }
}
