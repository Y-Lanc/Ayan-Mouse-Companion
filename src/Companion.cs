using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.ComponentModel;
[assembly: AssemblyTitle("阿砚随行 · Live 2.5D")]
[assembly: AssemblyProduct("阿砚随行")]
[assembly: AssemblyFileVersion("1.0.1.0")]
[assembly: AssemblyVersion("1.0.1.0")]

namespace Ayan {
  sealed partial class Companion : Glass {
    public readonly Dragon Rig=new Dragon();
    public readonly Flight F=new Flight();
    Border frame=new Border();
    NotifyIcon tray;
    public float Zoom=1;
    public int LogicalSize=152;
    Timer tick=new Timer();
    Stopwatch wall=Stopwatch.StartNew();
    double last,dialogAt=-1;
    bool dialog,held,sleeping,doubleHit,hidden,testing;
    Point press;
    string config=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"随行设置.ini");
    string bubble;
    double until;
    Rectangle desk;
    public Companion(bool test=false) {
      testing=test; Text="阿砚随行 · 圆脸版";
      SetStyle(ControlStyles.StandardDoubleClick|ControlStyles.StandardClick,true);
      using(var g=Graphics.FromHwnd(IntPtr.Zero))Zoom=Math.Min(2.5f,Math.Max(1,g.DpiX/96f));
      desk=Screen.FromPoint(Cursor.Position).WorkingArea;
      F.X=desk.Right-177*Zoom;F.Y=desk.Bottom-117*Zoom;
      if(!testing)Read();
      F.Size=LogicalSize*Zoom;
      F.Act("wave");
      tick.Interval=21;tick.Tick+=Tick;
      if(!testing){
        tray=new NotifyIcon{Text="阿砚随行 · 圆脸版   右键菜单，双击找回",Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)};
        tray.MouseUp+=delegate(object sender,MouseEventArgs e){
          if(e.Button==MouseButtons.Right)OpenMenu(Cursor.Position);
        };
        tray.MouseDoubleClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)Recall();};
        tray.Visible=true;
      }
    }
    void Read(){
      try{
        if(!File.Exists(config))return;
        string[] a=File.ReadAllLines(config);
        if(a.Length<6)return;
        int x,y,h;
        if(int.TryParse(a[0],out h))LogicalSize=Math.Max(80,Math.Min(320,h));
        Rig.Night=a[1]=="1";F.Follow=a[2]!="0";F.AutoSleep=a[3]!="0";LeapOnClick=a.Length<7||a[6]!="0";
        if(!F.Follow&&int.TryParse(a[4],out x)&&int.TryParse(a[5],out y)){
          desk=Screen.FromPoint(new Point(x,y)).WorkingArea;
          F.X=Math.Max(desk.X,Math.Min(desk.Right,x));F.Y=Math.Max(desk.Y,Math.Min(desk.Bottom,y));
        }
      }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void Save(){
      if(testing)return;
      try{
        File.WriteAllLines(config,new[]{LogicalSize.ToString(),Rig.Night?"1":"0",F.Follow?"1":"0",F.AutoSleep?"1":"0",((int)F.X).ToString(),((int)F.Y).ToString(),LeapOnClick?"1":"0"});
      }catch(UnauthorizedAccessException){}catch(IOException){}
    }
    public void Recall(){
      if(dialog)return;
      Through=false;F.Quiet=false;hidden=held=false;blockUntil=wall.Elapsed.TotalSeconds+.5;UpdateMouse();
      Point p=Cursor.Position;desk=Screen.FromPoint(p).WorkingArea;
      F.X=p.X+(p.X>desk.Left+desk.Width/2?-1:1)*F.Size*.83;F.Y=p.Y;F.Act("wave");
      if(!Visible)Show();
      Say("我在。");last=wall.Elapsed.TotalSeconds;tick.Start();
      F.Tick(.01,p.X,p.Y,desk);PaintPet();
    }
    protected override void OnShown(EventArgs e){
      base.OnShown(e);UpdateMouse();if(testing)return;
      var p=Cursor.Position;F.Tick(.016,p.X,p.Y,desk);
      Say("右键找我玩。");PaintPet();last=wall.Elapsed.TotalSeconds;tick.Start();
    }
    void Say(string line){bubble=line;until=F.Time+2.45;}
    public void PaintPet(){
      int size=(int)Math.Round(F.Size);
      var sprite=Rig.Render(F,size);
      int w=Math.Max(sprite.Width,(int)(Math.Min(Zoom,size/135f)*206)),h=sprite.Height;
      int drop=(int)Math.Round(F.Lift);
      int x=(int)Math.Round(F.X)-w/2,y=(int)Math.Round(F.Y)-h/2-drop;
      int extra=Math.Max(0,(int)(size*.56+drop+4)-h/2);
      using(var g=Start(w,h+extra)){
        float strength=(float)Math.Max(.18,1-.78*drop/Math.Max(1,size*.34));
        Dragon.Shadow(g,w*.5f,h/2+drop+size*.50f,size*(Rig.Pose==2?1.2f:1f),strength);
        g.DrawImageUnscaled(sprite,(w-sprite.Width)/2,0);
        if(until>F.Time&&bubble!=null&&!Through){
          float u=Math.Min(Zoom,size/135f);
          float cy=Math.Max(17*u,h/2-size*.62f);
          if(y+cy-14*u<desk.Top)cy=h/2+size*.69f;
          float len=(bubble.Length*13+29)*u;
          float left=Math.Max(3,Math.Min(w-len-3,(w-len)*.5f));
          left=Math.Max(desk.Left-x+2,Math.Min(desk.Right-x-len-2,left));
          double opacity=Dragon.Smooth((until-F.Time)*4);
          using(var path=Round(left,cy-14*u,len,28*u,14*u))
          using(var b=new SolidBrush(Color.FromArgb((int)(244*opacity),255,253,255)))
          using(var pen=new Pen(Color.FromArgb((int)(170*opacity),164,139,200),u)){
            g.FillPath(b,path);g.DrawPath(pen,path);
          }
          Label(g,bubble,left+len*.5f,cy,13*u,Color.FromArgb((int)(255*opacity),63,41,91));
        }
      }
      Present(x,y);
    }
    public void Advance(double dt,Point mouse,Rectangle area){
      if(held&&!F.Dragging&&(Math.Abs(mouse.X-press.X)+Math.Abs(mouse.Y-press.Y)>6*Zoom)){
        F.BeginDrag(press.X,press.Y);until=0;
      }
      F.Quiet=Through||tap.Pressed;
      if(!held||F.Dragging)F.Tick(dt,mouse.X,mouse.Y,area);
      bool rising=!frame.Visible&&F.BoxAlpha>0;
      frame.Draw(F.Box,F.BoxAlpha);
      if(rising)Ahead();
      PaintPet();
    }
    void Tick(object sender,EventArgs e){
      double time=wall.Elapsed.TotalSeconds,dt=time-last;last=time;
      if(dialog)return;
      if(!testing&&Program.Wake!=null&&Program.Wake.WaitOne(0)){Recall();return;}
      if(hidden)return;
      CheckMouse();
      Point m=Cursor.Position;
      if((F.Follow||F.Dragging)&&F.State!="box"&&F.State!="pounce")desk=Screen.FromPoint(m).WorkingArea;
      else desk=Screen.FromPoint(new Point((int)F.X,(int)F.Y)).WorkingArea;
      if(held&&!Capture&&(Control.MouseButtons&MouseButtons.Left)==0){held=false;F.EndDrag();Capture=false;}
      Advance(dt,m,desk);
      tick.Interval=(!MouseRegistered&&Watching)?14:F.State=="sleep"?65:F.State=="idle"?32:21;
    }
    public void OpenMenu(Point p){
      if(dialog||IsDisposed||wall.Elapsed.TotalSeconds-dialogAt<.2)return;
      dialog=true;tap.Cancel();until=0;held=false;Capture=false;F.EndDrag();
      string action="";
      try{using(var pad=new Palette(this,p))if(pad.ShowDialog()==DialogResult.OK)action=pad.Choice;}
      finally{dialog=false;dialogAt=last=wall.Elapsed.TotalSeconds;tap.Cancel();blockUntil=last+.14;}
      F.ResumePointer(Cursor.Position.X,Cursor.Position.Y);
      if(action!="")Command(action);
    }
    public void Command(string cmd){
      if(cmd=="exit"){Close();return;}
      if(cmd=="close")return;
      if(cmd=="hide"){
        hidden=true;UpdateMouse();tick.Interval=220;Hide();frame.Hide();F.Act("idle");return;
      }
      if(hidden){hidden=false;Show();tick.Start();}
      until=0;
      switch(cmd){
        case "follow":case "stay":F.Follow=cmd=="follow";F.Act("idle");break;
        case "pass":Through=!Through;F.Quiet=Through;break;
        case "jumpclick":LeapOnClick=!LeapOnClick;break;
        case "auto":F.AutoSleep=!F.AutoSleep;if(!F.AutoSleep&&F.State=="sleep")F.Act("idle");break;
        case "plus":case "minus":
          LogicalSize=Math.Max(80,Math.Min(320,LogicalSize+(cmd=="plus"?16:-16)));
          F.Size=LogicalSize*Zoom;break;
        case "sleep":F.ResumePointer(Cursor.Position.X,Cursor.Position.Y);F.Act("sleep");break;
        case "night":Rig.Night=!Rig.Night;F.Act("wave");break;
        case "box":
          dialog=true;F.Act("idle");frame.Hide();
          desk=Screen.FromPoint(Cursor.Position).WorkingArea;
          try{using(var pick=new Selector(desk))if(pick.ShowDialog()==DialogResult.OK)F.PlayBox(pick.Choice);}
          finally{dialog=false;last=wall.Elapsed.TotalSeconds;blockUntil=last+.16;}
          break;
        case "heart":F.Act("heart");Say("这一颗给你。");break;
        case "ink":F.Act("ink");Say("墨磨好啦。");break;
        default:F.Act(cmd);break;
      }
      UpdateMouse();Save();PaintPet();
    }
    protected override void OnMouseDown(MouseEventArgs e){
      base.OnMouseDown(e);
      if(dialog||Through||e.Button!=MouseButtons.Left)return;
      tap.Cancel();press=PointToScreen(e.Location);held=true;Capture=true;doubleHit=e.Clicks>=2;
      sleeping=F.State=="sleep";until=0;
    }
    protected override void OnMouseUp(MouseEventArgs e){
      base.OnMouseUp(e);if(dialog||Through)return;
      if(e.Button==MouseButtons.Right){var pt=PointToScreen(e.Location);BeginInvoke(new Action(delegate{OpenMenu(pt);}));return;}
      if(e.Button!=MouseButtons.Left||!held)return;
      held=false;Capture=false;blockUntil=wall.Elapsed.TotalSeconds+.10;tap.Cancel();
      if(F.Dragging){F.EndDrag();Save();return;}
      if(doubleHit){Command("heart");return;}
      if(sleeping){F.Act("wave");Say("嗯？我醒啦。");}
      else if(press.Y<F.Y-F.Lift+F.Size*.14)F.Act("happy");
      else F.Pounce(press.X,press.Y);
    }
    protected override void OnMouseWheel(MouseEventArgs e){if(!Through&&!dialog)Command(e.Delta>0?"plus":"minus");}
    protected override void OnFormClosing(FormClosingEventArgs e){
      tick.Stop();Save();if(tray!=null)tray.Visible=false;
      base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing){
      if(disposing){
        tick.Dispose();frame.Dispose();Rig.Dispose();
        if(tray!=null){tray.Icon.Dispose();tray.Dispose();tray=null;}
      }
      base.Dispose(disposing);
    }
  }
  static class Program {
    public static System.Threading.EventWaitHandle Wake;
    [STAThread] static void Main(){
      bool first;
      using(Wake=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\Ayan.MouseCompanion.Public.v1",out first)){
        if(!first){Wake.Set();return;}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        using(var c=new Companion())Application.Run(c);
      }
    }
  }
}