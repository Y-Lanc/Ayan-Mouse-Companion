using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Ayan.Baking {
  internal sealed class Pose{
    public bool OC; public double Blush,Joy,Mouth,Shy;
  }
  internal partial class Art{
    Atlas sheet;
    void Texture(DrawingGroup g){if(g!=null)d.DrawDrawing(g);}
    BinaryWriter w;
    int id;
    void Pair(Point a){w.Write(a.X);w.Write(a.Y);}
    void Layer(string key, DrawingGroup g,Point pivot=new Point()){
      if(g==null||g.Bounds.IsEmpty)return;
      Layer(key,delegate{Texture(g);},pivot);
    }
    void Layer(string key,Action draw,Point pivot=new Point()){
      var v=new DrawingVisual();
      using(var dc=v.RenderOpen()){d=dc;draw();}
      Rect b=v.ContentBounds;
      if(b.IsEmpty || b.Width<=1 || b.Height<=1)return;
      int x=(int)Math.Floor(b.X)-4,y=(int)Math.Floor(b.Y)-4;
      int width=((int)Math.Ceiling(b.Right)-x+7)&~3, height=((int)Math.Ceiling(b.Bottom)-y+7)&~3;
      v.Transform=new TranslateTransform(-x,-y);
      var rt=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);rt.Render(v);
      var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(rt));
      byte[] blob;
      using(var s=new MemoryStream()){enc.Save(s);blob=s.ToArray();}
      w.Write(key);w.Write(x);w.Write(y);Pair(pivot);w.Write(blob.Length);w.Write(blob);
      File.WriteAllBytes("work/plates/"+id+"-"+key+".png",blob);
      Console.WriteLine("  {0}: {1} {2} {3} {4}",key,x,y,width,height);
    }
    void Make(int outfit,int pose){
      id=10*outfit+pose;p=new Pose{OC=outfit==1};
      sheet=Atlas.Variant(p.OC,pose>6?0:pose);var a=sheet;
      var art=pose==7?a.Side:pose==8?a.Rear:a.Full;
      Rect box=art.Bounds;
      Console.WriteLine("Pose "+id+" / "+box);
      w.Write(id);
      w.Write(pose>=7?box.X+box.Width*.5:a.X);
      w.Write(pose>=7?box.Bottom-(outfit==0?359:439):a.Y);
      w.Write(pose>=7?box.Bottom:a.Bottom);
      w.Write(box.X+box.Width*.5);
      w.Write(box.Y);Pair(a.LeftEye);Pair(a.RightEye);Pair(a.Mouth);
      if(pose==0){
        Layer("tail",a.Tail,a.RootTail);
        Layer("under",delegate{X(a.X,a.Y);PaintInterior();Pop();Texture(a.Nape);});
        for(int i=0;i<2;i++)Layer("wing"+i,a.Wing[i],new Point(a.X+(i*2-1)*111,a.Y+64));
        for(int i=0;i<2;i++)Layer("foot"+i,a.Foot[i],a.Hip[i]);
        if(outfit==0){
          // The head moves off the collar. Keep the original jawline on the face only.
          var dress=(GeometryDrawing)a.DressHair.Children[0];
          var cut=Art.G("M208 431 H422 L410 468 Q376 487 332 488 V481 H296 V488 Q257 488 216 468Z");
          var contour=Geometry.Combine(dress.Geometry,cut,GeometryCombineMode.Exclude,null);
          // Continue the shaded hair behind the two cheeks when looking up.
          Layer("collarBacking",delegate{
            P("M212 445 Q314 420 417 445 L394 486 Q321 510 237 486Z","=A280CA/9778BF/B497D4/9571B9/AF8AD3");
          });
          Layer("dress",delegate{d.DrawGeometry(dress.Brush,null,contour);});
        }else Layer("dress",a.DressHair);
        for(int i=0;i<2;i++)Layer("arm"+i,a.Arm[i],a.Shoulder[i]);
        for(int i=0;i<2;i++)Layer("horn"+i,a.EarTip[i],a.Ear[i]);
        Layer("curl",a.Quiff,a.Top);
        Layer("head",delegate{
          Texture(a.Head);
          if(outfit==0)S("M215 459 Q261 483 313 485 Q367 483 410 457","BD953D59",1.92);
        });
      }else if(pose==2 || pose==4){
        Layer("tail",a.Tail,a.RootTail);Layer("behind",a.Under);
        Layer("main",a.Torso);Layer("hand",a.Hand,a.Wrist);
      }else if(pose==7){
        string mask=outfit==0?"M759 736 Q792 741 833 730 L838 770 L853 857 H722 L727 756 L758 757Z":"M756 744 Q795 751 825 737 L833 801 L845 899 H705 L712 765 L756 769Z";
        var raw=(GeometryDrawing)art.Children[0];Geometry m=Art.G(mask);
        var leg=new DrawingGroup();using(var g=leg.Open())g.DrawGeometry(raw.Brush,null,Geometry.Combine(raw.Geometry,m,GeometryCombineMode.Intersect,null));leg.Freeze();
        var side=new DrawingGroup();using(var g=side.Open())g.DrawGeometry(raw.Brush,null,Geometry.Combine(raw.Geometry,m,GeometryCombineMode.Exclude,null));side.Freeze();
        Point hip=new Point(outfit==0?788:785,outfit==0?733:750);
        Layer("farleg",leg,hip);Layer("leg",leg,hip);Layer("main",side);
      }else Layer("main",art);
      if(pose!=5&&pose<7){
        for(int exp=0;exp<2;exp++){
          p.Joy=exp;p.Blush=.82*exp;p.Mouth=.66*exp;
          Layer(exp==0?"lid":"smile",delegate{PortraitFace();});
        }
      }
      w.Write("");
    }
    [STAThread] static void Main(){
      var a=new Art();
      using(var bw=new BinaryWriter(File.Create("work/art.bin"))){
        a.w=bw;bw.Write(18);
        for(int k=0;k<2;k++)for(int j=0;j<=8;j++)a.Make(k,j);
      }
    }
  }
}
