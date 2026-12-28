using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Ayan {
  sealed partial class Dragon : IDisposable {
    public bool Night;
    public int Pose;
    public int Pin=-1;
    public double Height, Foot,Center,Size,Age,Time;
    public bool Mirrored;
    public Surface Canvas;
    Picture a;Flight f;
    double unit,flip,breathe,turnX,turnY,joy,lean,curl,spin,step,hang;
    double rollSin,rollCos,bodySin,bodyCos,yawSin,yawCos,pitchSin,pitchCos;
    double squash,bounce,close,blink;
    double prevTime=-1,changedAt,fadeStart=-1,fadeDuration; bool changing;
    int oldId=-1;
    public static double Sat(double v){return Math.Max(0,Math.Min(1,v));}
    public static double Smooth(double v){v=Sat(v);return v*v*(3-2*v);}
    static double Bell(double x){return Math.Sin(Math.PI*Sat(x));}
    static double Wave(double t,double at){double d=t-at;return Smooth(d/.07)*Smooth((.195-d)/.09);}
    public void Dispose(){if(Canvas!=null){Canvas.Dispose();Canvas=null;}}
    int Choose() {
      if(Pin>=0)return Pin;
      switch(f.State){
        case "sleep":return 2;
        case "wave":return 4;
        case "ink":return 3;
        case "heart":return 5;
        case "dizzy":return 1;
        case "pounce":return Age>.10&&Age<.67?6:0;
        case "idle":return Age>1.1||Pose==1?1:0;
        case "curious":return Pose==1?1:0;
        case "chase": case "box":
          double angle=Math.Abs(f.Heading);
          if(f.Speed<.13)return 0;
          if(angle>(Pose==8?2.29:2.49))return 8;
          if(angle>(Pose==7?.70:.91))return 7;
          return 0;
      }
      return 0;
    }
    void Animate() {
      Pose=Choose();
      a=Picture.Get(Pose+(Night?10:0));
      changing=a.Id!=oldId&&oldId!=-1&&Pin<0;
      if(changing){
        fadeStart=Time;
        int was=oldId%10;
        fadeDuration=(Pose>=7||was>=7)?.076:(Pose==2||was==2)?.145:.105;
      }
      if(a.Id!=oldId){changedAt=Time;oldId=a.Id;}
      Mirrored=Pose==7&&f.Heading>0;
      flip=Mirrored?-1:1;
      bool run=f.State=="chase"||f.State=="box";
      double v=run?f.Speed:0;
      step=Math.Sin(f.Stride)*v;
      double nod=Math.Cos(2*f.Stride)*v;
      double r=f.State=="sleep"?.54:1;
      breathe=Math.Sin(Time*2.48*r+.33*Math.Sin(.87*Time))*.84+.16*Math.Sin(Time*1.56*r);
      joy=f.State=="happy"?Smooth(Age/.12)*Smooth((1.55-Age)/.30):0;
      close=f.State=="sleep"?1:0;
      blink=Math.Max(Wave(Time%4.7,2.32),Math.Max(Wave(Time%9.8,6.65),Wave(Time%9.8,6.93)));
      double tilt=f.State=="curious"?Bell(Age/1.25):0;
      double jitter=f.State=="dizzy"?Math.Sin(13*Age)*Smooth((3.5-Age)/1.7):0;
      double pickup=f.Dragging?1:0;
      spin=f.State=="dizzy"?Math.PI*2*Smooth(Age/1.25):0;
      double bump=1-Smooth((Time-changedAt)/.145);
      if(prevTime<0||Pin>=0)bump=0;
      prevTime=Time;
      hang=pickup;
      bounce=(.5-.5*nod/Math.Max(.001,v))*v*27+joy*(.5-.5*Math.Cos(Age*15))*27;
      double sign=f.Yaw>=0?1:-1;
      lean=.018*Math.Sin(Time*1.6)+.032*step+.105*f.Swing-.25*f.Swing*pickup+.09*jitter;
      if(Pose==7)lean=f.Swing*.14;
      if(Pose==2)lean=0;
      double roll=.035*Math.Sin(Time*1.35)+.049*f.Yaw+.142*tilt*sign+.123*joy*Math.Sin(10*Age)-.081*f.Swing+.08*jitter;
      if(Pose==2)roll=.007*breathe;
      if(Pose>=7)roll=.023*step;
      double yaw=.33*f.Yaw, pitch=.215*f.Pitch;
      if(Pose==2){yaw*=.3;pitch*=.3;}
      if(Pose>=7){yaw=(Math.Abs(f.Heading)-(Pose==8?Math.PI:Math.PI/2))*.22*Math.Sign(f.Heading)*flip;pitch*=.31;}
      turnX=yaw*31;
      turnY=pitch*18;
      yawCos=Math.Cos(yaw);yawSin=Math.Sin(yaw);pitchCos=Math.Cos(pitch);pitchSin=Math.Sin(pitch);
      rollSin=Math.Sin(roll);rollCos=Math.Cos(roll);
      bodySin=Math.Sin(lean+spin);bodyCos=Math.Cos(lean+spin);
      curl=.17*Math.Sin(3.7*Time)+.058*Math.Sin(6.6*Time+.57)+.3*f.Swing+.09*step;
      squash=f.Squash+.052*bump+.018*v*nod+.026*joy*Math.Cos(Age*15);
    }
    // Use the painted eye spacing to scale a continuous jaw arc across poses.
    // The eye line, hair and the neckline outside the cheeks retain their own anchors.
    void RoundJaw(ref double x,ref double y,double scale) {
      double u=x/scale,v=y/scale;
      if(v<=-78||v>=52||Math.Abs(u)>154)return;
      double cheek=Smooth((v+78)/63)*Smooth((52-v)/53);
      double q=u/100;
      double falloff=Smooth((151-Math.Abs(u))/56);
      double arc=q*q*(.61+.39*q*q);
      double extra=Night?1.07:1;
      double fullness=cheek*falloff*extra;
      double change=Math.Max(-12.5,10.5-(23+Math.Max(0,pitchSin)*13)*arc);
      double mouth=Smooth((v+45)/38);
      // Preserve the smile; strongest adjustment is below the corners of the mouth.
      y+=scale*change*fullness*(.31+.69*mouth);
      x*=1-fullness*(.035-.053*Smooth((-v-6)/31));
    }
    void Deform(Layer l){
      string k=l.Name;
      bool side=Pose==7,back=Pose==8, sleep=Pose==2;
      bool face=k=="head"||k=="lid"||k=="smile";
      bool main=k=="main"||k=="behind"||k=="hand"||sleep;
      bool top=face||k=="horn0"||k=="horn1"||k=="curl";
      bool foot=k=="foot0"||k=="foot1";
      bool arm=k=="arm0"||k=="arm1";
      bool hair=k=="dress"||k=="under"||k=="collarBacking";
      bool wing=k=="wing0"||k=="wing1";
      bool tail=k=="tail";
      bool leg=k=="leg"||k=="farleg";
      bool moveEye=(face||main)&&Pose<7&&Pose!=5&&k!="lid"&&k!="smile";
      double sg=k.EndsWith("0",StringComparison.Ordinal)||k=="farleg"?-1:1;
      double rot=0,addX=0,addY=0,spread=1,depth=0;
      if(foot){rot=sg*(.06*step+.09*hang);addY=-8-14*Math.Max(0,sg*step)-2*breathe;addX=sg*2*step;depth=step*sg*35;}
      if(leg){rot=-sg*(.74*step+.08*f.Speed);addX=sg*7*f.Speed;addY=-9-20*Math.Max(0,sg*step);depth=sg*38;}
      if(arm){rot=-sg*(.031+.125*joy+.205*hang+.029*breathe+.05*f.Speed)-step*.123;addY=-1;spread=1.018;}
      if(wing){rot=-sg*(.018*breathe+.045*Math.Sin(4*Time)+(.079+.058*Math.Sin(Time*23))*f.Speed+.116*hang);spread=1.045;depth=-15;}
      if(k=="curl"){rot=.8*curl;addY=2;}
      if(k=="horn0"||k=="horn1"){rot=-sg*(.011*breathe+.012*step);addY=1;spread=1.01;}
      if(k=="hand"){rot=.30*Math.Sin(13.8*Age);spread=1.025;}
      if(tail){rot=(sleep?-.23:-.36)*Math.Sin(Time*(sleep?1.52:3.52))-.18*f.Swing;addX=-4;depth=-28;}
      double cs=Math.Cos(rot),sn=Math.Sin(rot),cb=a.Bottom-a.Cy;
      double middle=(Pose==2?a.Mid:a.Cx);
      double bias=side?(Night?44:56):0;
      double dAngle=side?(Math.Abs(f.Heading)-1.57):0;
      double factor=Pose==2?.56:1;
      bool portrait=Pose<7&&(face||k=="main"||k=="behind"||k=="hand");
      double jawScale=Math.Min(1.05,Math.Max(.86,(a.Rx-a.Lx)/130.0));
      double fx=f.GazeX*6.4,fy=f.GazeY*5.4;
      double sway=-f.Swing*13+Math.Sin(Time*2.33)*3+Math.Sin(Time*4.5)*1.3;

      var verts=l.Grid;
      for(int n=0;n<verts.Length;n++){
        double px=l.X+verts[n].U,py=l.Y+verts[n].V;
        double x=px,y=py;
        if(moveEye){
          double dx=x-a.Lx,dy=y-a.Ly;
          if(x>a.Cx){dx=x-a.Rx;dy=y-a.Ry;}
          if(dx*dx+dy*dy<2300){
            double w=Smooth(1.24-(dx*dx/1380+dy*dy/1190));
            x+=fx*w;y+=fy*w;
          }
        }
        if(rot!=0||addX!=0||addY!=0){
          double x1=x-l.Ax,y1=y-l.Ay;
          x=l.Ax+addX+spread*(cs*x1-sn*y1);y=l.Ay+addY+spread*(sn*x1+cs*y1);
        }
        x-=a.Cx;y-=a.Cy;
        double originY=y;
        double hw=Pose==0&&top?1:main||face?Smooth((127-y)/126):0;
        if(portrait)RoundJaw(ref x,ref y,jawScale);
        if(sleep)hw*=Smooth((298-Math.Abs(x))/137);
        if(k=="under")hw=Smooth((130-y)/120)*.98;
        if(hair){
          double w=Smooth((Math.Abs(x)-109)/113);
          x+=sway*w*Smooth((y+97)/330);
          y+=w*3.3*Math.Sin(Time*2.65+px*.017);
        }
        if(side){
          double hairW=Smooth((x+22)/208)*Smooth((y+160)/216);
          x+=hairW*(10+5*breathe)*f.Speed;
          y+=hairW*(9*step+5*breathe);
          x*=1+.073*Math.Abs(dAngle);
        }
        if(back){
          double weight=Smooth((y-cb+128)/109);
          double dir=Math.Max(-1,Math.Min(1,x/19));
          if(x>67)weight*=Smooth((182-x)/115);
          y-=36*Math.Max(0,dir*step)*weight;
          x+=weight*dir*step*2;
          double t=Smooth((x-27)/130)*Smooth((y-cb+186)/99);
          y+=Math.Sin(Time*4.7)*13*t;
        }
        double z=depth;
        if(hw>0){
          // Convex face cap in head space. The temples recede around the centre on both axes.
          double hy=y+142, cap=Sat(1-(x*x/72600+hy*hy/88100));
          double hz=134*cap*(.78+.22*cap);
          double hx=x*yawCos+hz*yawSin;
          double tz=hz*yawCos-x*yawSin;
          double ty=hy*pitchCos+tz*pitchSin*(1-.29*Smooth((y+34)/105))-142;
          z+=hw*(tz*pitchCos-hy*pitchSin);
          double xx=rollCos*hx-rollSin*(ty+48)+turnX,yy=rollSin*hx+rollCos*(ty+48)-48+turnY;
          x+=hw*(xx-x);y+=hw*(yy-y);
        }
        if(hair&&Pose==0&&originY<42){
          double neck=Smooth((42-originY)/51)*Smooth((135-Math.Abs(x))/61);
          y-=neck*Math.Max(0,-pitchSin*68);
          if(k=="dress")x+=neck*turnX*.78;
        }
        double torso=Smooth((cb-originY)/Math.Max(20,cb));
        double q=1+z/3150;
        x*=q;y=(y+118*hw)*q-118*hw;
        x+=(f.Yaw*6+sway*.14)*torso*(1-hw);
        y-=(breathe*(sleep?4:7)+joy*5)*torso*factor;
        if(arm||foot||wing||hair)y+=Math.Min(1,Math.Max(-1,y/cb))*breathe*1.7;
        if(Pose==5&&y>0){double h=Smooth((180-Math.Abs(x))/140)*Smooth((209-y)/92);y+=h*Math.Sin(Time*7)*5;}
        double bodyWeight=Smooth((originY+22)/Math.Max(40,cb*.68));
        x=(x+a.Cx-middle+bias)*flip*(1+squash*(.10+.64*bodyWeight));
        y=y-cb+squash*(cb-y*(.12+.88*bodyWeight))-bounce;
        double pivot=f.State=="dizzy"?-.45*Height:hang>0?-.74*Height:-.14*Height;
        double xx1=x*unit,yy1=y*unit-pivot;
        verts[n].X=Center+xx1*bodyCos-yy1*bodySin;
        verts[n].Y=Foot+pivot+xx1*bodySin+yy1*bodyCos;
      }
    }
    public Bitmap Render(Flight flight,double size){
      f=flight;Size=size;Time=f.Time;Age=f.Age;Animate();
      int w=(int)Math.Ceiling(size*1.72),h=(int)Math.Ceiling(size*1.78);
      if(Canvas==null||Canvas.W!=w*2||Canvas.H!=h*2){Dispose();Canvas=new Surface(w,h);changing=false;fadeStart=-1;}
      Canvas.Clear();Center=Canvas.W*.5;Foot=Canvas.H*.5+Size;
      unit=Size*2/(Night?828:760);
      Height=(a.Bottom-a.Top)*unit;
      foreach(var layer in a.Pieces){
        double alpha=1;
        if(layer.Name=="lid")alpha=Math.Max(close,blink)*(1-joy);
        if(layer.Name=="smile")alpha=joy;
        if(alpha<.015)continue;
        Deform(layer);Canvas.Mesh(layer,unit,alpha);
      }
      var tile=Canvas.Finish(changing,fadeStart>=0&&fadeDuration>.001?Smooth((Time-fadeStart+.009)/fadeDuration):1);
      using(var g=Graphics.FromImage(tile)){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TranslateTransform((float)Center*.5f,(float)Foot*.5f);
        g.ScaleTransform((float)size/200f,(float)size/200f);
        Decorations(g);
      }
      return tile;
    }
  }
}