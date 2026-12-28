using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Reflection;

namespace Ayan.Baking
{
    // The source sheets stay intact. Build silhouette contours for texture coordinates only.
    // Each plate is mapped to a rigid part of the rig, with separate hinges and depth order.
    internal sealed partial class Atlas
    {
        internal string Key;
        internal int X,Y,Bottom,Limit;
        internal Point LeftEye,RightEye,Mouth;
        internal double EyeScale=1,HeadScale=1;
        internal Point[] Shoulder=new Point[2],Hip=new Point[2],Ear=new Point[2],Pin=new Point[1];
        internal Point Top,RootTail;
        internal DrawingGroup Full,Head,Quiff,Tail,Rear,Side,DressHair;
        internal DrawingGroup[] Arm=new DrawingGroup[2],Foot=new DrawingGroup[2],EarTip=new DrawingGroup[2],Wing=new DrawingGroup[2];
        internal Geometry shape;
        ImageBrush tex;
        BitmapSource pic;
        int w,h;
        static readonly Dictionary<string,Atlas> Bank=new Dictionary<string,Atlas>();
        internal static Atlas Get(bool oc)
        {
            string key=oc?"oc-ayan":"ayan";
            Atlas a;if(Bank.TryGetValue(key,out a))return a;
            a=new Atlas();a.Key=key;
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("atlas."+key+".png")){
                if(stream==null){if(oc)return Get(false);throw new FileNotFoundException(key);}
                BitmapDecoder decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
                a.pic=decoder.Frames[0];a.pic.Freeze();
            }
            a.w=a.pic.PixelWidth;a.h=a.pic.PixelHeight;
            a.tex=new ImageBrush(a.pic);
            a.tex.ViewboxUnits=BrushMappingMode.RelativeToBoundingBox;
            a.tex.ViewportUnits=BrushMappingMode.Absolute;
            a.tex.Viewport=new Rect(0,0,a.w,a.h);
            a.tex.Stretch=Stretch.Fill;a.tex.TileMode=TileMode.None;a.tex.Freeze();
            a.Setup(oc);Bank.Add(key,a);return a;
        }
        static Point P(double x,double y){return new Point(x,y);}
        static Geometry RectG(double x,double y,double w,double h)
        {
            var r=new RectangleGeometry(new Rect(x,y,w,h));r.Freeze();return r;
        }
        static Geometry Both(Geometry a,Geometry b,GeometryCombineMode op)
        {
            Geometry g=Geometry.Combine(a,b,op,null,.18,ToleranceType.Absolute);
            g.Freeze();return g;
        }
        static Geometry Sub(Geometry a,Geometry b){return Both(a,b,GeometryCombineMode.Exclude);}
        static Geometry Inter(Geometry a,Geometry b){return Both(a,b,GeometryCombineMode.Intersect);}
        internal DrawingGroup Plate(Geometry area)
        {
            var layer=new DrawingGroup();
            using(var dc=layer.Open())dc.DrawGeometry(tex,null,area);
            layer.Freeze();return layer;
        }
        DrawingGroup Take(string mask)
        {
            Geometry region=Art.G(mask);
            var plate=Plate(Inter(shape,region));shape=Sub(shape,region);return plate;
        }
        DrawingGroup Take(Geometry mask)
        {
            var result=Plate(Inter(mask,shape));shape=Sub(shape,mask);return result;
        }
        // Small gaps in a closed loop of hair must reveal the desktop. These UV seeds
        // refer only to open air in the side and rear plates, never to white fabric.
        static readonly Dictionary<string,int[]> TurnAir=new Dictionary<string,int[]>{
            {"ayan",new[]{1594,387,1178,396,1041,429,1603,473,1158,473,1062,579,1130,602,1624,602,1049,658,1622,667,950,718}},
            {"oc-ayan",new[]{1505,194,1232,188,1517,240,1200,249,632,313,1007,315,1151,378,1577,379,1012,390,1297,482,1435,487}}
        };
        void Locate(int x,int y,int baseY,int right,int lx,int ly,int rx,int ry,int mx,int my,
                    int pinx,int piny,int sideSeed,int rearSeed,params int[] holes)
        {
            X=x;Y=y;Bottom=baseY;Limit=right;
            LeftEye=P(lx,ly);RightEye=P(rx,ry);Mouth=P(mx,my);Pin[0]=P(pinx,piny);
            shape=Contour(0,right,x,(int)(y-124),holes);
            Full=Plate(shape);
            // Select just the connected silhouette in each view. Neighboring curls can cross a column.
            var profile=Contour(Math.Max(0,right-49),Math.Min(w,right+(int)(w*.36)),sideSeed,y-100,TurnAir[Key]);
            var back=Contour((int)(w*.59),w,rearSeed,y-100,TurnAir[Key]);
            Side=Plate(profile);Rear=Plate(back);
        }
        void Arms(int ax,int ay,string a,int bx,int by,string b)
        {
            Shoulder[0]=P(ax,ay);Shoulder[1]=P(bx,by);
            Arm[0]=Take(a);Arm[1]=Take(b);
        }
        void Legs(int level,int seam,int start,int end)
        {
            Hip[0]=P(seam-34,level);Hip[1]=P(seam+34,level);
            Foot[0]=Take(RectG(start,level,seam-start,h-level));
            Foot[1]=Take(RectG(seam,level,end-seam,h-level));
        }
        void Legs(int level,int seam,string a,string b)
        {
            Hip[0]=P(seam-34,level);Hip[1]=P(seam+34,level);
            Foot[0]=Take(a);Foot[1]=Take(b);
        }
        void Ears(int ax,int ay,string a,int bx,int by,string b)
        {
            Ear[0]=P(ax,ay);Ear[1]=P(bx,by);EarTip[0]=Take(a);EarTip[1]=Take(b);
        }
        void Sprout(int x,int y,string mask){Top=P(x,y);Quiff=Take(mask);}
        void Fin(int x,int y,string mask){RootTail=P(x,y);Tail=Take(mask);}
        internal DrawingGroup Nape;
        void End(string head)
        {
            // Keep a strip of the original roots under the moving hair. Its hinge follows
            // the head, while the free locks have their own mass and trail the shoulder.
            var all=shape;
            Head=Take(head);var rest=shape;
            if(Key=="oc-ayan"){DressHair=Plate(rest);return;}
            const double ax=134;
            Geometry roots=Inter(all,Art.G(head).GetWidenedPathGeometry(new Pen(Brushes.Black,117),.25,ToleranceType.Absolute));
            var band=Sub(RectG(1,Y-221,Limit-1,291),RectG(X-ax,Y-250,ax*2,341));
            Nape=Plate(Inter(roots,band));
            // Keep the open curls around the dragon wings locked to their cut-outs.
            DressHair=Plate(rest);
        }
        // Isolate the external contour using the original plate's linework. No atlas is rewritten.
        Geometry Contour(int minX,int maxX,int seedX,int seedY,params int[] vents)
        {
            int ww=maxX-minX,hh=h,n=ww*hh;
            var bytes=new byte[n*4];var bit=new FormatConvertedBitmap(pic,PixelFormats.Bgra32,null,0);
            bit.CopyPixels(new Int32Rect(minX,0,ww,h),bytes,ww*4,0);
            byte[] state=new byte[n];int[] q=new int[n];int a=0,b=0;
            for(int i=0;i<n;i++){
                int j=i*4;int v=Math.Min((int)bytes[j],Math.Min((int)bytes[j+1],bytes[j+2]));
                const int threshold=213;
                if(bytes[j+3]<90||v>threshold)state[i]=1;
            }
            for(int i=0;i<ww;i++){Add(i,1,2,state,q,ref b);Add(n-i-1,1,2,state,q,ref b);}
            for(int i=0;i<h;i++){Add(i*ww,1,2,state,q,ref b);Add((i+1)*ww-1,1,2,state,q,ref b);}
            for(int i=0;i+1<vents.Length;i+=2){
                if(vents[i]<minX||vents[i]>=maxX)continue;
                int j=vents[i]-minX+ww*vents[i+1];if(j>=0&&j<n)Add(j,1,2,state,q,ref b);
            }
            Flood(state,q,ww,n,1,2,ref a,ref b);
            // The ink line contains fully white highlights, all of which remain within its contours.
            for(int i=0;i<n;i++)if(state[i]!=2)state[i]=0;
            a=b=0;Add(seedX-minX+ww*seedY,0,3,state,q,ref b);
            Flood(state,q,ww,n,0,3,ref a,ref b);
            if(b<4000)throw new InvalidOperationException(Key+" missing figure at "+seedX);
            var links=new Dictionary<int,int>();
            var secondary=new Dictionary<int,int>();
            Action<int,int> edge=delegate(int src,int dst){if(links.ContainsKey(src))secondary[src]=dst;else links.Add(src,dst);};
            int stride=ww+1;
            for(int y=0;y<h;y++)for(int x=0;x<ww;x++){
                int i=x+y*ww;if(state[i]!=3)continue;int j=x+y*stride;
                if(y==0||state[i-ww]!=3)edge(j,j+1);
                if(x==ww-1||state[i+1]!=3)edge(j+1,j+stride+1);
                if(y==h-1||state[i+ww]!=3)edge(j+stride+1,j+stride);
                if(x==0||state[i-1]!=3)edge(j+stride,j);
            }
            var border=new StreamGeometry();
            using(var ctx=border.Open()){
                while(links.Count>0){
                    var iter=links.GetEnumerator();iter.MoveNext();int id=iter.Current.Key,first=id,next;
                    var path=new List<Point>();
                    while(links.TryGetValue(id,out next)){
                        // At diagonal contacts two edges start at one vertex. Both must survive.
                        // Keep the filled pixel on the right when a chain branches.
                        int other;
                        if(secondary.TryGetValue(id,out other)){
                            if(path.Count>0){
                                Point prev=path[path.Count-1];
                                int dx=(minX+id%stride)-(int)prev.X,dy=id/stride-(int)prev.Y;
                                if(other-id==dx*stride-dy){int tmp=next;next=other;other=tmp;}
                            }
                            links[id]=other;secondary.Remove(id);
                        }else links.Remove(id);
                        path.Add(P(minX+id%stride,id/stride));id=next;if(first==id)break;
                    }
                    int k=path.Count;
                    if(k<14)continue;
                    if(id!=first)throw new InvalidOperationException(Key+" broken boundary "+first);
                    // Samples are converted to a subpixel rounded contour, not a stairstep outline.
                    var poly=new List<Point>();
                    for(int i=0;i<k;i+=2){
                        Point p0=path[(i+k-2)%k],p1=path[(i+k-1)%k],p2=path[i],p3=path[(i+1)%k],p4=path[(i+2)%k];
                        Vector tangent=p4-p0;double length=Math.Max(.1,tangent.Length);
                        poly.Add(P((p0.X+2*p1.X+3*p2.X+2*p3.X+p4.X)/9-.57*tangent.Y/length,
                                   (p0.Y+2*p1.Y+3*p2.Y+2*p3.Y+p4.Y)/9+.57*tangent.X/length));
                    }
                    ctx.BeginFigure(poly[0],true,true);ctx.PolyLineTo(poly,true,true);
                }
            }
            border.Freeze();
            if(border.Bounds.Width<140||border.Bounds.Height<370)throw new InvalidOperationException(Key+" incomplete contour "+seedX+" "+border.Bounds);
            return border;
        }
        static void Add(int i,byte from,byte to,byte[] state,int[] q,ref int b){if(state[i]==from){state[i]=to;q[b++]=i;}}
        static void Flood(byte[] state,int[] q,int w,int n,byte from,byte to,ref int a,ref int b){
            while(a<b){
                int i=q[a++];
                if(i%w!=0)Add(i-1,from,to,state,q,ref b);if(i%w<w-1)Add(i+1,from,to,state,q,ref b);
                if(i>=w)Add(i-w,from,to,state,q,ref b);if(i<n-w)Add(i+w,from,to,state,q,ref b);
            }
        }
    }
}
