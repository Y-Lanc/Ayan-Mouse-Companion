using System;
using System.Drawing;
using Ayan;

static class FlightTests
{
    static int count;
    static Rectangle desk = new Rectangle(0,0,1600,950);
    static double dt=1.0/60;
    static void Check(bool b,string s)
    {
        count++;
        if (!b) throw new Exception(s);
    }
    static Flight New(bool follow)
    {
        return new Flight{X=800,Y=475,Follow=follow};
    }
    static void Wait(Flight f, double sec, double x, double y)
    {
        int steps = (int)Math.Round(sec/dt);
        for(int i=0;i<steps;i++) f.Tick(dt,x,y,desk);
    }
    static void BufferTest()
    {
        foreach(int hz in new int[]{15,24,30,60,144})
        foreach(double h in new double[]{72,148,300})
        foreach(Point goal in new Point[]{new Point(0,0),new Point(1600,950),new Point(911,610),
            new Point(1500,430),new Point(25,854),new Point(875,475),new Point(790,475)})
        {
            dt=1.0/hz;
            Flight f=New(true); f.Size=h;
            double start=Math.Sqrt(Math.Pow(goal.X-f.X,2)+Math.Pow(goal.Y-f.Y,2));
            double min=start, peak=0, max=0; int runs=0; bool wasChasing=false;
            for(int k=0;k<11*hz;k++)
            {
                f.Tick(dt,goal.X,goal.Y,desk);
                double d=Math.Sqrt(Math.Pow(goal.X-f.X,2)+Math.Pow(goal.Y-f.Y,2));
                if (f.State=="chase" && !wasChasing) runs++;
                wasChasing=f.State=="chase";
                min=Math.Min(min,d);
                max=Math.Max(max,d);
                if(k>hz*7)peak=Math.Max(peak,Math.Abs(f.Vx)+Math.Abs(f.Vy));
                Check(f.Y-f.Lift-.5*h>=-.01 && f.Y+.5*h<=desk.Bottom && f.X-.43*h>=0 && f.X+.43*h<=desk.Right,"screen");
                Check(Math.Abs(f.Swing)<=1 && f.Speed>=0 && f.Speed<=1 && Math.Abs(f.Squash)<=.201 && f.Lift>=0,"normalization");
            }
            string id="hz="+hz+" h="+h+" goal="+goal+" start="+start+" min="+min+" max="+max+" runs="+runs+" state="+f.State;
            Check(min>=Math.Min(start,.59*h)-.01,"overlap "+id);
            Check(max<=start+.3,"moved away "+id);
            Check(peak<.01 && f.State=="idle" && Math.Abs(f.Heading)<.005 && f.Speed<.001,"not settled "+id);
            Check(runs<=1,"hunting "+id);
            Check(min<=Math.Min(start,.79*h)+1,"out of range "+id);
            Wait(f,16,goal.X,goal.Y);
            Check(f.State=="sleep","no sleep "+id);
            f.Tick(dt,goal.X+1,goal.Y-1,desk);
            Check(f.State=="sleep","tiny jitter woke");
            f.Tick(dt,goal.X+70,goal.Y-75,desk);
            Check(f.State=="idle","did not wake");
        }
    }
    static void Gestures()
    {
        foreach(int hz in new int[]{15,24,30,60,144})
        foreach(bool follow in new bool[]{true,false})
        foreach(bool quiet in new bool[]{true,false})
        foreach(int direction in new int[]{-1,1})
        {
            dt=1.0/hz;
            Flight f=New(follow); f.Quiet=quiet;
            for(int i=0;i<2*hz;i++)
            {
                double a=direction*2*Math.PI*1.16*dt*i;
                f.Tick(dt,800+133*Math.Cos(a),475+133*Math.Sin(a),desk);
            }
            Check((f.State=="dizzy")==!quiet,"circle "+hz+" follow="+follow+" quiet="+quiet+" state="+f.State+" x="+f.X+" y="+f.Y);
            f=New(follow); f.Quiet=quiet;
            for(int i=0;i<hz;i++) f.Tick(dt,800+26*Math.Cos(2*Math.PI*1.75*dt*i),449,desk);
            Check((f.State=="happy")==!quiet,"stroke "+hz+" "+f.State);
            f=New(follow);
            for(int i=0;i<3*hz;i++)
            {
                f.Tick(dt,800+Math.Cos(8*dt*i)*280,475+160,desk);
                Check(f.State!="dizzy","straight trajectory");
            }
        }
    }
    static void Manual()
    {
        dt=1.0/60;
        Flight f=New(false);
        Wait(f,1,100,20);
        Check(f.X==800 && f.Y==475 && f.Yaw<-.97 && f.Pitch<-.97,"watch");
        f.Tick(dt,1450,800,desk);
        Check(f.GazeX>f.Yaw && f.GazeY>f.Pitch,"eyes first");
        f.AutoSleep=false;
        Wait(f,18,50,500); Check(f.State=="idle","auto sleep false");
        f.Act("sleep"); Wait(f,18,50,500); Check(f.State=="sleep","manual sleep");
        f.Act("heart"); Check(f.State=="heart","manual touch awake");
        f.BeginDrag(821,443); f.Tick(dt,200,240,desk);
        Check(f.Dragging && f.State=="drag" && Math.Abs(f.X-179)<.01 && Math.Abs(f.Y-272)<.01,"drag offset");
        f.Tick(dt,-999,10000,desk); Check(f.X>=64 && f.Y<=875,"drag edges");
        f.EndDrag(); Check(f.State=="idle" && !f.Dragging,"release");
        f=New(false); f.Pounce(1300,550); Wait(f,.35,1300,550);
        double airX=f.X, airY=f.Y-f.Lift;
        f.BeginDrag(airX-10,airY+15); f.Tick(dt,airX+10,airY+12,desk);
        Check(Math.Abs(f.X-airX-20)<.001 && Math.Abs(f.Y-airY+3)<.001 && f.Lift==0,"catch midair");
        f=New(false); f.Quiet=true; f.Pounce(1300,550);
        double lift=0, positive=0,negative=0;
        for(int i=0;i<60;i++)
        {
            f.Tick(dt,1300,550,desk);
            lift=Math.Max(lift,f.Lift); positive=Math.Max(positive,f.Squash); negative=Math.Min(negative,f.Squash);
        }
        Check(lift>46 && positive>.11 && negative<-.06 && f.State=="idle" && f.X>1100 && f.Lift==0,"arc");
        f.PlayBox(new RectangleF(1000,600,-405,-225));
        int visited=0;
        for(int k=0;k<5*60;k++)
        {
            f.Tick(dt,800,460,desk);
            if(k==252)Check(f.BoxAlpha<1 && f.BoxAlpha>0,"fade");
            if(Math.Abs(f.X-595)<16 && Math.Abs(f.Y-375)<16)visited|=1;
            if(Math.Abs(f.X-1000)<16 && Math.Abs(f.Y-375)<16)visited|=2;
            if(Math.Abs(f.X-595)<16 && Math.Abs(f.Y-600)<16)visited|=4;
            if(Math.Abs(f.X-1000)<16 && Math.Abs(f.Y-600)<16)visited|=8;
        }
        Check(visited==15,"box corners "+visited);
        Check(f.State=="idle" && f.BoxAlpha==0,"box exit");
        f.PlayBox(new RectangleF(400,400,4,8)); Check(f.State=="pounce","small box");
        f.Act("idle"); Check(f.State=="idle" && f.Lift==0 && f.BoxAlpha==0,"clear");
        string[] states={"happy","heart","wave","ink","dizzy"};
        double[] spans={1.55,2.6,2.45,3.6,3.5};
        for(int i=0;i<states.Length;i++)
        {
            f.Act(states[i]); Wait(f,spans[i]-.08,800,440); Check(f.State==states[i],"short "+states[i]);
            Wait(f,.12,800,440); Check(f.State=="idle","long "+states[i]);
        }
        f=New(true); f.X=110; bool jumped=false;
        for(int i=0;i<7*60;i++){f.Tick(dt,1540,475,desk);if(f.Lift>20) jumped=true;}
        Check(jumped,"auto jump");
        f=New(true); f.Quiet=true; f.X=110;
        for(int i=0;i<7*60;i++){f.Tick(dt,1540,475,desk);Check(f.Lift==0,"quiet auto jump");}
        f=New(true); f.Tick(dt,1500,440,desk); Wait(f,.45,1500,440); double stopped=f.X;
        f.Follow=false; Wait(f,2,1500,440); Check(f.X==stopped && f.State=="idle","follow disabled");
    }
    static double Dist(double x,double y) { return Math.Sqrt(x*x+y*y); }
    static void Clicks()
    {
        foreach (int hz in new int[]{15,30,60,144})
        foreach (double h in new double[]{72,148,300})
        foreach (Rectangle screen in new Rectangle[]{desk, new Rectangle(-2800,-400,2300,1280)})
        foreach (Point goal in new Point[]{new Point(0,0),new Point(1,1),new Point(screen.Width-1,0),
            new Point(0,screen.Height-2),new Point(screen.Width-1,screen.Height-1),
            new Point(180,345),new Point(screen.Width-300,335),new Point(screen.Width/2,0)})
        {
            dt=1.0/hz;
            double tx=screen.Left+goal.X,ty=screen.Top+goal.Y;
            var f=new Flight{Size=h,X=screen.Left+screen.Width*.46,Y=screen.Top+screen.Height*.6};
            f.Act("sleep"); f.ClickPounce(tx,ty,screen);
            Check(f.State=="pounce" && f.Age==0,"click wakes immediately");
            var mirror=new Flight{Size=h,X=f.X,Y=f.Y,Follow=false,Quiet=true};
            mirror.ClickPounce(tx,ty,screen);
            double peak=0;
            for (int i=1;i<=hz;i++)
            {
                f.Tick(dt,tx+2000,ty-1000,screen);
                mirror.Tick(dt,tx,ty,screen);
                Check(Dist(f.X-mirror.X,f.Y-mirror.Y)<.001 && Math.Abs(f.Lift-mirror.Lift)<.001,"locked click point");
                Check(f.X>=screen.Left+.43*h && f.X<=screen.Right-.43*h &&
                    f.Y-f.Lift>=screen.Top+.50*h && f.Y<=screen.Bottom-.50*h,"safe click path");
                if (i*dt<.92)
                    Check(f.State=="pounce" && Math.Abs(f.GazeX-mirror.GazeX)<.001 && Math.Abs(f.GazeY-mirror.GazeY)<.001,"one jump, gaze locked");
                if (i*dt>.68) Check(f.Lift<.00001,"landed by .68");
                peak=Math.Max(peak,f.Lift);
            }
            double gap=Dist(f.X-tx,f.Y-ty);
            Check(peak>.20*h && gap>=.529*h && gap<.77*h,"far click or corner landing");
            Check(f.State=="idle" && f.Lift==0 && f.Squash==0,"click recovery");
        }
        dt=1.0/60;
        foreach(double radius in new double[]{0,.2,.45,.50,.535,.60,.62,.72})
        for(int a=0;a<24;a++)
        {
            var f=New(true);
            double dx=Math.Cos(a*Math.PI/12),dy=Math.Sin(a*Math.PI/12);
            double tx=f.X+f.Size*radius*dx,ty=f.Y+f.Size*radius*dy;
            f.ClickPounce(tx,ty,desk); Wait(f,1,tx,ty);
            double gap=Dist(f.X-tx,f.Y-ty);
            Check(gap>=.529*f.Size && gap<.54*f.Size,"short click safe gap");
            if(radius>.1)Check((f.X-800)*dx+(f.Y-475)*dy>.06*f.Size,"short click moves forward");
        }
        var g=New(false); g.Y=.51*g.Size+2;
        g.ClickPounce(1480,0,desk);
        double maxHeight=0, compression=0;
        for(int i=0;i<60;i++)
        {
            g.Tick(dt,40,600,desk);
            maxHeight=Math.Max(maxHeight,g.Lift); compression=Math.Max(compression,g.Y-g.Lift-.51*g.Size-2);
            Check(g.Y-g.Lift>=.51*g.Size+2-.001,"top clearance");
        }
        Check(maxHeight>.075*g.Size && compression>.08*g.Size && g.X>1400,"top crouch and lift");
        g=New(true); Wait(g,.38,1250,530);
        Check(g.State=="chase","warm start");
        g.ClickPounce(85,230,desk);
        Check(g.State=="pounce","interrupt chase");
        Wait(g,.35,1550,805);
        double x0=g.X,y0=g.Y-g.Lift;
        g.ClickPounce(1450,700,desk);
        Check(Dist(g.X-x0,g.Y-g.Lift-y0)<.01 && g.Age==0,"retarget midair");
        Wait(g,1,60,890); Check(Dist(g.X-1450,g.Y-700)<.55*g.Size,"latest click wins");
        g.ClickPounce(100,100,desk); Wait(g,.3,100,100); g.Act("heart"); x0=g.X;
        Wait(g,1,100,100);Check(g.State=="heart" && g.X==x0 && g.Lift==0 && g.Squash==0,"action cancels click");
        g.ClickPounce(600,370,desk); Wait(g,.2,600,370); g.Act("idle");
        g.Tick(dt,-710,5,new Rectangle(-1300,-170,1300,810)); Check(g.X<0,"cancel clears captured screen");
        g=New(false); g.ClickPounce(1390,455,desk); Wait(g,.15,50,50); g.Pounce(50,50);
        x0=g.X; Wait(g,1,1450,485);
        Check(Dist(g.X-x0, g.Y-475)<=g.Size*2.51 && g.GazeX>.5,"manual jump stays short");
    }
    static void RandomWalk()
    {
        var rand=new Random(47); var f=New(true);
        var r=new Rectangle(-2135,-160,2135,1080); f.X=-1400; f.Y=0;
        for(int j=0;j<9000;j++)
        {
            if(j%177==0) f.Act("heart");
            if(j%91==0) f.PlayBox(new RectangleF(-1200,750,400,-550));
            if(j%115==0) f.Pounce(-300,0);
            if(j%129==0) f.BeginDrag(f.X+1,f.Y-10);
            if(j%129==21) f.EndDrag();
            f.Tick(rand.NextDouble()*.24+.0001,rand.Next(-2900,500),rand.Next(-200,1110),r);
            Check(f.X>=r.Left+.43*f.Size && f.X<=r.Right-.43*f.Size && f.Y-f.Lift>=r.Top+.50*f.Size && f.Y<=r.Bottom-.5*f.Size,"signed coords");
            Check(f.Heading>=-Math.PI && f.Heading<=Math.PI && Math.Abs(f.Swing)<=1 && !double.IsNaN(f.Stride),"finite");
        }
    }
    public static void Main()
    {
        BufferTest(); Gestures(); Manual(); Clicks(); RandomWalk();
        Console.WriteLine("flight tests passed: "+count+" assertions");
    }
}
