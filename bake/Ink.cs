using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Ayan.Baking
{
    // Freeze shared vector geometry and gradients once per build.
    internal partial class Art
    {
        internal DrawingContext d;
        static readonly Dictionary<string,Brush> Colors = new Dictionary<string,Brush>();
        static readonly Dictionary<string,Pen> Pens = new Dictionary<string,Pen>();
        static readonly Dictionary<string,Geometry> Paths = new Dictionary<string,Geometry>();
        internal const double Tau = 6.283185307179586;
        internal static double Rad(double deg){return deg*Tau/360.0;}
        internal static double Sin(double v){return Math.Sin(v);}
        internal static double Cos(double v){return Math.Cos(v);}
        internal static double Clamp(double v,double lo,double hi){return v<lo?lo:(v>hi?hi:v);}
        internal static double Sat(double v){return Clamp(v,0,1);}
        internal static Point Pt(double x,double y){return new Point(x,y);}
        internal static Color Col(string hex)
        {
            if(hex[0]=='#')hex=hex.Substring(1);
            uint argb=UInt32.Parse(hex,NumberStyles.HexNumber,CultureInfo.InvariantCulture);
            return Color.FromArgb(hex.Length<=6?(byte)255:(byte)(argb>>24),(byte)(argb>>16),(byte)(argb>>8),(byte)argb);
        }
        internal static Brush B(string id)
        {
            if(String.IsNullOrEmpty(id)||id=="-")return null;
            Brush b;if(Colors.TryGetValue(id,out b))return b;
            if(id.IndexOf('/')<0)b=new SolidColorBrush(Col(id));
            else {
                char mark=id[0]; bool radial=mark=='@'||mark=='*';
                string[] parts=("@*=~^".IndexOf(mark)>=0?id.Substring(1):id).Split('/');
                GradientBrush g;
                if(radial){
                    var rg=new RadialGradientBrush();
                    rg.Center=rg.GradientOrigin=mark=='*'?Pt(.5,.5):Pt(.38,.23);
                    rg.RadiusX=rg.RadiusY=mark=='*'?.5:.82;
                    g=rg;
                } else {
                    var lg=new LinearGradientBrush();
                    lg.StartPoint=mark=='='?Pt(0,.5):mark=='~'?Pt(.04,.09):mark=='^'?Pt(.92,.2):Pt(.5,0);
                    lg.EndPoint=mark=='='?Pt(1,.5):mark=='~'?Pt(.84,.86):mark=='^'?Pt(.14,.82):Pt(.5,1);
                    g=lg;
                }
                for(int i=0;i<parts.Length;i++){
                    string[] stop=parts[i].Split(':');
                    double at=stop.Length==1?i/(parts.Length-1.0):Double.Parse(stop[1],CultureInfo.InvariantCulture);
                    g.GradientStops.Add(new GradientStop(Col(stop[0]),at));
                }
                b=g;
            }
            b.Freeze();Colors.Add(id,b);return b;
        }
        internal static Pen PenOf(string color,double w)
        {
            if(String.IsNullOrEmpty(color)||color=="-"||w<=0)return null;
            string key=color+"_"+w.ToString("0.###",CultureInfo.InvariantCulture);
            Pen p;if(Pens.TryGetValue(key,out p))return p;
            p=new Pen(B(color),w){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            p.Freeze();Pens[key]=p;return p;
        }
        internal static Geometry G(string path)
        {
            Geometry geo;
            if(Paths.TryGetValue(path,out geo))return geo;
            geo=Geometry.Parse(path);geo.Freeze();Paths[path]=geo;return geo;
        }
        internal void P(string path,string fill,string line=null,double width=2.7){d.DrawGeometry(B(fill),PenOf(line,width),G(path));}
        internal void S(string path,string line,double width=2){P(path,null,line,width);}
        internal void E(double x,double y,double rx,double ry,string fill,string line=null,double width=2.5)
        {
            if(rx>.0001&&ry>.0001)d.DrawEllipse(B(fill),PenOf(line,width),Pt(x,y),rx,ry);
        }
        internal void L(double x,double y,double x2,double y2,string c,double w=2){d.DrawLine(PenOf(c,w),Pt(x,y),Pt(x2,y2));}
        internal void X(double x,double y,double deg=0,double sx=1,double sy=1,double ax=0,double ay=0)
        {
            double r=Rad(deg),co=Cos(r),si=Sin(r);
            Matrix m=new Matrix(co*sx,si*sx,-si*sy,co*sy,x-co*sx*ax+si*sy*ay,y-si*sx*ax-co*sy*ay);
            var tr=new MatrixTransform(m);tr.Freeze();d.PushTransform(tr);
        }
        internal void Pop(int n=1){while(n-->0)d.Pop();}
        internal void Alpha(double a){d.PushOpacity(Sat(a));}
        internal void Clip(string path){d.PushClip(G(path));}
    }
}
