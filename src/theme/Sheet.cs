using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
public class Sheet {
    static Graphics g;
    static Color C(string s){return ColorTranslator.FromHtml("#"+s);}
    static GraphicsPath RR(float x,float y,float w,float h,float r){
        var a=new GraphicsPath(); float d=2*r;
        a.AddArc(x,y,d,d,180,90);a.AddArc(x+w-d,y,d,d,270,90);a.AddArc(x+w-d,y+h-d,d,d,0,90);a.AddArc(x,y+h-d,d,d,90,90);a.CloseFigure();return a;
    }
    static void rect(string c,float x,float y,float w,float h,float r=0){
        using(var b=new SolidBrush(C(c))) {
            if(r>0){using(var p=RR(x,y,w,h,r))g.FillPath(b,p);}
            else g.FillRectangle(b,x,y,w,h);
        }
    }
    static void txt(string t,string font,float sz,bool bold,string col,float x,float y,bool right=false){
        using(var f=new Font(font,sz,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(C(col)))
        using(var format=(StringFormat)StringFormat.GenericTypographic.Clone()){
            format.Alignment=right?StringAlignment.Far:StringAlignment.Near;
            format.LineAlignment=StringAlignment.Center;
            g.DrawString(t,f,b,new PointF(x,y),format);
        }
    }
    static void asset(string mode,string key,int dim,int centerX,int centerY){
        using(var img=Image.FromFile(Path.Combine("render",mode,key+"-"+dim+".png")))
            g.DrawImageUnscaled(img,centerX-dim/2,centerY-dim/2);
    }
    const string cn="Microsoft YaHei UI",en="Segoe UI";
    static void panel(int x,int y,bool dark){
        int w=836,h=888;
        string name=dark?"Dark":"Light",ink=dark?"F3F8FF":"122747",muted=dark?"ABC2E2":"4E6684",accent=dark?"5297F9":"316AC5";
        var state=g.Save();
        using(var cut=RR(x,y,w,h,20)){
            g.SetClip(cut);
            rect(dark?"142239":"FFFFFF",x,y,w,h);
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            using(var img=Image.FromFile(Path.Combine("Whistler-"+name+".png")))
              g.DrawImage(img,new RectangleF(x,y,w,470.5f));
            txt(dark?"暗色":"浅色",cn,35,true,ink,x+32,y+522);
            txt(name,en,29,false,muted,x+119,y+522);
            rect(accent,x+w-174,y+509,26,26,6);
            txt("#"+accent,"Consolas",24,false,ink,x+w-32,y+523,true);
            rect(dark?"31445E":"DFE7F2",x+32,y+570,w-64,1);
            txt("桌面图标",cn,19,false,muted,x+32,y+610);
            txt("鼠标指针",cn,19,false,muted,x+32,y+696);
            string[] keys={"Computer","Files","Network","Empty","Full"};
            for(int i=0;i<keys.Length;i++) asset(name,keys[i],64,x+194+i*137,y+612);
            string[] cur={"Arrow","Help","AppStarting","Wait","IBeam","SizeNWSE","SizeAll","Hand","NWPen"};
            for(int i=0;i<cur.Length;i++)asset(name,cur[i],48,x+194+i*69,y+696);
            rect(dark?"31445E":"DFE7F2",x+32,y+752,w-64,1);
            txt("开始按钮",cn,19,false,muted,x+32,y+818);
            string[] desc={"四色旗","正常","悬停","按下"};
            using(Bitmap source=ButtonArt.Source()){
                for(int i=0;i<4;i++){
                    using(Bitmap face=ButtonArt.Face(source,dark,i!=0,Math.Max(0,i-1)))
                    using(Bitmap twice=ButtonArt.Scale(face,face.Width*2,face.Height*2)){
                        int cx=x+194+i*177;
                        g.DrawImageUnscaled(twice,cx-twice.Width/2,y+806-twice.Height/2);
                        txt(desc[i],cn,17,false,muted,cx-(i==0?26:17),y+855);
                    }
                }
            }
            g.Restore(state);
            using(var pen=new Pen(C(dark?"243457":"D8E1F1"),1.3f))g.DrawPath(pen,cut);
        }
    }
    public static void Main(){
        using(var page=new Bitmap(1800,1080,PixelFormat.Format24bppRgb))using(g=Graphics.FromImage(page)){
            g.Clear(C("F0F4FA"));g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.PixelOffsetMode=PixelOffsetMode.Half;
            asset("Light","Computer",64,85,61);
            txt("Watercolor",en,49,true,"132D55",141,59);
            rect("C5D1E3",434,45,2,33);
            txt("Whistler",en,32,true,"316AC5",459,60);
            txt("Windows 10 / 11",en,26,false,"495F80",1750,61,true);
            panel(50,121,false);panel(914,121,true);
            txt("开始按钮需要单独运行 Whistler Start。上图为资源对照，实际按钮大小随任务栏缩放。",cn,19,false,"4D6385",52,1046);
            txt("Watercolor Whistler   /   2.1",en,19,false,"4D6385",1750,1046,true);
            page.Save("release/Watercolor-Preview.png",ImageFormat.Png);
        }
    }
}
