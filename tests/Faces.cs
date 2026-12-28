using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
namespace Ayan{
 internal partial class Tests{
  static void Faces(){
    using(var r=new Dragon())
    using(var sheet=new Bitmap(1500,1000))
    using(var g=Graphics.FromImage(sheet)){
      g.Clear(Color.FromArgb(246,243,251));
      var f=new Flight{Time=.01,Age=.65,State="idle"};
      for(int i=0;i<20;i++){
        int col=i%5,row=i/5;
        r.Pin=row%2;r.Night=row>1;
        f.Yaw=f.GazeX=col==3?1:col==4?-.94:0;
        f.Pitch=f.GazeY=col==1?1:col==2?-1:col==4?.9:0;
        var im=r.Render(f,605);
        var page=Picture.Get(r.Pin+(r.Night?10:0));double sc=605.0/(r.Night?828:760);
        var s=g.Save();
        g.SetClip(new Rectangle(300*col,250*row,300,250));
        g.DrawImageUnscaled(im,300*col+150-im.Width/2,250*row+157-(int)(im.Height/2+605/2+(page.Ly-page.Bottom)*sc));
        g.Restore(s);
      }
      sheet.Save("work/views.png",ImageFormat.Png);
    }
  }
 }
}