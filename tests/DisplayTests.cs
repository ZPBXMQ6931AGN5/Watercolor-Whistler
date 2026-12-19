using System;
using System.IO;
using System.Drawing;
using System.Globalization;
using System.Collections.Generic;
using Whistler;

// Geometry stress tests. No calls to change display, DPI, wallpaper or theme.
internal class DisplayTests {
    static int Scale(int units, int percent){return (units*percent+50)/100;}
    static void Check(bool condition,string message){
        if(!condition)throw new Exception(message);
    }
    static int[] Scales = {100,125,150,175,200,225,250,275,300,350,400,450,500};
    static int[,] Modes = {{800,600},
        {1024,768},
        {1280,720},
        {1280,800},
        {1280,1024},
        {1366,768},
        {1440,900},
        {1600,900},
        {1680,1050},
        {1920,1080},
        {1920,1200},
        {2160,1440},
        {2256,1504},
        {2560,1080},
        {2560,1440},
        {2560,1600},
        {2880,1800},
        {3000,2000},
        {3440,1440},
        {3840,1600},
        {3840,2160},
        {3840,2400},
        {5120,1440},
        {5120,2880},
        {7680,4320},
        {1080,1920},
        {1440,2560},
        {2160,3840}};
    static int[,] Buttons={{44,48},{48,48},{44,40},{36,30},{63,34},{48,44}};
    static string SizeText(Rectangle r){return r.Width+"x"+r.Height;}
    static void Main(){
        System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        int total=0,cases=0,boundary=0,draws=0;
        var seen=new HashSet<string>();
        using(var art=new Faces())
        using(var output=new StreamWriter("reports/display-matrix.csv",false,new System.Text.UTF8Encoding(false))){
            output.WriteLine("width,height,scale_pct,dpi,logical_width,logical_height,case_type,fill_factor,source_x_cropped_pct,source_y_cropped_pct,flag_px_44x48,full_px_44x48,layouts,containment");
            Size paper;
            using(var light=new Bitmap("Whistler-Light.png"))
            using(var dark=new Bitmap("Whistler-Dark.png")){
                Check(light.Size==dark.Size,"wallpapers differ");
                paper=light.Size;
            }
            for(int m=0;m<Modes.GetLength(0);m++)foreach(int scale in Scales){
                int w=Modes[m,0],h=Modes[m,1],dpi=Scale(96,scale);
                int start=total;
                bool stress=Math.Min(w,h)*100<600*scale||Math.Max(w,h)*100<800*scale;
                if(stress)boundary++;
                double fill=Math.Max(w/(double)paper.Width,h/(double)paper.Height);
                double cropX=Math.Max(0,100*(1-w/(fill*paper.Width)));
                double cropY=Math.Max(0,100*(1-h/(fill*paper.Height)));
                Check(cropX<100&&cropY<100&&(cropX<1e-6||cropY<1e-6),"wrong crop");
                string flag="",full="";
                for(int i=0;i<Buttons.GetLength(0);i++){
                    int bw=Scale(Buttons[i,0],scale),bh=Scale(Buttons[i,1],scale);
                    for(int loc=0;loc<6;loc++){
                        int ox=loc==4?-w:0,oy=loc==5?-h:0;
                        var screen=new Rectangle(ox,oy,w,h);
                        bool vertical=loc==2||loc==3;
                        var bar=vertical ? new Rectangle(ox+(loc==3?w-bw:0),oy,bw,h)
                                         : new Rectangle(ox,oy+(loc==5?0:h-bh),w,bh);
                        var hit=new Rectangle(bar.X+(loc==1||loc==4?(w-bw)/2:0),bar.Y,bw,bh);
                        Check(screen.Contains(bar)&&ShellButton.Valid(bar,hit,dpi),"button outside tray");
                        for(int style=0;style<2;style++){
                            bool isFull=style==1;
                            var r=ShellButton.Layout(hit,dpi,isFull);
                            Check(hit.Contains(r)&&!r.IsEmpty&&r.Left>=hit.Left+2&&r.Top>=hit.Top+2&&
                                r.Right<=hit.Right-2&&r.Bottom<=hit.Bottom-2,"button overflow");
                            Check(Math.Abs(r.Left+r.Right-hit.Left-hit.Right)<=1&&
                                Math.Abs(r.Top+r.Bottom-hit.Top-hit.Bottom)<=1,"not centered");
                            if(loc==1&&i==0){if(isFull)full=SizeText(r);else flag=SizeText(r);}
                            total++;
                            if(!seen.Add(style+"-"+SizeText(r)))continue;
                            foreach(var edition in new[]{Edition.Light,Edition.Dark}) {
                                int[] colors=new int[3];
                                for(int state=0;state<3;state++){
                                    var frame=art.Get(edition,isFull,r.Size,state);
                                    Check(frame.Size==r.Size && frame.GetPixel(0,0).A==255,"wrong image");
                                    colors[state]=frame.GetPixel(r.Width/2,Math.Max(1,r.Height/10)).ToArgb();
                                    draws++;
                                }
                                Check(colors[0]!=colors[1]||colors[1]!=colors[2],"no state difference");
                            }
                        }
                    }
                }
                cases++;
                output.WriteLine("{0},{1},{2},{3},{4:F1},{5:F1},{6},{7:F4},{8:F2},{9:F2},{10},{11},{12},PASS",
                    w,h,scale,dpi,100.0*w/scale,100.0*h/scale,stress?"stress":"standard",
                    fill,cropX,cropY,flag,full,total-start);
            }
        }
        Console.WriteLine("Display matrix: "+cases+" rows ("+boundary+" stress), "+total+" contained, "+draws+" rendered states");
    }
}
