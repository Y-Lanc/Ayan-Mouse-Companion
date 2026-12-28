using System.Windows;
using System.Windows.Media;
namespace Ayan.Baking
{
    internal sealed partial class Atlas
    {
        internal DrawingGroup Hand,Under;
        internal Point Wrist;
        // Backfill a waving hand with the same lock of hair from the adjacent drawing.
        void WaveCut(int x,int y,string outline,int otherX,int dy=0)
        {
            Wrist=P(x,y);var exposed=Inter(shape,Art.G(outline));
            Hand=Take(outline);Torso=Plate(shape);
            var cap=new EllipseGeometry(P(X,Y-165*EyeScale),167*EyeScale,165*EyeScale);
            Head=Plate(Inter(cap,shape));
            Under=new DrawingGroup();using(var dc=Under.Open()){
                dc.PushClip(exposed);
                dc.PushTransform(new TranslateTransform(X-otherX,dy));
                dc.DrawRectangle(tex,null,new Rect(0,0,w,h));dc.Pop();dc.Pop();
            }
            Under.Freeze();
        }
        void Gesture(bool oc,int n){
            if(oc){PostalGesture(n);return;}
            if(n==4){
                V(0,553,300,476,853,240,396,362,394,301,441,493,319,.974,496,479,80,480,524,588,60,599,501,652,70,661,450,703,133,724);
                WaveCut(186,511,"M166 516 L158 497 L133 483 L132 473 L142 470 L139 454 L149 450 L142 442 L152 434 L162 443 L164 433 L174 433 L183 442 L191 432 L208 455 L217 456 L224 466 L208 508 L193 518 L180 515Z",837);
            }
            if(n==5)V(567,1100,835,476,853,775,400,901,398,836,441,1030,316,.972,1032,480,641,486,609,587,1053,593,1046,656,620,652,986,705,682,718,837,786);
            if(n==6)V(1111,w,1383,472,855,1320,389,1441,385,1380,437,1555,312,.964,1582,377,1165,471,1592,478,1147,585,1608,590,1589,645,1158,643);
        }
    }
}
