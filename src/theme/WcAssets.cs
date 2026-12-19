using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public class Watercolor {
    Graphics g;
    bool night;
    string ink, rim, fill, hi, ice, royal, shadow, trim, body, detail;
    int size;
    public Watercolor(bool dark) {
        night=dark;
        ink=dark?"E2F2FF":"0F2857";
        rim=dark?"09214D":"F8FCFF";
        fill=dark?"112D62":"FAFDFF";
        hi=dark?"81C8FF":"4893F9";
        ice=dark?"BCDFFF":"D2ECFF";
        royal=dark?"467CCF":"2556B0";
        shadow=dark?"082047":"203E6C";
        trim=dark?"BDDFFF":"375083";
        body=dark?"324F82":"F6FAFF";
        detail=dark?"EBF7FF":"114180";
    }
    static Color C(string hex) {
        return Color.FromArgb(unchecked((int)(Convert.ToUInt32(hex,16) | (hex.Length<=6?0xff000000U:0))));
    }
    static GraphicsPath P(params float[] xy){
        PointF[] pts=new PointF[xy.Length/2]; for(int i=0;i<pts.Length;i++)pts[i]=new PointF(xy[i*2],xy[i*2+1]);
        var a=new GraphicsPath();a.AddPolygon(pts);a.CloseFigure();return a;
    }
    static GraphicsPath R(float x,float y,float w,float h,float r) {
        var a=new GraphicsPath(); float d=2*r;
        if (d<=0) {a.AddRectangle(new RectangleF(x,y,w,h));return a;}
        a.AddArc(x,y,d,d,180,90);a.AddArc(x+w-d,y,d,d,270,90);
        a.AddArc(x+w-d,y+h-d,d,d,0,90);a.AddArc(x,y+h-d,d,d,90,90);a.CloseFigure();return a;
    }
    static GraphicsPath E(float x,float y,float w,float h) {
        var a=new GraphicsPath();a.AddEllipse(x,y,w,h);a.CloseFigure();return a;
    }
    void Paint(GraphicsPath path,string hex) {
        using (var b=new SolidBrush(C(hex)))g.FillPath(b,path);
    }
    void Grad(GraphicsPath path,string from,string to,float ang=90) {
        var r=path.GetBounds();r.Inflate(0.1f,0.1f);
        using (var b=new LinearGradientBrush(r,C(from),C(to),ang))g.FillPath(b,path);
    }
    void Edge(GraphicsPath path,string clr,float width) {
        using(var pen=new Pen(C(clr),width)) {pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;g.DrawPath(pen,path);}
    }
    void Line(string clr,float w,params float[] xy){
        var a=new GraphicsPath();
        for(int i=2;i<xy.Length;i+=2)a.AddLine(xy[i-2],xy[i-1],xy[i],xy[i+1]);
        Edge(a,clr,w);a.Dispose();
    }
    void Dot(string clr,float x,float y,float r){using (var a=E(x-r,y-r,2*r,2*r))Paint(a,clr);}
    void Box(string clr,float x,float y,float w,float h,float rad=0){using(var a=R(x,y,w,h,rad))Paint(a,clr);}
    void Gem(GraphicsPath path,string from,string to,string edge,float w,float ang=90){
        Grad(path,from,to,ang);if(w>0)Edge(path,edge,w);path.Dispose();
    }
    void DeskShadow(float x,float y,float w){
        Paint(E(x-2,y-1,w+4,4),"1B081840"); Paint(E(x,y-.5f,w,3),"36081840");
    }
    void Crt(){
        string hiCase=night?"A6C2DF":"FFFFFF",face0=night?"6983A3":"F9F8ED",face1=night?"34496A":"B9BEBE";
        string side=night?"13233D":"828C97",outer=night?"C4DEFF":"333F54";
        // A low desktop case with the old CRT foot, vent slots and drive LED.
        DeskShadow(6,57,48);
        Gem(P(4,44,18,37,59,37,59,49,46,58,4,58),"8295AF",side,outer,1.45f,52);
        Gem(P(4,44,17,37,59,37,46,44),hiCase,face1,outer,1.15f);
        Gem(R(4,44,42,14,1.25f),face0,face1,outer,1.45f);
        Line(hiCase,1,5.3f,45.3f,44.8f,45.3f);
        Box("142641",8,48,15,2.7f,.5f);Box("D3E3F0",9,51,14,.9f);Box("1C3356",18,53,4,1.5f,.25f);
        Box(side,27,48,6,6,.6f);Box(face0,28,49,4,4,.4f);
        Dot("233450",39,51,2.2f);Dot("5EFFB9",39,51,1.32f);
        if(size>=32)for(int i=0;i<4;i++)Line(night?"597597":"526072",.9f,49,46+i*2.2f,56,41+i*2.2f);
        Gem(P(16,41,22,35,42,35,39,43,16,43),face1,side,outer,1);
        Gem(P(6,10,18,4,51,4,57,8,55,30,44,40,8,38),face0,face1,outer,1.4f);
        Gem(P(43.6f,10,52,4.4f,57,8,55,30,43.6f,39.7f),night?"536C96":"B2B9BF",side,outer,1.25f,12);
        if(size>=32)for(int i=0;i<4;i++)Line(night?"223858":"4E5F72",1,47.7f+i*1.8f,13.2f-i,47.7f+i*1.8f,19.6f-i);
        Gem(R(4.5f,9.2f,40.5f,31.7f,3),face0,face1,outer,1.55f,62);
        Line(hiCase,1.2f,6,36,6,12,7.5f,10.7f,42.5f,10.7f);
        Gem(R(7.7f,12.3f,33.8f,24.2f,3.2f),side,hiCase,side,1);
        Gem(R(9,13.4f,31,21.2f,2.75f),night?"6386BD":"DBFAFF",night?"1B3155":"4480CE","213B66",1.1f,56);
        Grad(P(10,16,13,14.3f,38,14.3f,20,19,10,26),"A8F2FDFF","02F8FFFF",70);
        Dot("204456",37.8f,38.7f,1.25f);Dot("79FFD4",37.8f,38.7f,.8f);
        using(var mark=ButtonArt.Logo(styleSheet)){
            var s=g.Save();
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.DrawImage(mark,new RectangleF(12.4f,14.2f,22.5f,19.3f));
            g.Restore(s);
        }
    }
    static readonly Bitmap styleSheet=ButtonArt.Source();
    void Display(){Crt();}
    void Folder(){
        DeskShadow(9,55.5f,46);
        var back=new GraphicsPath();
        back.AddArc(5,9,8,8,180,90);
        back.AddLine(9,9,24,9);back.AddLine(24,9,30,15);
        back.AddArc(50,15,8,8,270,90);
        back.AddLine(58,19,58,50);back.AddLine(58,50,5,50);back.CloseFigure();
        Gem(back,night?"FABA68":"FFE496",night?"B8602B":"DE8727",night?"FFD798":"915A26",1.6f);
        Line("C5FFFFE4",1.5f,10,11,23,11,29,17,53,17);
        Gem(R(10,20,44,21,2),"FBFFFF","D0E5FD",night?"253F74":"9C7738",1.3f);
        Box("6193DC",14,23,16,2,1);
        var f=new GraphicsPath();
        f.AddArc(2.7f,26,6,6,180,90);f.AddLine(5.7f,26,31,26);f.AddLine(31,26,35.5f,23);
        f.AddArc(54.9f,23,6,6,270,100);f.AddLine(60.85f,26.52f,57.5f,52);
        f.AddBezier(57.5f,52,57,55,56,56,53,56);f.AddLine(53,56,10,56);
        f.AddBezier(10,56,7,56,6,55,5.7f,52);f.CloseFigure();
        Gem(f,night?"EAA658":"FFF0AD",night?"AC5F2D":"FFBD49",night?"FFE1A2":"8B5521",1.6f,74);
        Line("CCFFF5C2",1.4f,5,28,31.4f,28,36,25,58,25);
        if(size>=32){Box("FDFFF3",11,32,14,8,1);Box("7397C8",13,34,10,1.3f);Box("7397C8",13,37,6,1);}
        Gem(E(29,28,29,29),night?"73BAFF":"66B3FF",night?"174283":"2552BA",night?"EEF9FF":"17417F",1.55f,69);
        var user=new GraphicsPath();
        user.AddBezier(35,50,35,42,52,42,52,50);user.AddBezier(52,50,50,53,37,53,35,50);user.CloseFigure();
        Paint(user,"F8FCFF");Dot("F8FCFF",43.5f,38.5f,4.6f);
    }
    void Network(){
        DeskShadow(8,56.5f,47);
        Gem(E(13,4,47,47),night?"3280BD":"6FE6EF",night?"0B215C":"1C5FBC",trim,1.65f,62);
        var clip=g.Save();g.SetClip(E(13,4,47,47));
        string grid=night?"81CDF7":"C5F6FF";
        float lw=size<=24?2.4f:1.6f;
        Edge(E(24,3.8f,25,47.4f),grid,lw);
        Line(grid,lw,36.5f,4,36.5f,51);
        Line(grid,lw,13,27.5f,60,27.5f);
        Edge(E(8,-3,57,21),grid,lw);
        Edge(E(8,37,57,21),grid,lw);
        Grad(E(18,6,35,19),"8FFFFFFF","04E7FFFF");
        g.Restore(clip);
        Edge(E(13,4,47,47),trim,1.75f);
        var s=g.Save();g.TranslateTransform(0,20);g.ScaleTransform(.7f,.69f);Crt();g.Restore(s);
    }
    void Paper(float x,float y,float a,string tint) {
        var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(a);
        Gem(P(-8,-12,4,-12,9,-7,9,13,-8,13),"FFFEF7",tint,"365888",1.15f);
        Paint(P(4,-12,4,-7,9,-7),tint);
        Line("88829CC0",1.25f,-5,-5,2,-5);Line("88829CC0",1.25f,-5,-2,6,-2);
        g.Restore(s);
    }
    void Bin(bool full){
        DeskShadow(14,56,36);
        var bin=new GraphicsPath();
        bin.AddLine(10.5f,15.8f,15,51);
        bin.AddBezier(15,51,16,61.4f,48,61.4f,49,51);
        bin.AddLine(49,51,53.5f,15.8f);bin.CloseFigure();
        Grad(bin,night?"203861":"D5E8FF",night?"3E6FAA":"F4FCFF",5);
        var st=g.Save();g.SetClip(bin);
        Grad(R(11,15,20,45,0),night?"70ADDFFF":"CCFFFFFF","13EEF8FF",5);
        Grad(R(40,17,15,44,0),"05A2C4F5",night?"B113264D":"AB6292C9",0);
        Line("81FFFFFF",1.6f,14,22,18.5f,51);
        Line("55FFFFFF",1.2f,50,23,46,51);
        g.Restore(st);
        Edge(bin,trim,1.6f);
        Gem(E(9,9.5f,46,13.5f),night?"639AD5":"F9FDFF",night?"091E47":"99BADC",trim,1.7f);
        Gem(E(12,12,40,9),night?"081634":"37649F",night?"467ABB":"C1DBF4",trim,.8f);
        if(full){
            var s=g.Save();
            var inside=new GraphicsPath();inside.AddLine(10,0,54,0);inside.AddLine(54,0,52,16);inside.AddBezier(52,16,52,22.5f,12,22.5f,12,16);inside.CloseFigure();
            g.SetClip(inside);
            Paper(23,17,-24,"86BAF9");Paper(43,18,25,"FFBF74");Paper(31,14,-6,"C3DDFF");
            g.Restore(s);
        }
        var lip=new GraphicsPath();lip.AddBezier(9.7f,16,10,25,54,25,54.3f,16);
        Edge(lip,night?"D6F1FF":"F6FCFF",1.65f);
        string arr=night?"80F3CD":"1C8962";
        for(int i=0;i<3;i++){
            var s=g.Save();g.TranslateTransform(32,38.5f);g.RotateTransform(i*120);
            Paint(P(-4.25f,-7.7f,-1.56f,-12.4f,0,-12.95f,1.56f,-12.4f,5.1f,-6.28f,7.35f,-7.58f,6,-1.1f,-.1f,-3.3f,1.98f,-4.48f,0,-7.9f,-1.14f,-5.9f),arr);
            g.Restore(s);
        }
    }

    void Outline(GraphicsPath p,string bottom) {
        Edge(p,rim,3.0f);
        Grad(p,night?"254D8A":"FFFFFF",bottom,72);
        Edge(p,ink,1.35f);
    }
    void Arrow(bool small){
        var a=g.Save();
        if(small)g.ScaleTransform(.83f,.83f);
        var t=P(2,2,2.1f,22.2f,7.6f,17.5f,11.9f,27.2f,16.3f,25.2f,12,15.8f,19.3f,15.5f);
        Outline(t,night?"081C44":"D1E8FF");
        Line(night?"B982CDFF":"B1FFFFFF",1.12f,3.5f,17.4f,3.5f,5.3f,14.8f,14.1f);
        if(!small){
            float s=2.2f,x=4.6f,y=9.5f;
            Box(hi,x,y,s,s);Box(royal,x+s,y+s,s,s);
            Box(hi,x,y+s*2,s,s);
        }
        g.Restore(a);
    }
    void Spin(int frame, bool small){
        float pitch=small?4.2f:6.2f,block=pitch*.91f,x=small?24.2f:16,y=small?9.1f:16;
        int[] ix={-1,0,1,1,1,0,-1,-1},iy={-1,-1,-1,0,1,1,1,0};
        for(int i=0;i<8;i++){
            float px=x+ix[i]*pitch-block*.5f,py=y+iy[i]*pitch-block*.5f;
            var q=R(px,py,block,block,.42f);
            int d=(i-frame+8)%8;
            string[] col=night?new[]{"F7FCFF","335392","395DA3","4775BE","5389D9","70AFFF","93D6FF","BCEDFF"}:
                new[]{"FAFFFF","264985","2D5FB6","3875D1","589BF4","79B7FF","9FD4FF","C7EBFF"};
            Edge(q,night?"DDF7FF":"0C285B",.98f);Paint(q,col[d]);
        }
        Box(night?"DB112C5D":"DEFFFFFF",x-pitch/2,y-pitch/2,pitch,pitch,.35f);
    }
    void Hand(string type){
        var s=g.Save();
        if(type!="Hand"){g.TranslateTransform(0,1);g.ScaleTransform(.78f,.78f);}
        var p=new GraphicsPath();
        p.AddLine(10,16.1f,10,4);
        p.AddBezier(10,4,10,1.2f,14.4f,1.2f,14.4f,4);
        p.AddLine(14.4f,4,14.4f,12);
        p.AddBezier(14.4f,12,14.4f,8.8f,18.4f,8.8f,18.4f,12);
        p.AddLine(18.4f,12,18.4f,13.2f);
        p.AddBezier(18.4f,13.2f,18.4f,10.2f,22.6f,10.2f,22.6f,13.3f);
        p.AddLine(22.6f,13.3f,22.6f,14.7f);
        p.AddBezier(22.6f,14.7f,22.6f,12.1f,26.7f,12.1f,26.7f,15.6f);
        p.AddBezier(26.7f,15.6f,26.7f,22,24.4f,23.5f,23.8f,26.7f);
        p.AddLine(23.8f,26.7f,23.8f,29);p.AddLine(23.8f,29,11.2f,29);
        p.AddLine(11.2f,29,11.2f,26.9f);
        p.AddBezier(11.2f,26.9f,11.2f,26.9f,7,22.3f,3.9f,16.9f);
        p.AddBezier(3.9f,16.9f,3.9f,16.9f,1.2f,12.6f,6.5f,12.2f);
        p.AddLine(6.5f,12.2f,10,16.1f);p.CloseFigure();
        Outline(p,night?"0B2757":"D7EBFF");
        Box(royal,12,25,11,3.1f);Box(hi,12,25,3,3.1f);Box(ice,15,25,3,3.1f);
        Line(ink,1,11.5f,24.5f,23.4f,24.5f);
        g.Restore(s);
        if(type=="Person"){
            var h=new GraphicsPath();h.AddBezier(18.7f,13.8f,18.7f,6.3f,30,6.3f,30,13.8f);h.CloseFigure();
            Edge(h,rim,2.8f);Edge(h,ink,1.4f);Paint(h,hi);
            var head=E(21.1f,1.8f,6.3f,6.3f);Edge(head,rim,2.8f);Edge(head,ink,1.5f);Paint(head,ice);
        }else if(type=="Pin"){
            var pin=new GraphicsPath(); pin.AddBezier(24,16,22,13,18.5f,10,18.5f,7);
            pin.AddBezier(18.5f,7,18.5f,0,29.5f,0,29.5f,7);pin.AddBezier(29.5f,7,29.5f,10,26,13,24,16);pin.CloseFigure();
            Edge(pin,rim,3);Edge(pin,ink,1.65f);Paint(pin,hi);Dot("113273",24,7,2.1f);Dot("F7FCFF",24,7,1.35f);
        }
    }
    void SizeCursor(string type) {
        var s=g.Save();g.TranslateTransform(16,16);
        if(type=="SizeWE")g.RotateTransform(90);
        if(type=="SizeNWSE")g.RotateTransform(-45);
        if(type=="SizeNESW")g.RotateTransform(45);
        bool all=type=="SizeAll",up=type=="UpArrow";
        float end=all?9:7.7f;
        var path=all?P(0,-14,4.3f,-8,1.65f,-8,1.65f,-1.65f,8,-1.65f,8,-4.3f,14,0,8,4.3f,8,1.65f,1.65f,1.65f,1.65f,8,4.3f,8,0,14,-4.3f,8,-1.65f,8,-1.65f,1.65f,-8,1.65f,-8,4.3f,-14,0,-8,-4.3f,-8,-1.65f,-1.65f,-1.65f,-1.65f,-8,-4.3f,-8):
          up?P(0,-14,9,-3.5f,3,-3.5f,3,11,-3,11,-3,-3.5f,-9,-3.5f):
          P(0,-13,5,-end,1.85f,-end,1.85f,end,5,end,0,13,-5,end,-1.85f,end,-1.85f,-end,-5,-end);
        Outline(path,night?"204279":"DAEDFF");
        Box(hi,-1.13f,-1.13f,2.26f,2.26f);
        if(up){Box(royal,-1.13f,1.13f,2.26f,2.26f);}
        g.Restore(s);
    }
    void Cursor(string kind,int frame){
        switch(kind){
            case "Arrow":Arrow(false);break;
            case "Help":
                Arrow(true);
                var badge=E(16.6f,2,13.6f,13.6f);Edge(badge,"FCFFFF",2.7f);Edge(badge,"0C2A60",1.55f);
                Grad(badge,"4286F4","1D49AC");
                var q=new GraphicsPath();q.AddBezier(21,6.7f,21.1f,3.8f,26.4f,3.9f,25.8f,7);q.AddBezier(25.8f,7,25.6f,8.3f,23.3f,8.2f,23.3f,10.1f);
                Edge(q,"FFFFFF",1.85f);Dot("FFFFFF",23.35f,12.7f,1.05f);break;
            case "AppStarting":Arrow(true);Spin(frame,true);break;
            case "Wait":Spin(frame,false);break;
            case "Hand":case "Pin":case "Person":Hand(kind);break;
            case "SizeWE":case "SizeNS":case "SizeNWSE":case "SizeNESW":case "SizeAll":case "UpArrow":
                SizeCursor(kind);break;
            case "No":
                var ring=E(5.4f,5.4f,21.2f,21.2f);
                foreach(var l in new[]{Tuple.Create("FDFFFF",5.5f),Tuple.Create("5D1E34",4.05f),Tuple.Create(night?"FF967B":"EA5643",2.65f)}){
                    Edge(ring,l.Item1,l.Item2);Line(l.Item1,l.Item2,8.6f,8.6f,23.4f,23.4f);
                } break;
            case "IBeam":
                foreach(var t in new[]{Tuple.Create(rim,3.25f),Tuple.Create(ink,1.55f)}){
                    Line(t.Item1,t.Item2,12,5,14.1f,5,16,6.4f,17.9f,5,20,5);
                    Line(t.Item1,t.Item2,16,6.4f,16,25.6f);
                    Line(t.Item1,t.Item2,12,27,14.1f,27,16,25.6f,17.9f,27,20,27);
                }break;
            case "Crosshair":
                for(int i=0;i<4;i++){
                    var m=g.Save();g.TranslateTransform(16.5f,16.5f);g.RotateTransform(90*i);
                    Box(rim,-1.45f,-12.5f,2.9f,11.3f);Box(ink,-.57f,-11.5f,1.14f,9.4f);g.Restore(m);
                }
                Box(hi,16,16,1,1);break;
            case "NWPen":
                var pen=P(2.3f,29.6f,4.7f,21.3f,23.5f,2.65f,25.5f,2,30,6.25f,29.1f,8.4f,10.3f,27.4f);
                Outline(pen,night?"183465":"D6EAFF");
                Paint(P(6,21.1f,21,6.1f,25.7f,10.8f,10.7f,25.75f),royal);
                Line(hi,1.5f,8,21.4f,21.4f,8);
                Line(ink,1.4f,21,5.8f,26.1f,10.8f);Paint(P(3,28.9f,4,25.2f,6.6f,27.8f),ink);break;
        }
    }
    public int[] Hot(string kind){
        switch(kind){
            case "Arrow":case "AppStarting":case "Help":return new[]{2,2};
            case "NWPen":return new[]{2,29};
            case "UpArrow":return new[]{16,2};
            case "Hand":return new[]{12,2};
            case "Person":case "Pin":return new[]{9,3};
            default:return new[]{16,16};
        }
    }

    public Bitmap Draw(string name, int n, bool ico,int frame){
        size=n;
        const int ss=4;
        using (var scratch=new Bitmap(n*ss,n*ss,PixelFormat.Format32bppPArgb)) {
            using(g=Graphics.FromImage(scratch)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                float scale=n*ss/(ico?64f:32f);g.ScaleTransform(scale,scale);
                if(ico){
                    switch(name){
                        case "Computer":Display();break;
                        case "Files":Folder();break;
                        case "Network":Network();break;
                        case "Empty":Bin(false);break;
                        case "Full":Bin(true);break;
                    }
                }else Cursor(name,frame);
            }
            var bitmap=new Bitmap(n,n,PixelFormat.Format32bppArgb);
            var src=scratch.LockBits(new Rectangle(0,0,n*ss,n*ss),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            var dst=bitmap.LockBits(new Rectangle(0,0,n,n),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            byte[] hiData=new byte[src.Stride*n*ss],low=new byte[dst.Stride*n];
            Marshal.Copy(src.Scan0,hiData,0,hiData.Length);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                int b=0,green=0,r=0,a=0;
                for(int j=0;j<ss;j++){
                    int k=(y*ss+j)*src.Stride+x*ss*4;
                    for(int i=0;i<ss;i++,k+=4){b+=hiData[k];green+=hiData[k+1];r+=hiData[k+2];a+=hiData[k+3];}
                }
                int h=y*dst.Stride+x*4;
                if(a>=ss*ss/2){
                    low[h]=(byte)Math.Min(255,(b*255+a/2)/a);low[h+1]=(byte)Math.Min(255,(green*255+a/2)/a);
                    low[h+2]=(byte)Math.Min(255,(r*255+a/2)/a);low[h+3]=(byte)((a+ss*ss/2)/(ss*ss));
                }
            }
            Marshal.Copy(low,0,dst.Scan0,low.Length);bitmap.UnlockBits(dst);scratch.UnlockBits(src);
            return bitmap;
        }
    }
    static byte[] DIB(Bitmap bmp, bool isIcon){
        int n=bmp.Width;
        using(var mem=new MemoryStream()){
            using(var w=new BinaryWriter(mem)){
                if(isIcon && n>=128){bmp.Save(mem,ImageFormat.Png);return mem.ToArray();}
                int stride=((n+31)/32)*4;
                w.Write(40);w.Write(n);w.Write(n*2);w.Write((ushort)1);w.Write((ushort)32);
                w.Write(0);w.Write(4*n*n+stride*n);w.Write(0);w.Write(0);w.Write(0);w.Write(0);
                byte[] andBits=new byte[stride*n];
                for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                    var pix=bmp.GetPixel(i,n-j-1);w.Write(pix.ToArgb());
                    if(pix.A==0)andBits[j*stride+(i>>3)]|=(byte)(128>>(i&7));
                }
                w.Write(andBits);return mem.ToArray();
            }
        }
    }
    public byte[] Resource(string name,bool ico,int frame,string preview) {
        bool ani=name=="AppStarting" || name=="Wait";
        int[] sizes=ico?new int[]{256,240,216,192,168,160,144,132,128,120,112,108,96,88,84,80,72,64,60,56,48,44,40,36,32,28,24,20,16}:
            ani?new int[]{64,56,48,40,32}:new int[]{160,144,128,112,96,88,80,72,64,56,48,40,32};
        var imgs=new List<byte[]>();
        foreach (int n in sizes){
            using(Bitmap b=Draw(name,n,ico,frame)){
                if(frame==0 && (n==64||n==32||n==96||n==48||n==256))b.Save(Path.Combine(preview,name+"-"+n+".png"),ImageFormat.Png);
                imgs.Add(DIB(b,ico));
            }
        }
        using(var m=new MemoryStream()){
            using(var w=new BinaryWriter(m)){
                w.Write((ushort)0);w.Write((ushort)(ico?1:2));w.Write((ushort)sizes.Length);
                int off=6+sizes.Length*16;int[] hot=Hot(name);
                for(int i=0;i<sizes.Length;i++){
                    int n=sizes[i];
                    w.Write((byte)n);w.Write((byte)n);w.Write((ushort)0);
                    w.Write((ushort)(ico?1:(hot[0]*n+16)/32));w.Write((ushort)(ico?32:(hot[1]*n+16)/32));
                    w.Write(imgs[i].Length);w.Write(off);off+=imgs[i].Length;
                }
                foreach(byte[] b in imgs)w.Write(b);return m.ToArray();
            }
        }
    }
    static void Chunk(BinaryWriter w,string id,byte[] buf) {
        w.Write(System.Text.Encoding.ASCII.GetBytes(id));w.Write(buf.Length);w.Write(buf);
        if((buf.Length&1)>0)w.Write((byte)0);
    }
    public byte[] ANI(string name,string pr){
        using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){
            w.Write(0x4e4f4341);
            using(var h=new MemoryStream())using(var b=new BinaryWriter(h)){
                foreach(int i in new[]{36,8,8,0,0,32,1,6,1})b.Write(i);
                Chunk(w,"anih",h.ToArray());
            }
            using(var l=new MemoryStream())using(var b=new BinaryWriter(l)){
                b.Write(0x6d617266);
                for(int i=0;i<8;i++)Chunk(b,"icon",Resource(name,false,i,pr));
                Chunk(w,"LIST",l.ToArray());
            }
            using(var outer=new MemoryStream())using(var b=new BinaryWriter(outer)){
                Chunk(b,"RIFF",m.ToArray());return outer.ToArray();
            }
        }
    }
    public static void Main(string[] args){
        string[] icons={"Computer","Files","Network","Empty","Full"};
        string[] cur={"Arrow","Help","AppStarting","Wait","Crosshair","IBeam","NWPen","No","SizeNS","SizeWE","SizeNWSE","SizeNESW","SizeAll","UpArrow","Hand","Pin","Person"};
        foreach(bool night in new bool[]{false,true}){
            var wc=new Watercolor(night);string name=night?"Dark":"Light";
            var dir=Path.Combine(".","pack",name);var pr=Path.Combine(".","render",name);
            Directory.CreateDirectory(dir);Directory.CreateDirectory(pr);
            string prefix=night?"WSD2-":"WSL2-";
            foreach(string ico in icons)File.WriteAllBytes(Path.Combine(dir,prefix+ico+".ico"),wc.Resource(ico,true,0,pr));
            foreach(string item in cur){
                bool ani=item=="AppStarting"||item=="Wait";
                File.WriteAllBytes(Path.Combine(dir,prefix+item+(ani?".ani":".cur")),ani?wc.ANI(item,pr):wc.Resource(item,false,0,pr));
            }
            using(var sheet=new Bitmap(1090,460)) using(var g=Graphics.FromImage(sheet)){
                g.Clear(C(night?"101D36":"D9E8FF"));
                for(int i=0;i<5;i++){
                    using(var icon=wc.Draw(icons[i],160,true,0))g.DrawImageUnscaled(icon,18+i*210,10);
                    using(var icon=wc.Draw(icons[i],32,true,0))g.DrawImageUnscaled(icon,82+i*210,184);
                }
                for(int i=0;i<cur.Length;i++){
                    using(var mouse=wc.Draw(cur[i],64,false,0))g.DrawImageUnscaled(mouse,43+(i%9)*116,240+(i/9)*110);
                    using(var mouse=wc.Draw(cur[i],32,false,0))g.DrawImageUnscaled(mouse,57+(i%9)*116,312+(i/9)*110);
                }
                sheet.Save(Path.Combine(pr,"review.png"),ImageFormat.Png);
            }
            Console.WriteLine("Compiled "+name+" icons and pointers.");
        }
    }
}
