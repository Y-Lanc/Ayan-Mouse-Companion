using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
namespace Ayan {
  internal partial class Tests {
    static double Ease(double t){return Dragon.Smooth(t);}
    static Color C(int rgb){return Color.FromArgb(255,Color.FromArgb(rgb));}
    static void LeapDemo(){
      Directory.CreateDirectory("work/leap");
      var area=new Rectangle(0,0,800,460);
      var f=new Flight{X=201,Y=248,Size=245,Time=.36,Age=1.5};
      var tap=new Tap();var here=new Point(72,283);
      int n=0;
      using(var r=new Dragon())
      using(var bmp=new Bitmap(800,460,PixelFormat.Format32bppArgb))
      using(var g=Graphics.FromImage(bmp)){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        for(int i=0;i<96;i++){
          int frame=i%48;
          int a=i<48?72:728,b=800-a;
          double t=frame/24.0;
          here=new Point((int)Math.Round(a+(b-a)*Ease((frame-5)/6.0)),(int)(283-83*Math.Sin(Math.PI*Ease((frame-5)/6.0))));
          if(frame==11)tap.Begin(here,i/24.0);
          if(frame==13&&tap.Release(here,i/24.0,5)){f.ClickPounce(here.X,here.Y,area);n++;}
          f.Tick(1.0/24,here.X,here.Y,area);
          var tile=r.Render(f,f.Size);
          using(var br=new LinearGradientBrush(new Point(0,0),new Point(0,465),C(0xfffdfb),C(0xf2edfc)))g.FillRectangle(br,0,0,800,460);
          using(var p=new Pen(Color.FromArgb(19,118,86,171))){
            for(int k=0;k<21;k++){g.DrawLine(p,40*k,0,40*k,460);g.DrawLine(p,0,40*k,800,40*k);}
          }
          Glass.Label(g,"左键扑来",400,39,24,C(0x5e408d),FontStyle.Bold);
          if(frame>=11&&frame<27){
            var age=(frame-11)/16f;
            float rad=9+44*age;
            using(var pen=new Pen(Color.FromArgb((int)(214*(1-age)),116,64,201),3))g.DrawEllipse(pen,here.X-rad,here.Y-rad,2*rad,2*rad);
          }
          Dragon.Shadow(g,(float)f.X,(float)(f.Y+.5*f.Size),(float)f.Size,(float)(1-f.Lift/f.Size*1.84));
          g.DrawImageUnscaled(tile,(int)Math.Round(f.X-tile.Width*.5),(int)Math.Round(f.Y-f.Lift-tile.Height*.5));
          int d=frame==11||frame==12?6:9;
          g.FillEllipse(Brushes.White,here.X-d-2,here.Y-d-2,2*d+4,2*d+4);
          using(var pointer=new SolidBrush(C(0x302344)))
            g.FillEllipse(pointer,here.X-d,here.Y-d,2*d,2*d);
          bmp.Save("work/leap/"+i.ToString("000")+".png",ImageFormat.Png);
        }
      }
      if(n!=2)throw new Exception("missed click");
    }
  }
}