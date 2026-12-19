using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;

// The 58 x 78 bitmap in the original style has three vertically stacked states.
// Decode it as UI resources. The fuchsia surround is a color key, never a screen color.
internal static class ButtonArt
{
    internal static Bitmap Source()
    {
        using (var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("StartButton.bmp"))
        using (var bmp=new Bitmap(s)) { return new Bitmap(bmp); }
    }
    static int Clamp(double v) {return Math.Min(255,Math.Max(0,(int)Math.Round(v)));}
    static Color C(int c) {return Color.FromArgb(255,Color.FromArgb(c));}
    // The glyph is stable across the normal/hot pair. Solve for its matte against
    // those two known background colors, preserving the little trails on the flag.
    internal static Bitmap Logo(Bitmap src)
    {
        Bitmap flag=new Bitmap(21,18,PixelFormat.Format32bppArgb);
        for(int y=3;y<=20;y++)for(int x=4;x<=24;x++){
            Color p=src.GetPixel(x,y), q=src.GetPixel(x,y+26),
              a=src.GetPixel(54,y), b=src.GetPixel(54,y+26);
            double alpha=1.0-(p.R-q.R)/(double)Math.Max(1,a.R-b.R);
            if(y==3)alpha=(x==7?.08:0);
            if(x<6 && y<8)alpha=0;
            if(alpha<.07 || Math.Abs(p.R-a.R)+Math.Abs(p.G-a.G)+Math.Abs(p.B-a.B)<10)continue;
            alpha=Math.Min(1,Math.Max(alpha,1.0-Math.Min(p.R/(double)a.R,Math.Min(p.G/(double)a.G,p.B/(double)a.B))));
            flag.SetPixel(x-4,y-3,Color.FromArgb(Clamp(255*alpha),Clamp(a.R+(p.R-a.R)/alpha),
              Clamp(a.G+(p.G-a.G)/alpha),Clamp(a.B+(p.B-a.B)/alpha)));
        }
        return flag;
    }
    static void Line(Graphics g,int c,int x,int y,int x2,int y2){
        using (var p=new Pen(C(c))) g.DrawLine(p,x,y,x2,y2);
    }
    static void Outline(Graphics g,int c,int w,int h){
        using (var p=new Pen(C(c))) g.DrawRectangle(p,0,0,w-1,h-1);
    }
    internal static Bitmap Face(Bitmap src,bool dark,bool full,int state)
    {
        int w=full?55:29,h=full?22:25;
        Bitmap face=new Bitmap(w,h,PixelFormat.Format32bppArgb);
        if(full&&!dark) {
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                face.SetPixel(x,y,src.GetPixel(x+2,2+y+26*state));
            return face;
        }
        using(var g=Graphics.FromImage(face)) {
            int[] tops=dark?new[]{0x40526F,0x537DB5,0x1D3556}:new[]{0xF4F6F0,0xC3DEFA,0x88A8D0};
            int[] bots=dark?new[]{0x22344F,0x244F8E,0x335F95}:new[]{0xDDE0D8,0x97BCE5,0xB3CEEC};
            int edge=dark?(state==0?0x829BC1:0x9FC6FD):(state==0?0x777E87:0x546F9A);
            int bright=dark?0x758FB4:0xFFFFFF,shade=dark?0x10223E:0x98A1AD;
            using(var brush=new LinearGradientBrush(new Rectangle(0,0,w,h),C(tops[state]),C(bots[state]),90f))
                g.FillRectangle(brush,0,0,w,h);
            Outline(g,edge,w,h);
            int upper=state==2?shade:bright, lower=state==2?bright:shade;
            Line(g,upper,1,1,w-2,1);Line(g,upper,1,1,1,h-2);
            Line(g,lower,1,h-2,w-2,h-2);Line(g,lower,w-2,1,w-2,h-2);
            int left=full?2:4,top=full?1:3;
            if(!full && state==2) {left++;top++;}
            using (var logo=Logo(src)){
                if(dark) {
                    using(var p=new SolidBrush(Color.FromArgb(112,184,214,255)))
                    for(int y=0;y<logo.Height;y++)for(int x=0;x<logo.Width;x++){
                        if(logo.GetPixel(x,y).A>175)g.FillRectangle(p,left+x-1,top+y-1,3,3);
                    }
                }
                g.DrawImageUnscaled(logo,left,top);
            }
            if(full){
                using(var ink=new SolidBrush(Color.FromArgb(248,251,255)))
                for(int y=7;y<=16;y++)for(int x=24;x<=52;x++)
                    if(src.GetPixel(x+2,y+2+state*26).R<16)g.FillRectangle(ink,x,y,1,1);
            }
        }
        return face;
    }
    internal static Bitmap Scale(Bitmap image,int w,int h){
        var result=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(result)){
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.InterpolationMode=(w%image.Width==0 && h%image.Height==0)?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;
            using(var a=new ImageAttributes()){
                a.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(image,new Rectangle(0,0,w,h),0,0,image.Width,image.Height,GraphicsUnit.Pixel,a);
            }
        }
        return result;
    }
}
