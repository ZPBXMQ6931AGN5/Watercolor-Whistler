using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Interop;
using System.Windows.Automation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Whistler;
class Fixture {
    [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateWindowEx(int ex,string cls,string title,int style,int x,int y,int w,int h,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr param);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern ushort RegisterClass(ref Wc cls);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr DefWindowProc(IntPtr h,uint msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll")]static extern bool DestroyWindow(IntPtr h);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string m);
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Wc { internal uint style; internal IntPtr proc; internal int wcExtra,winExtra; internal IntPtr instance,ico,cursor,brush; internal string menu,cls;}
    delegate IntPtr Method(IntPtr h,uint msg,IntPtr w,IntPtr l);
    static Method standard=DefWindowProc;
    [STAThread] static int Main() {
        if(GetShellWindow()!=IntPtr.Zero){Console.WriteLine("Real shell present, no fixture");return 2;}
        ShellButton.EnableDpi();
        var app=new Application();var frame=new Window { Top=64,Left=64,Width=640,Height=48, WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false };
        var root=new Grid();
        var body=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
        var button=new ToggleButton{Width=44,Height=48,Content="Test"};
        AutomationProperties.SetAutomationId(button,"StartButton");
        body.Children.Add(button);root.Children.Add(body);frame.Content=root;
        int result=1;
        frame.ContentRendered+=delegate{
            var handle=new WindowInteropHelper(frame).Handle;
            var thread=new Thread(delegate(){
                try{
                   var found=ShellButton.LocateIn(handle);
                   if(found==null)throw new Exception("UIA target missed");
                   if(!ShellButton.Exposed(found,IntPtr.Zero))throw new Exception("UIA target not exposed");
                   Console.WriteLine("Centered Win11-style UIA button "+found.Button);
                   IntPtr old=IntPtr.Zero;
                   frame.Dispatcher.Invoke(new Action(delegate(){
                      button.IsChecked=true;body.HorizontalAlignment=HorizontalAlignment.Left;
                      frame.UpdateLayout();
                   }));
                   Thread.Sleep(240);
                   var moved=ShellButton.LocateIn(handle);
                   if(moved==null||moved.Button.Left>=found.Button.Left||!moved.Open)throw new Exception("toggle/move failed");
                   Console.WriteLine("Left-aligned UIA button "+moved.Button+" toggle "+moved.Open);
                   frame.Dispatcher.Invoke(new Action(delegate(){
                      var cls=new Wc{proc=Marshal.GetFunctionPointerForDelegate(standard),cls="Start",instance=GetModuleHandle(null)};
                      if(RegisterClass(ref cls)!=0)
                       old=CreateWindowEx(0,"Start","Test child",0x50000000,1,0,48,40,handle,IntPtr.Zero,cls.instance,IntPtr.Zero);
                   }));
                   var ten=ShellButton.LocateIn(handle);
                   if(old==IntPtr.Zero||ten==null||ten.Button.Width!=48||ten.Button.Height!=40)throw new Exception("Win32 detection");
                   Console.WriteLine("Win10-style Start child "+ten.Button);
                   frame.Dispatcher.Invoke(new Action(delegate(){DestroyWindow(old);frame.Hide();}));
                   if(ShellButton.LocateIn(handle)!=null)throw new Exception("Hidden not rejected");
                   result=0;
                }catch(Exception e){Console.WriteLine(e);}
                finally{frame.Dispatcher.BeginInvoke(new Action(delegate(){frame.Close();app.Shutdown(result);}));}
            });
            thread.SetApartmentState(ApartmentState.MTA);thread.IsBackground=true;thread.Start();
        };
        var limit=new DispatcherTimer{Interval=TimeSpan.FromSeconds(12)};limit.Tick+=delegate{app.Shutdown(2);};limit.Start();
        return app.Run(frame);
    }
}
