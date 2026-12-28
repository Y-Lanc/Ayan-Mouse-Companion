using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Ayan {
  // Pre-multiplied BGRA throughout, including resampling of translucent edges.
  struct Vertex { public double X,Y,U,V; }
  sealed class Layer {
    public string Name;
    public int X,Y,W,H,Nx,Ny;
    public double Ax,Ay;
    public int[][] Mips=new int[3][];
    public Vertex[] Grid;
    public bool[] Inside;
    public Layer(BinaryReader r,string key) {
      Name=key;X=r.ReadInt32();Y=r.ReadInt32();Ax=r.ReadDouble();Ay=r.ReadDouble();
      using(var s=new MemoryStream(r.ReadBytes(r.ReadInt32())))
      using(var b=new Bitmap(s)){
        W=b.Width;H=b.Height;
        var d=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
        var p=Mips[0]=new int[W*H];Marshal.Copy(d.Scan0,p,0,p.Length);b.UnlockBits(d);
        if(key=="farleg") for(int j=0;j<p.Length;j++)p[j]=(int)((uint)p[j]&0xff000000)|((p[j]&0xfefefe)>>1)+((p[j]&0xfcfcfc)>>2)+((p[j]&0xf8f8f8)>>3);
      }
      for(int i=1;i<=2;i++){
        int w=W>>i,h=H>>i;
        Mips[i]=new int[w*h];Surface.Halve(Mips[i-1],w*2,Mips[i],w,h);
      }
      int step=(key=="head"||key=="main"||key=="lid"||key=="smile")?12:19;
      Nx=(W+step-1)/step;Ny=(H+step-1)/step;
      Grid=new Vertex[(Nx+1)*(Ny+1)];Inside=new bool[Grid.Length];
      for(int y=0;y<=Ny;y++) for(int x=0;x<=Nx;x++) {
        int n=y*(Nx+1)+x;
        double u=x*(W-1.0)/Nx,v=y*(H-1.0)/Ny;
        Grid[n].U=u;Grid[n].V=v;
        for(int j=Math.Max(0,(int)v-4);!Inside[n]&&j<Math.Min(H,v+step+5);j++)
        for(int k=Math.Max(0,(int)u-4);k<Math.Min(W,u+step+5);k++)if(Mips[0][j*W+k]!=0){Inside[n]=true;break;}
      }
    }
  }
  sealed class Picture {
    public int Id;
    public double Cx,Cy,Bottom,Mid,Top,Lx,Ly,Rx,Ry,Mx,My;
    public List<Layer> Pieces=new List<Layer>();
    public Picture(BinaryReader r) {
      Id=r.ReadInt32();Cx=r.ReadDouble();Cy=r.ReadDouble();Bottom=r.ReadDouble();Mid=r.ReadDouble();Top=r.ReadDouble();
      Lx=r.ReadDouble();Ly=r.ReadDouble();Rx=r.ReadDouble();Ry=r.ReadDouble();Mx=r.ReadDouble();My=r.ReadDouble();
      string key;while((key=r.ReadString())!="")Pieces.Add(new Layer(r,key));
    }
    static readonly Picture[] Pages=new Picture[20];
    static readonly long[] Position=new long[20];
    static Picture(){
      using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("dragon"))
      using(var r=new BinaryReader(s)){
        int n=r.ReadInt32();
        for(int i=0;i<n;i++){
          long j=s.Position;Position[r.ReadInt32()]=j;
          s.Position+=11*8;while(r.ReadString()!=""){s.Position+=24;int length=r.ReadInt32();s.Position+=length;}
        }
      }
    }
    public static Picture Get(int i){
      if(Pages[i]==null){
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("dragon"))
        using(var r=new BinaryReader(s)){
          s.Position=Position[i];Pages[i]=new Picture(r);
        }
      }
      return Pages[i];
    }
  }
  // Orthographic viewport with per-bone perspective, texture filtering and top-left edge coverage.
  sealed class Surface : IDisposable {
    public int W,H;public int[] Pixels;
    public Bitmap Tile;
    int[] back,prev;
    public Surface(int w,int h) {
      W=w*2;H=h*2;Pixels=new int[W*H];back=new int[w*h];Tile=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
    }
    public void Dispose(){Tile.Dispose();}
    public void Clear(){Array.Clear(Pixels,0,Pixels.Length);}
    public static void Halve(int[] src,int stride,int[] dst,int w,int h){
      const uint mask=0x00ff00ffu,mask2=0x03fc03fcu;
      for(int y=0,k=0;y<h;y++){
        int o=2*y*stride;
        for(int x=0;x<w;x++,o+=2,k++){
          uint a=(uint)src[o],b=(uint)src[o+1],c=(uint)src[o+stride],d=(uint)src[o+stride+1];
          if((a|b|c|d)==0){dst[k]=0;continue;}
          uint rb=(a&mask)+(b&mask)+(c&mask)+(d&mask)+0x20002;
          uint ag=((a>>8)&mask)+((b>>8)&mask)+((c>>8)&mask)+((d>>8)&mask)+0x20002;
          dst[k]=(int)(((rb&mask2)>>2)|((ag&mask2)<<6));
        }
      }
    }
    public Bitmap Finish(bool changed,double fraction){
      if(changed){if(prev==null)prev=new int[back.Length];Array.Copy(back,prev,prev.Length);}
      Halve(Pixels,W,back,W/2,H/2);
      if(prev!=null&&fraction<1){
        uint k=(uint)Math.Max(0,Math.Min(256,fraction*256));
        for(int j=0;j<back.Length;j++)back[j]=(int)Mix((uint)prev[j],(uint)back[j],k);
      }
      var data=Tile.LockBits(new Rectangle(0,0,W/2,H/2),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
      Marshal.Copy(back,0,data.Scan0,back.Length);Tile.UnlockBits(data);return Tile;
    }
    static uint Mix(uint a,uint b,uint t) {
      const uint m=0x00ff00ff;
      return (((a&m)*(256-t)+(b&m)*t)>>8&m)|((((a>>8)&m)*(256-t)+((b>>8)&m)*t)&0xff00ff00);
    }
    int[] tex; int tw,th;double inv;uint opacity;
    public void Mesh(Layer part,double scale,double alpha){
      int l=scale<.35?2:scale<.73?1:0;
      tex=part.Mips[l];tw=part.W>>l;th=part.H>>l;inv=1.0/(1<<l);
      opacity=(uint)Math.Min(256,Math.Max(0,alpha*256+.5));
      int n=part.Nx+1;
      var v=part.Grid;
      for(int y=0;y<part.Ny;y++)for(int x=0;x<part.Nx;x++){
        int i=y*n+x;
        if(!part.Inside[i])continue;
        Triangle(v[i],v[i+1],v[i+n]);Triangle(v[i+n],v[i+1],v[i+n+1]);
      }
    }
    void Triangle(Vertex a,Vertex b,Vertex c){
      if(a.Y>b.Y){var t=a;a=b;b=t;}if(b.Y>c.Y){var t=b;b=c;c=t;}if(a.Y>b.Y){var t=a;a=b;b=t;}
      double dy=c.Y-a.Y;
      int ys=Math.Max(0,(int)Math.Ceiling(a.Y)),ye=Math.Min(H,(int)Math.Ceiling(c.Y));
      if(ys>=ye || dy<1e-6)return;
      double slope=(c.X-a.X)/dy, run=b.X-a.X-slope*(b.Y-a.Y);
      if(Math.Abs(run)<.0001)return;
      double du=(b.U-a.U-(c.U-a.U)*(b.Y-a.Y)/dy)/run*inv;
      double dv=(b.V-a.V-(c.V-a.V)*(b.Y-a.Y)/dy)/run*inv;
      double tu=(c.U-a.U)*inv/dy,tv=(c.V-a.V)*inv/dy;
      double ab=(b.X-a.X)/Math.Max(.000001,b.Y-a.Y),bc=(c.X-b.X)/Math.Max(.000001,c.Y-b.Y);
      for(int y=ys;y<ye;y++){
        double z=y-a.Y;
        double x1=a.X+slope*z,x2=y<b.Y?a.X+ab*z:b.X+bc*(y-b.Y);
        int xs=Math.Max(0,(int)Math.Ceiling(Math.Min(x1,x2))),xe=Math.Min(W,(int)Math.Ceiling(Math.Max(x1,x2)));
        double u=(a.U+.5)*inv-.5+tu*z+du*(xs-x1),v=(a.V+.5)*inv-.5+tv*z+dv*(xs-x1);
        for(int i=y*W+xs,e=y*W+xe;i<e;i++,u+=du,v+=dv){
          int xx=(int)u,yy=(int)v;
          if(u<0||v<0||xx>=tw-1||yy>=th-1)continue;
          int j=yy*tw+xx;
          uint t=(uint)((u-xx)*256),s=(uint)((v-yy)*256);
          uint f=Mix(Mix((uint)tex[j],(uint)tex[j+1],t),Mix((uint)tex[j+tw],(uint)tex[j+tw+1],t),s);
          if(opacity<256)f=Mix(0,f,opacity);
          uint alpha=f>>24;
          if(alpha==255)Pixels[i]=(int)f;
          else if(alpha!=0)Pixels[i]=(int)(f+Mix((uint)Pixels[i],0,alpha));
        }
      }
    }
  }
}