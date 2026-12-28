using System;
using System.Drawing;
using System.Drawing.Drawing2D;
namespace Ayan {
  sealed partial class Dragon {
    static Color Tint(int rgb,double a){return Color.FromArgb((int)(Sat(a)*255),Color.FromArgb(rgb));}
    static void Charm(Graphics g,double x,double y,double r,bool heart,double a,double spin=0){
      if(a<=0||r<.3)return;
      var save=g.Save();g.TranslateTransform((float)x,(float)y);g.RotateTransform((float)spin);
      g.ScaleTransform((float)r/10,(float)r/10);
      using(var p=new GraphicsPath()){
        if(heart){p.AddBezier(0,-5,-8,-15,-17,-1,0,10);p.AddBezier(0,10,17,-1,8,-15,0,-5);}
        else{p.AddBezier(0,-12,2,-3,3,-2,10,0);p.AddBezier(10,0,3,2,2,3,0,12);p.AddBezier(0,12,-2,3,-3,2,-10,0);p.AddBezier(-10,0,-3,-2,-2,-3,0,-12);}
        p.CloseFigure();
        using(var outline=new Pen(Tint(0x653059,a*.42),3.6f))
        using(var white=new Pen(Tint(0xffffff,a),2.35f))
        using(var b=new LinearGradientBrush(new Point(0,-8),new Point(0,9),Tint(heart?0xffc1d9:0xfff4ac,a),Tint(heart?0xfd638f:0xffab32,a))){
          outline.LineJoin=white.LineJoin=LineJoin.Round;
          g.DrawPath(outline,p);g.DrawPath(white,p);g.FillPath(b,p);
        }
      }
      g.Restore(save);
    }
    void Decorations(Graphics g){
      if(f.State=="sleep"){
        for(int i=0;i<3;i++){
          double t=(Time*.53+i/3.0)%1;
          var s=g.Save();g.TranslateTransform((float)(49+22*t+4*Math.Sin(7*t)),(float)(-92-58*t));
          g.RotateTransform((float)(Math.Sin(t*7)*13+7));float r=(float)(2.6+t*3.2);
          var pts=new[]{new PointF(-r,-r),new PointF(r,-r),new PointF(-r,r),new PointF(r,r)};
          using(var p=new Pen(Tint(0xffffff,Bell(t)),4))using(var b=new Pen(Tint(Night?0x1a766f:0x593380,Bell(t)),2.1f)){
            p.LineJoin=b.LineJoin=LineJoin.Round;g.DrawLines(p,pts);g.DrawLines(b,pts);
          }g.Restore(s);
        }
      }
      if(f.State=="heart"||f.State=="happy"){
        for(int i=0;i<6;i++){
          double t=(Age-i*.125)/.81;
          double w=Bell(t);
          Charm(g,(i%2==0?1:-1)*(48+i*4+Math.Sin(t*4+i)*10),-139-t*80, w*(i%3==0?10:7),true,w,(i%2==0?1:-1)*14);
        }
      }
      if(f.State=="dizzy"){
        for(int i=0;i<4;i++){
          double th=i*Math.PI/2+Time*5;
          Charm(g,Math.Cos(th)*52,-193+Math.Sin(th)*11,7,false,Smooth((3.5-Age)*2),Time*140);
        }
      }
      if(f.State=="ink"||f.State=="pounce"||f.State=="wave"||f.State=="heart"){
        for(int i=0;i<4;i++){
          double t=(Age*1.15+.25*i)%1;
          Charm(g,(i%2==0?1:-1)*(68+i*3),-48-i*32-t*20,7*Bell(t),false,Bell(t),t*55);
        }
      }
    }
    public static void Shadow(Graphics g,float x,float y,float size,float strength){
      var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/200,size/200);
      for(int i=0;i<16;i++){
        float r=20+i*3.2f;
        using(var b=new SolidBrush(Tint(0x321b53,.019*strength)))g.FillEllipse(b,-r,-r*.13f,2*r,r*.26f);
      }
      g.Restore(state);
    }
  }
}