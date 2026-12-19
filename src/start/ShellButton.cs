using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Automation;
namespace Whistler {
    internal sealed class Target {
        internal IntPtr Tray;
        internal Rectangle Bar,Button;
        internal bool Open;
        internal long Stamp;
    }
    internal static class ShellButton {
        const string Desktop="user32.dll";
        [StructLayout(LayoutKind.Sequential)] struct Rect { internal int L,T,R,B; }
        [DllImport(Desktop,CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string title);
        [DllImport(Desktop,CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
        [DllImport(Desktop)] static extern IntPtr GetShellWindow();
        [DllImport(Desktop)] static extern IntPtr GetAncestor(IntPtr window,uint flag);
        [DllImport(Desktop)] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
        [DllImport(Desktop)] static extern bool GetWindowRect(IntPtr h,out Rect bounds);
        [DllImport(Desktop)] static extern bool IsWindowVisible(IntPtr h);
        [DllImport(Desktop)] static extern IntPtr WindowFromPoint(Point p);
        [DllImport(Desktop)] static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport(Desktop)] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        internal static void EnableDpi(){try{SetProcessDpiAwarenessContext((IntPtr)(-4));}catch(EntryPointNotFoundException){}}
        internal static int Dpi(IntPtr tray){
            try{int dpi=(int)GetDpiForWindow(tray);if(dpi>=96 && dpi<=768)return dpi;}catch{}
            return 96;
        }
        internal static Rectangle BoundsOf(IntPtr window){
            Rect b;
            if(window==IntPtr.Zero||!IsWindowVisible(window)||!GetWindowRect(window,out b))return Rectangle.Empty;
            return Rectangle.FromLTRB(b.L,b.T,b.R,b.B);
        }
        static uint Pid(IntPtr window){
            uint pid;GetWindowThreadProcessId(window,out pid);return pid;
        }
        // Use the primary Explorer tray only. We never guess the position from
        // language, previous alignment, monitor size or assumed taskbar height.
        static IntPtr heldTray;
        static AutomationElement element;
        internal static Target Locate(){
            try{
                IntPtr tray=FindWindow("Shell_TrayWnd",null);
                if(tray==IntPtr.Zero||Pid(tray)==0||Pid(tray)!=Pid(GetShellWindow()))return null;
                return LocateIn(tray);
            }catch{return null;}
        }
        internal static Target LocateIn(IntPtr tray){
            try{
                var bar=BoundsOf(tray);
                if(bar.Width<22||bar.Height<22)return null;
                if(heldTray!=tray){heldTray=tray;element=null;}
                Rectangle target=Rectangle.Empty;
                bool open=false;
                IntPtr legacy=FindWindowEx(tray,IntPtr.Zero,"Start",null);
                if(legacy!=IntPtr.Zero && Pid(legacy)==Pid(tray)){
                    target=BoundsOf(legacy);
                }else{
                    if(element==null){
                        var branch=AutomationElement.FromHandle(tray);
                        if(branch==null)return null;
                        element=branch.FindFirst(TreeScope.Descendants,
                            new PropertyCondition(AutomationElement.AutomationIdProperty,"StartButton"));
                    }
                    if(element==null)return null;
                    var u=element.Current;
                    if(u.ProcessId!=(int)Pid(tray)||u.IsOffscreen||!u.IsEnabled||
                       u.ControlType!=ControlType.Button || u.AutomationId!="StartButton"){element=null;return null;}
                    var rect=u.BoundingRectangle;
                    if(rect.IsEmpty){element=null;return null;}
                    target=Rectangle.FromLTRB((int)Math.Ceiling(rect.Left),(int)Math.Ceiling(rect.Top),
                        (int)Math.Floor(rect.Right),(int)Math.Floor(rect.Bottom));
                    try{
                        object pat;
                        if(element.TryGetCurrentPattern(TogglePattern.Pattern,out pat))
                            open=((TogglePattern)pat).Current.ToggleState==ToggleState.On;
                    }catch{}
                }
                if(!Valid(bar,target,Dpi(tray))){element=null;return null;}
                return new Target{Tray=tray,Bar=bar,Button=target,Open=open,Stamp=System.Diagnostics.Stopwatch.GetTimestamp()};
            } catch{element=null;return null;}
        }
        internal static bool Valid(Rectangle tray,Rectangle hit,int dpi){
            if(tray.IsEmpty || hit.IsEmpty || !tray.Contains(hit) || dpi<96 || dpi>768)return false;
            if(hit.Width<22 ||hit.Height<22 || hit.Width>112*dpi/96 || hit.Height>96*dpi/96)return false;
            return hit.Width<3*hit.Height && hit.Height<3*hit.Width;
        }
        internal static bool Exposed(Target t,IntPtr ownWindow){
            if(t==null || BoundsOf(t.Tray)!=t.Bar)return false;
            var b=t.Button;
            if(!System.Windows.Forms.Screen.FromRectangle(b).Bounds.Contains(b))return false;
            // Check the shell under the badge and the uncovered edge, including
            // fullscreen, auto-hide, lock and other tools using the same space.
            int cx=b.Left+b.Width/2,cy=b.Top+b.Height/2;
            bool seenTray=false;
            foreach(Point p in new Point[]{new Point(cx,cy),new Point(cx,b.Top+1),new Point(cx,b.Bottom-2)}){
                var w=WindowFromPoint(p);
                if(w==ownWindow && w!=IntPtr.Zero)continue;
                if(w==IntPtr.Zero||GetAncestor(w,2)!=t.Tray)return false;
                seenTray=true;
            }
            return seenTray;
        }
        internal static Rectangle Layout(Rectangle b,int dpi,bool full){
            int pad=Math.Max(2,dpi/48);
            int width=b.Width-2*pad,height=b.Height-2*pad;
            if(width<18||height<18)return Rectangle.Empty;
            if(full){
                width=Math.Min(width,85*dpi/96);
                height=Math.Min(height,Math.Max(27*dpi/96,(int)Math.Round(width*.4)));
            }else{
                height=Math.Min(height,Math.Min(34*dpi/96,(int)Math.Round(width*25.0/29)));
                width=Math.Min(width,(int)Math.Round(height*29.0/25));
            }
            return new Rectangle(b.X+(b.Width-width)/2,b.Y+(b.Height-height)/2,width,height);
        }
    }
}
