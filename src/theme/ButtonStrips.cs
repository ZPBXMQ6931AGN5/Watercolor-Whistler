using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
class Demo {
    public static void Main(){
        using(var source=ButtonArt.Source())
        using(var chart=new Bitmap(865,348))
        using(var g=Graphics.FromImage(chart)){
            g.Clear(Color.FromArgb(227,233,241));
            using(var mark=ButtonArt.Logo(source))using(var big=ButtonArt.Scale(mark,126,108))g.DrawImageUnscaled(big,705,80);
            foreach(bool dark in new[]{false,true})foreach(bool full in new[]{false,true}){
                string f=(dark?"Dark":"Light")+(full?"-Start":"-Flag");
                using(var strip=new Bitmap(full?55:29,3*(full?22:25)))using(var v=Graphics.FromImage(strip)){
                    for(int i=0;i<3;i++)using(var face=ButtonArt.Face(source,dark,full,i))using(var doubled=ButtonArt.Scale(face,face.Width*3,face.Height*3)){
                        g.DrawImageUnscaled(doubled,15+(full?0:180)+(dark?310:0),15+88*i);
                        g.DrawImageUnscaled(face,22+(full?0:176)+(dark?310:0)+i*(full?56:30),285);
                        v.DrawImageUnscaled(face,0,i*face.Height);
                    }
                    strip.Save("UI/"+f+".png",ImageFormat.Png);
                }
            }
            chart.Save("UI/Check.png",ImageFormat.Png);
        }
    }
}
