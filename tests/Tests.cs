using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
namespace Ayan{
  internal partial class Tests{
    [STAThread] static void Main(string[] args){
      if(args.Length>0){if(args[0]=="faces")Faces();else if(args[0]=="leap")LeapDemo();else Other(args);return;}
      using(var r=new Dragon())
      using(var page=new Bitmap(1500,1200,PixelFormat.Format32bppPArgb))
      using(var g=Graphics.FromImage(page)){
        g.Clear(Color.FromArgb(0xff,0xee,0xe9,0xf6));
        var f=new Flight{Size=300};
        for(int n=0;n<2;n++){
          r.Night=n==1;
          for(int j=0;j<20;j++){
            int i=j%10;
            f.Time=.725;f.Age=.53;f.Speed=0;r.Pin=i==9?0:i;f.State="idle";f.Yaw=f.GazeX=f.Pitch=f.GazeY=f.Swing=0;
            if(i==9&&j<10){f.Yaw=f.GazeX=1;f.Pitch=f.GazeY=-1;}
            if(i==2)f.State="sleep";if(i==4)f.State="wave";
            if(i==5)f.State="heart";
            if(j>=10){
              f.Yaw=f.GazeX=-1;f.Pitch=f.GazeY=1;
              if(i==0)f.State="happy";
              if(i==9||i==8||i==7){f.Swing=.81;f.State="chase";f.Speed=1;f.Stride=1.4;f.Heading=i==8?3:i==7?1.57:.5;}
              if(i==1)f.Time=2.41;
            }
            int cx=j%5*300+150,cy=j/5*300+150;
            var b=r.Render(f,244);
            using(var br=new SolidBrush(j>=10?Color.FromArgb(43,38,66):Color.FromArgb(237,232,248)))g.FillRectangle(br,cx-150,cy-150,300,300);
            g.DrawImageUnscaled(b,cx-b.Width/2,cy-b.Height/2);
          }
          page.Save("work/show"+n+".png",ImageFormat.Png);
        }
        r.Pin=0;var timer=Stopwatch.StartNew();for(int i=0;i<120;i++){f.Time+=.034;r.Render(f,158);}Console.WriteLine(timer.Elapsed.TotalMilliseconds/120+"ms per frame");
      }
    }
    static partial void Other(string[] args);
  }
}