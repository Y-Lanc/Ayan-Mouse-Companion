using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
namespace Ayan {
  sealed class Palette : Glass {
    class Cell {
      public string Id,Text;
      public Rectangle Bounds;
      public Cell(string id,string text,int x,int y,int w,int h){Id=id;Text=text;Bounds=new Rectangle(x,y,w,h);}
    }
    List<Cell> cells=new List<Cell>();
    Cell over,pressed;
    Companion pet; float dpi;Point at;
    Color accent,ink=Color.FromArgb(49,38,73),muted=Color.FromArgb(103,92,120);
    Color paper=Color.FromArgb(253,252,255),faint;
    Bitmap portrait;
    public string Choice="";
    public Palette(Companion app,Point pos):base(true){
      pet=app;at=pos;dpi=pet.Zoom;
      Text="阿砚随行 · 圆脸版";KeyPreview=true;
      var area=Screen.FromPoint(pos).WorkingArea;dpi=Math.Min(dpi,Math.Min(area.Width/350f,area.Height/485f));
      int w=(int)(346*dpi),h=(int)(470*dpi);
      at.X=Math.Max(area.X,Math.Min(area.Right-w,at.X-w+28));
      at.Y=Math.Max(area.Y,Math.Min(area.Bottom-h,at.Y-h+27));
      Bounds=new Rectangle(at.X,at.Y,w,h);
      accent=pet.Rig.Night?Color.FromArgb(19,115,112):Color.FromArgb(102,65,169);
      faint=pet.Rig.Night?Color.FromArgb(227,245,242):Color.FromArgb(239,232,254);
      cells.Add(new Cell("close","×",287,26,31,31));
      cells.Add(new Cell("follow","追着鼠标",29,101,143,39));cells.Add(new Cell("stay","留在原地",174,101,143,39));
      string[] id={"heart","ink","dizzy","sleep"},txt={"比心","递墨","转圈","趴睡"};
      for(int i=0;i<4;i++)cells.Add(new Cell(id[i],txt[i],26+i*75,157,69,60));
      cells.Add(new Cell("box","画框逗我",26,228,141,41));cells.Add(new Cell("night",pet.Rig.Night?"换回白龙":"换成月墨",177,228,142,41));
      cells.Add(new Cell("minus","−",213,285,31,28));cells.Add(new Cell("plus","+",288,285,31,28));
      cells.Add(new Cell("jumpclick","左键扑来",26,315,293,28));
      cells.Add(new Cell("auto","闲下来就打盹",26,343,293,28));
      cells.Add(new Cell("pass","鼠标穿透",26,371,293,28));
      cells.Add(new Cell("hide","暂时隐藏",26,407,94,32));
      cells.Add(new Cell("exit","退出随行",225,407,94,32));
      using(var r=new Dragon{Night=pet.Rig.Night,Pin=0})portrait=(Bitmap)r.Render(new Flight(),125*dpi).Clone();
    }
    protected override void Dispose(bool disposing){if(disposing&&portrait!=null){portrait.Dispose();portrait=null;}base.Dispose(disposing);}
    void Chip(Graphics g,RectangleF rect,Color color,float radius) {
      using(var brush=new SolidBrush(color))using(var p=Round(rect.X,rect.Y,rect.Width,rect.Height,radius))g.FillPath(brush,p);
    }
    void Draw(){
      using(var g=Start((int)(346*dpi),(int)(470*dpi))){
        g.ScaleTransform(dpi,dpi);
        for(int i=0;i<12;i++)Chip(g,new Rectangle(14-i,15-i,318+i*2,438+i*2),Color.FromArgb(5,35,21,68),20+i*.8f);
        Chip(g,new Rectangle(10,8,326,442),paper,22);
        using(var strip=new LinearGradientBrush(new Point(16,0),new Point(315,102),faint,paper))
        using(var path=Round(11,9,324,85,21))g.FillPath(strip,path);
        using(var p=new GraphicsPath()){
          p.AddEllipse(26,21,64,64);var s=g.Save();g.SetClip(p);g.FillPath(Brushes.White,p);
          g.DrawImage(portrait,58-portrait.Width/(2*dpi),46-portrait.Height/(2*dpi)+30,portrait.Width/dpi,portrait.Height/dpi);g.Restore(s);
        }
        Label(g,"阿砚随行",100,40,20,ink,FontStyle.Bold,false);
        Label(g,pet.Rig.Night?"月墨投书人   ·   夜航":"云墨白龙   ·   日常",101,66,13,accent,FontStyle.Regular,false);
        Chip(g,new Rectangle(26,98,294,45),Color.FromArgb(242,239,246),14);
        Label(g,"桌宠大小",30,299,14,ink,FontStyle.Regular,false);
        Label(g,Convert.ToString(pet.LogicalSize),266,299,13,accent,FontStyle.Bold);
        using(var pen=new Pen(Color.FromArgb(235,230,242)))g.DrawLine(pen,28,403,317,403);
        for(int i=0;i<cells.Count;i++){
          Cell c=cells[i];var b=c.Bounds;float cx=b.X+b.Width*.5f,cy=b.Y+b.Height*.5f;
          bool hover=c==over;var fg=hover?accent:ink;
          if(c.Id=="follow"||c.Id=="stay"){
            bool active=(c.Id=="follow")==pet.F.Follow;
            if(active||hover)Chip(g,b,active?accent:faint,11);
            Label(g,c.Text,cx,cy,14,active?Color.White:ink,active?FontStyle.Bold:FontStyle.Regular);
          }else if(i>=3&&i<7){
            Chip(g,b,hover?faint:Color.FromArgb(247,245,251),12);
            Label(g,c.Text,cx,cy+14,13,fg);
            var save=g.Save();g.TranslateTransform(cx,cy-10);
            using(var pen=new Pen(accent,1.9f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
              if(i==3){g.DrawBezier(pen,0,-3,-8,-14,-17,-1,0,9);g.DrawBezier(pen,0,9,17,-1,8,-14,0,-3);}
              if(i==4){g.RotateTransform(37);g.DrawRectangle(pen,-2,-12,4,14);g.DrawBezier(pen,-2,2,-6,6,1,8,-1,12);g.DrawBezier(pen,-1,12,3,9,6,7,2,2);}
              if(i==5){g.DrawArc(pen,-9,-9,18,18,3,285);g.DrawLines(pen,new[]{new Point(1,-12),new Point(5,-8),new Point(0,-5)});}
              if(i==6){g.DrawArc(pen,-10,-9,19,19,2,264);g.DrawBezier(pen,-1,-9,-6,-1,1,5,9,1);Label(g,"z",6,-7,11,accent,FontStyle.Bold);}
            }
            g.Restore(save);
          }else if(c.Id=="auto"||c.Id=="pass"||c.Id=="jumpclick"){
            Label(g,c.Text,30,cy,14,fg,FontStyle.Regular,false);
            if(c.Id=="pass")Label(g,"托盘双击可恢复",100,cy,11,muted,FontStyle.Regular,false);
            if(c.Id=="jumpclick")Label(g,pet.Through?"穿透时暂停":pet.F.Follow?"拖动不会触发":"跟随时生效",100,cy,11,muted,FontStyle.Regular,false);
            bool active=c.Id=="pass"?pet.Through:c.Id=="jumpclick"?pet.LeapOnClick:pet.F.AutoSleep;
            Chip(g,new RectangleF(277,cy-10,39,21),active?accent:Color.FromArgb(200,194,214),10);
            g.FillEllipse(Brushes.White,active?298:280,cy-7.5f,16,16);
          }else{
            bool large=i==7||i==8;
            if(hover||large||i==9||i==10)Chip(g,b,hover?accent:faint,10);
            Label(g,c.Text,cx,cy,(i==0||i==9||i==10)?21:large?14:13,hover?Color.White:large?accent:muted,large?FontStyle.Bold:FontStyle.Regular);
          }
        }
      }Present(at.X,at.Y);
    }
    Cell Hit(Point pt){return cells.Find(c=>c.Bounds.Contains((int)(pt.X/dpi),(int)(pt.Y/dpi)));}
    protected override void OnShown(EventArgs e){base.OnShown(e);Draw();Activate();}
    protected override void OnDeactivate(EventArgs e){base.OnDeactivate(e);if(Visible&&DialogResult==DialogResult.None)DialogResult=DialogResult.Cancel;}
    protected override void OnMouseMove(MouseEventArgs e){Cell c=Hit(e.Location);if(over!=c){over=c;Cursor=c==null?Cursors.Arrow:Cursors.Hand;Draw();}}
    protected override void OnMouseLeave(EventArgs e){over=null;if(Visible)Draw();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){pressed=Hit(e.Location);}
    void Choose(Cell c){
      if(c==null)return;
      if(c.Id=="plus"||c.Id=="minus"||c.Id=="jumpclick"||c.Id=="auto"||c.Id=="night"||c.Id=="follow"||c.Id=="stay"){
        pet.Command(c.Id);
        if(c.Id=="night"){Choice="";DialogResult=DialogResult.OK;return;}
        Draw();return;
      }
      Choice=c.Id;DialogResult=DialogResult.OK;
    }
    protected override void OnMouseUp(MouseEventArgs e){if(e.Button==MouseButtons.Left&&Hit(e.Location)==pressed)Choose(pressed);}
    protected override void OnKeyDown(KeyEventArgs e){
      if(e.KeyCode==Keys.Escape)DialogResult=DialogResult.Cancel;
      if(e.KeyCode==Keys.Tab||e.KeyCode==Keys.Right||e.KeyCode==Keys.Left){
        over=cells[(cells.IndexOf(over)+(e.Shift||e.KeyCode==Keys.Left?cells.Count-1:1))%cells.Count];Draw();e.Handled=true;
      }
      if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space)Choose(over);
    }
  }
}