using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Ayan {
  class Glass : Form {
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    struct Blend {public byte Op,Flags,Alpha,Format;}
    [StructLayout(LayoutKind.Sequential)]
    struct Header {public int Size,W,H;public short Planes,Bits;public int Type,DataSize,X,Y,Used,Important;}
    [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dc,ref Point dest,ref Size size,IntPtr source,ref Point src,int key,ref Blend blend,int flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr ob);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr ob);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Header info,int use,out IntPtr bits,IntPtr file,int offset);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetWindowLong(IntPtr h,int index,int val);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int cx,int cy,uint flags);
    IntPtr mem,bm,original,bits;
    Bitmap image;
    bool acceptsFocus,pass;
    public bool Through{
      get{return pass;}
      set{pass=value;if(!IsHandleCreated)return;int ex=GetWindowLong(Handle,-20);
        SetWindowLong(Handle,-20,value?ex|32:ex&~32);SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,0x37);}
    }
    public Glass(bool focus=false){
      acceptsFocus=focus;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
      AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;TopMost=true;
      SetStyle(ControlStyles.Selectable,focus);
      BackColor=Color.Black;Size=new Size(2,2);
    }
    protected override bool ShowWithoutActivation{get{return !acceptsFocus;}}
    protected override CreateParams CreateParams{get{
      var p=base.CreateParams;p.ExStyle|=0x80000|0x80|(acceptsFocus?0:0x8000000)|(pass?32:0);return p;
    }}
    protected override void WndProc(ref Message m){
      if(m.Msg==0x21&&!acceptsFocus){m.Result=(IntPtr)3;return;}
      if(m.Msg==0x84&&pass){m.Result=(IntPtr)(-1);return;}
      base.WndProc(ref m);
    }
    protected override void OnPaintBackground(PaintEventArgs e){}
    void Release(){
      if(image!=null){image.Dispose();image=null;}
      if(mem!=IntPtr.Zero){SelectObject(mem,original);DeleteObject(bm);DeleteDC(mem);mem=IntPtr.Zero;}
    }
    protected override void Dispose(bool disposing){if(disposing)Release();base.Dispose(disposing);}
    protected Graphics Start(int w,int h){
      if(image==null||image.Width!=w||image.Height!=h){
        Release();mem=CreateCompatibleDC(IntPtr.Zero);
        var info=new Header{Size=40,W=w,H=-h,Planes=1,Bits=32};
        bm=CreateDIBSection(mem,ref info,0,out bits,IntPtr.Zero,0);
        if(bm==IntPtr.Zero)throw new Win32Exception();
        original=SelectObject(mem,bm);
        image=new Bitmap(w,h,w*4,PixelFormat.Format32bppPArgb,bits);
      }
      var g=Graphics.FromImage(image);g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;
      g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;return g;
    }
    public Bitmap CopyFrame(){return (Bitmap)image.Clone();}
    protected void Ahead(){SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);}
    protected void Present(int x,int y,byte alpha=255){
      var pt=new Point(x,y);var size=image.Size;var origin=Point.Empty;var blend=new Blend{Alpha=alpha,Format=1};
      if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref pt,ref size,mem,ref origin,0,ref blend,2))throw new Win32Exception();
    }
    public static GraphicsPath Round(float x,float y,float w,float h,float r){
      var p=new GraphicsPath();float d=2*r;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
      p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    internal static void Label(Graphics g,string text,float x,float y,float size,Color c,FontStyle style=FontStyle.Regular,bool center=true){
      using(var font=new Font("Microsoft YaHei UI",size,style,GraphicsUnit.Pixel))
      using(var brush=new SolidBrush(c))
      using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
        g.DrawString(text,font,brush,x,y,fmt);
    }
    internal static void BlueBox(Graphics g,RectangleF r){
      using(var fill=new SolidBrush(Color.FromArgb(20,49,98,243)))
      using(var pen=new Pen(Color.FromArgb(44,98,239),2)){
        g.FillRectangle(fill,r);g.DrawRectangle(pen,r.X,r.Y,r.Width,r.Height);
        g.FillRectangle(Brushes.White,r.Right-5,r.Bottom-5,10,10);g.FillRectangle(pen.Brush,r.Right-4,r.Bottom-4,8,8);
      }
    }
  }
  sealed class Border : Glass {
    RectangleF prev;
    public Border(){Through=true;}
    public void Draw(RectangleF r,double alpha){
      if(alpha<=0){if(Visible)Hide();return;}
      if(!Visible||prev!=r){
        using(var g=Start((int)Math.Ceiling(r.Width)+14,(int)Math.Ceiling(r.Height)+14))BlueBox(g,new RectangleF(6,6,r.Width,r.Height));
        prev=r;
      }
      if(!Visible)Show();
      Present((int)r.X-6,(int)r.Y-6,(byte)(255*alpha));
    }
  }
  sealed class Selector : Glass {
    Rectangle area;
    Point down;
    bool drawing;
    public RectangleF Choice;
    Timer expiry=new Timer{Interval=18000};
    public Selector(Rectangle bounds):base(true){
      area=bounds;Bounds=bounds;Cursor=Cursors.Cross;KeyPreview=true;
      Text="画框逗阿砚";
      expiry.Tick+=delegate{DialogResult=DialogResult.Cancel;};
    }
    protected override void OnShown(EventArgs e){base.OnShown(e);PaintBox();Activate();expiry.Start();}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape)DialogResult=DialogResult.Cancel;base.OnKeyDown(e);}
    protected override void OnDeactivate(EventArgs e){base.OnDeactivate(e);if(Visible&&DialogResult==DialogResult.None)DialogResult=DialogResult.Cancel;}
    protected override void Dispose(bool disposing){if(disposing)expiry.Dispose();base.Dispose(disposing);}
    void PaintBox(){
      using(var g=Start(area.Width,area.Height)){
        g.Clear(Color.FromArgb(20,40,32,81));
        if(drawing){g.TranslateTransform(-area.X,-area.Y);BlueBox(g,Choice);g.ResetTransform();}
        else{
          float mid=area.Width/2;
          using(var b=new SolidBrush(Color.FromArgb(236,49,36,82)))using(var p=Round(mid-221,20,442,46,23))g.FillPath(b,p);
          Label(g,"拖出蓝框让我追一圈，或点一下让我扑过去     Esc 取消",mid,43,15,Color.White);
        }
      }Present(area.X,area.Y);
    }
    void Pick(Point p){
      p.X=Math.Max(0,Math.Min(area.Width-1,p.X));p.Y=Math.Max(0,Math.Min(area.Height-1,p.Y));
      Choice=new RectangleF(Math.Min(down.X,p.X)+area.X,Math.Min(down.Y,p.Y)+area.Y,Math.Abs(down.X-p.X),Math.Abs(down.Y-p.Y));
    }
    protected override void OnMouseDown(MouseEventArgs e){
      if(e.Button!=MouseButtons.Left){DialogResult=DialogResult.Cancel;return;}
      Capture=true;drawing=true;down=e.Location;Pick(down);PaintBox();
    }
    protected override void OnMouseMove(MouseEventArgs e){if(drawing){Pick(e.Location);PaintBox();}}
    protected override void OnMouseUp(MouseEventArgs e){if(drawing){Pick(e.Location);Capture=false;DialogResult=DialogResult.OK;}}
  }
}