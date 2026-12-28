using System;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ayan.Baking
{
    internal sealed partial class Atlas
    {
        internal int Station;
        internal DrawingGroup Torso;
        internal static Atlas Variant(bool oc,int pose)
        {
            if(pose==0)return Get(oc);
            string stem=(pose>=4?(oc?"ocmotion-":"motion-"):(oc?"ocpose-":"poses-"))+"ayan";
            string name=stem+"#"+pose;
            Atlas saved;if(Bank.TryGetValue(name,out saved))return saved;
            string group=stem+"#source";
            if(!Bank.TryGetValue(group,out saved)){
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("atlas."+stem+".png")){
                    if(stream==null)return Get(oc);
                    saved=new Atlas();saved.pic=BitmapDecoder.Create(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad).Frames[0];
                    saved.pic.Freeze();saved.w=saved.pic.PixelWidth;saved.h=saved.pic.PixelHeight;
                    saved.tex=new ImageBrush(saved.pic){ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,saved.w,saved.h),Stretch=Stretch.Fill};
                    saved.tex.Freeze();Bank.Add(group,saved);
                }
            }
            var a=new Atlas{pic=saved.pic,tex=saved.tex,w=saved.w,h=saved.h,Key=name,Station=pose};
            if(pose>=4)a.Gesture(oc,pose);else if(oc)a.OcSeat(pose);else a.Seat(pose);
            Bank.Add(name,a);return a;
        }
        void V(int left,int right,int cx,int chin,int foot,int lx,int ly,int rx,int ry,int mx,int my,int px,int py,double zoom,params int[] holes)
        {
            X=cx;Y=chin;Bottom=foot;EyeScale=(rx-lx)/130.0;
            EyeScale=Art.Clamp(EyeScale,.82,1.1);
            LeftEye=P(lx,ly);RightEye=P(rx,ry);Mouth=P(mx,my);Pin[0]=P(px,py);HeadScale=zoom;
            shape=Contour(left,Math.Min(right,w),cx,chin-140,holes);Full=Plate(shape);
            var cap=new EllipseGeometry(P(cx,chin-165*EyeScale),167*EyeScale,165*EyeScale);
            Head=Plate(Inter(cap,shape));Torso=Full;
        }
        void Seat(int ix)
        {
            if(ix==1)V(0,539,290,521,828,229,444,353,444,290,490,458,365,1.02,84,523,477,519,50,648,496,653);
            if(ix==2){
                V(532,1216,762,650,798,703,570,821,570,762,617,930,499,1.03,578,650,984,616);
                Fin(1032,654,"M998 479 L1122 466 L1152 609 L1075 687 L1039 653 L1022 626 L1067 561Z");Torso=Plate(shape);
            }
            if(ix==3)V(1130,w,1407,458,824,1349,382,1468,380,1407,428,1575,303,1.01,1202,459,1604,460,1182,602,1612,610);
        }
    }
}
