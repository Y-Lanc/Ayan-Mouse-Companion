using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace Ayan {
  // One transient press. Once a drag crosses the threshold, returning to the
  // original pixel must not transform it back into a click.
  sealed class Tap {
    public bool Pressed;
    Point origin;
    double down,notBefore;
    bool moved;
    public void Cancel(){Pressed=false;moved=false;origin=Point.Empty;}
    public void Begin(Point pos,double now){
      Cancel();origin=pos;down=now;Pressed=true;moved=now<notBefore;
    }
    public void Travel(Point pos,int tolerance){
      if(!Pressed)return;
      if(Math.Abs(pos.X-origin.X)>=tolerance||Math.Abs(pos.Y-origin.Y)>=tolerance)moved=true;
    }
    public bool Release(Point pos,double now,int tolerance){
      if(!Pressed)return false;
      Travel(pos,tolerance);
      bool hit=!moved && now>=down && now-down<=.50 && now>=notBefore;
      Cancel();if(hit)notBefore=now+1.12;
      return hit;
    }
  }
  sealed partial class Companion {
    // Only the mouse usage. RIDEV_INPUTSINK keeps normal input routing intact.
    [StructLayout(LayoutKind.Sequential)]
    struct Device {public ushort page,usage;public uint flags;public IntPtr target;}
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool RegisterRawInputDevices(ref Device d,uint count,uint bytes);
    [DllImport("user32.dll")]
    static extern uint GetRawInputData(IntPtr h,uint cmd,IntPtr buffer,ref uint size,uint headerSize);
    [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    readonly Tap tap=new Tap();
    public bool LeapOnClick=true;
    internal bool MouseRegistered;
    IntPtr raw;
    bool pollPressed;
    double blockUntil;
    void UpdateMouse(){
      bool listen=LeapOnClick&&F.Follow&&!hidden&&!Through&&IsHandleCreated;
      tap.Cancel();pollPressed=false;
      if(listen==MouseRegistered)return;
      var dev=new Device{page=1,usage=2,flags=listen?0x100u:1u,target=listen?Handle:IntPtr.Zero};
      if(listen&&raw==IntPtr.Zero)raw=Marshal.AllocHGlobal(64);
      if(RegisterRawInputDevices(ref dev,1,(uint)Marshal.SizeOf(typeof(Device))))MouseRegistered=listen;
    }
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);if(F!=null)UpdateMouse();}
    protected override void OnHandleDestroyed(EventArgs e){
      if(MouseRegistered){
        var dev=new Device{page=1,usage=2,flags=1};
        RegisterRawInputDevices(ref dev,1,(uint)Marshal.SizeOf(typeof(Device)));MouseRegistered=false;
      }
      if(raw!=IntPtr.Zero){Marshal.FreeHGlobal(raw);raw=IntPtr.Zero;}
      base.OnHandleDestroyed(e);
    }
    bool Watching {get{return LeapOnClick&&!Through&&F.Follow&&!hidden&&!held&&!dialog&&!F.Dragging&&F.State!="box"&&F.State!="pounce";}}
    internal void Button(int bits,Point pt,double time,bool own){
      if(own||!Watching||time<blockUntil||(bits&0x3fc)!=0){tap.Cancel();return;}
      int threshold=Math.Max(4,SystemInformation.DragSize.Width);
      if((bits&1)!=0)tap.Begin(pt,time);
      if((bits&2)==0){tap.Travel(pt,threshold);return;}
      if(!tap.Release(pt,time,threshold))return;
      desk=Screen.FromPoint(pt).WorkingArea;
      until=0;
      F.ClickPounce(pt.X,pt.Y,desk);
      tick.Interval=20;
    }
    void Receive(int flags){
      if(flags==0&&!tap.Pressed)return;
      var pos=Cursor.Position;
      bool own=(flags&3)!=0&&WindowFromPoint(pos)==Handle;
      Button(flags,pos,wall.Elapsed.TotalSeconds,own);
    }
    void CheckMouse(){
      if(!Watching){tap.Cancel();return;}
      if(tap.Pressed)tap.Travel(Cursor.Position,Math.Max(4,SystemInformation.DragSize.Width));
      if(MouseRegistered||testing)return;
      bool down=(GetAsyncKeyState(1)&0x8000)!=0;
      if(down!=pollPressed){pollPressed=down;Receive(down?1:2);}
    }
    protected override void WndProc(ref Message m){
      if(m.Msg==0xff&&MouseRegistered&&raw!=IntPtr.Zero){
        uint n=64,header=(uint)(8+2*IntPtr.Size);
        uint len=GetRawInputData(m.LParam,0x10000003,raw,ref n,header);
        if(len>=header+8&&len<=64&&Marshal.ReadInt32(raw)==0){
          int bits=(ushort)Marshal.ReadInt16(raw,(int)header+4);
          if(bits!=0||tap.Pressed)Receive(bits);
        }
      }
      base.WndProc(ref m);
    }
  }
}