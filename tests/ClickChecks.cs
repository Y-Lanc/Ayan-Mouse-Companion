using System;
using System.Drawing;
using System.Windows.Forms;
namespace Ayan{
 internal partial class Tests{
   static void TestClick(Companion c,Rectangle bounds){
     var f=c.F;
     Check(c.LeapOnClick&&c.MouseRegistered,"desktop mouse registered on its own window");
     var goal=new Point(901,513);
     var drag=new Point(720,440);
     f.Act("idle");c.Button(1,goal,1,false);c.Button(0,drag,1.02,false);c.Button(2,goal,1.1,false);
     Check(f.State=="idle","move away and back does not jump");
     c.Button(1,goal,2,false);c.Button(2,goal,2.6,false);
     Check(f.State=="idle","long press");
     c.Button(1,goal,3,true);c.Button(2,goal,3.1,false);
     Check(f.State=="idle","own window excluded");
     c.Button(1,goal,4,false);c.Button(2,goal,4.1,false);
     Check(f.State=="pounce","external click dispatch");
     for(int i=0;i<10;i++)c.Advance(.034,new Point(150,160),bounds);
     Check(f.Lift>20&&f.X>505,"flight is airborne and locked");
     for(int i=0;i<19;i++)c.Advance(.032,new Point(150,160),bounds);
     Check(f.State!="pounce"&&f.X>755,"external landing");
     c.Button(1,goal,5.12,false);c.Button(2,goal,5.15,false);
     Check(f.State!="pounce","cooldown");
     c.Command("stay");c.Button(1,goal,6,false);c.Button(2,goal,6.1,false);
     Check(!c.MouseRegistered&&f.State!="pounce","stay excludes jump");
     c.Command("follow");c.Command("pass");c.Button(1,goal,7,false);c.Button(2,goal,7.1,false);
     Check(!c.MouseRegistered&&f.State!="pounce","pass excludes jump");c.Command("pass");
     using(var p=new Palette(c,new Point(741,620))){
       p.Show();Application.DoEvents();Shot(p,"click-menu");
       int x=(int)(293*c.Zoom),y=(int)(329*c.Zoom);
       Send(p,0x201,x,y);Send(p,0x202,x,y);
       Check(!c.MouseRegistered&&!c.LeapOnClick,"disabled on click");
       c.Button(1,goal,8,false);c.Button(2,goal,8.1,false);
       Check(f.State!="pounce","off disables jump");
       Send(p,0x201,x,y);Send(p,0x202,x,y);p.Close();
     }
     Check(c.LeapOnClick&&c.MouseRegistered,"enabled on click");
     c.Command("sleep");c.Button(1,goal,9,false);c.Button(2,goal,9.08,false);
     Check(f.State=="pounce","wake and jump");
     c.Button(1,drag,9.11,false);c.Button(2,drag,9.17,false);
     Check(f.State=="pounce","repeated click does not cancel");
     f.Act("idle");c.Command("stay");
   }
 }
}