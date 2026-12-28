using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Diagnostics;
namespace Ayan {
  internal partial class Tests {
    [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr p,IntPtr l);
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int n);
    [DllImport("user32.dll")]static extern int GetGuiResources(IntPtr h,uint which);
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);File.AppendAllText("work/window.txt",name+" pass\r\n");}
    static void Shot(Glass pet,string file){using(var img=pet.CopyFrame())img.Save("work/"+file+".png",ImageFormat.Png);}
    static void Send(Form form,int msg,int x,int y){SendMessage(form.Handle,msg,(IntPtr)(msg==0x201?1:0),(IntPtr)(x+(y<<16)));}
    static partial void Other(string[] args){
      if(args[0]!="window")throw new ArgumentException("Expected window, faces or leap.");
      File.WriteAllText("work/window.txt","Start\r\n");
      try{
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Application.EnableVisualStyles();
        using(var c=new Companion(true)){
          var f=c.F;var bounds=new Rectangle(0,0,1120,780);c.Show();f.X=505;f.Y=451;f.Size=196;
          c.Advance(.04,new Point(620,481),bounds);
          Application.DoEvents();Shot(c,"live");
          TestClick(c,bounds);f.X=505;f.Y=451;
          c.Advance(.03,new Point(505,451),bounds);
          int style=GetWindowLong(c.Handle,-20);
          Check((style&0x8080080)==0x8080080,"layered tool window and no activate");
          File.AppendAllText("work/window.txt","bounds "+c.Bounds+" "+c.Visible+" * "+c.PointToScreen(Point.Empty)+" f "+f.X+","+f.Y+"\n");
          Check(c.Visible&&Math.Abs(c.PointToScreen(Point.Empty).X+c.Rig.Canvas.W/4-505)<2,"real window moved");
          c.Command("pass");Check((GetWindowLong(c.Handle,-20)&32)==32,"pass-through");
          c.Recall();Check(!c.Through&&!f.Quiet,"restore");
          int before=c.LogicalSize;
          c.Command("plus");Check(before+16==c.LogicalSize,"resize");c.Command("minus");
          c.Command("stay");f.X=500;f.Y=420;c.Advance(.01,new Point(510,412),bounds);
          Send(c,0x201,c.Rig.Canvas.W/4,c.Rig.Canvas.H/4);Send(c,0x202,c.Rig.Canvas.W/4,c.Rig.Canvas.H/4);
          Check(f.State=="happy","click to pet");
          Send(c,0x201,c.Rig.Canvas.W/4,c.Rig.Canvas.H/4);c.Advance(.04,new Point(580,480),bounds);
          Check(f.Dragging&&Math.Abs(f.X-580)<2,"grip");
          Send(c,0x202,c.Rig.Canvas.W/4,c.Rig.Canvas.H/4);Check(!f.Dragging,"released");
          using(var p=new Palette(c,new Point(720,631))){
            p.Show();Application.DoEvents();Shot(p,"pad");
            int ix=(int)(54*c.Zoom),iy=(int)(184*c.Zoom);
            Send(p,0x201,ix,iy);Send(p,0x202,ix,iy);
            Check(p.Choice=="heart","palette action");p.Close();
          }
          using(var s=new Selector(bounds)){
            s.Show();Application.DoEvents();
            Send(s,0x201,634,480);Send(s,0x200,328,222);Shot(s,"select");Send(s,0x202,328,222);
            Check(s.Choice==new RectangleF(328,222,306,258)&&s.DialogResult==DialogResult.OK,"reverse box");s.Close();f.PlayBox(s.Choice);
          }
          for(int i=0;i<149;i++){c.Advance(1.0/30,new Point(521,321),bounds);if(i%10==0)Application.DoEvents();}
          Check(f.BoxAlpha==0&&f.State!="box","box expires");
          c.Command("hide");Check(!c.Visible,"hidden");c.Recall();Check(c.Visible,"recalled");
          c.Command("sleep");
          c.Advance(.08,Cursor.Position,bounds);
          Check(f.State=="sleep","manual sleep survives cursor travel");
          c.Advance(.08,new Point(Cursor.Position.X+100,Cursor.Position.Y+32),bounds);
          Check(f.State!="sleep","manual sleep wakes on movement");
          c.Command("night");Check(c.Rig.Night,"switch costume");c.Advance(.18,new Point(401,346),bounds);
          using(var p=new Palette(c,new Point(720,631))){p.Show();Application.DoEvents();Shot(p,"pad2");p.Close();}
          int start=GetGuiResources(Process.GetCurrentProcess().Handle,0);
          for(int i=0;i<400;i++){
            if(i%25==0)c.Command(i%50==0?"minus":"plus");
            c.Advance(.03,new Point((i*17)%1000,400),bounds);
            if(i%20==0)Application.DoEvents();
          }
          int end=GetGuiResources(Process.GetCurrentProcess().Handle,0);
          Check(end-start<15,"GDI handle change "+(end-start));
          c.Close();
        }
        using(var modal=new Companion(true)){
          modal.Show();modal.F.X=450;modal.F.Y=370;modal.PaintPet();
          int count=0;
          using(var timer=new Timer{Interval=70}){
            timer.Tick+=delegate{
              foreach(Form form in Application.OpenForms){
                if(form is Palette){int x=(int)(59*modal.Zoom),y=(int)(182*modal.Zoom);Send(form,0x201,x,y);Send(form,0x202,x,y);return;}
              }
              if(++count>15)throw new Exception("menu not found");
            };
            timer.Start();modal.OpenMenu(new Point(680,600));timer.Stop();
            Check(modal.F.State=="heart","modal heart click");
          }
          using(var timer=new Timer{Interval=70}){
            timer.Tick+=delegate{
              foreach(Form form in Application.OpenForms){
                if(form is Selector){Send(form,0x201,77,129);Send(form,0x200,310,365);Send(form,0x202,310,365);return;}
              }
              if(++count>15)throw new Exception("selector not found");
            };
            timer.Start();modal.Command("box");timer.Stop();
            Check(modal.F.State=="box"&&modal.F.Box.Width==233,"modal selection");
          }
          modal.Close();
        }
        using(var real=new Companion()){
          real.Show();Application.DoEvents();Check(real.Visible,"tray and live timers");
          real.Command("hide");real.Recall();Check(real.Visible,"unhide real timer");
          real.Close();
        }
        File.AppendAllText("work/window.txt","Done\r\n");
      }catch(Exception ex){File.AppendAllText("work/window.txt",ex.ToString());Environment.ExitCode=1;}
    }
  }
}