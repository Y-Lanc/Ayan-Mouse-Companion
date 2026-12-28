using System.Windows;

namespace Ayan.Baking
{
    internal partial class Art
    {
        void PortraitEye(int side,Point pos)
        {
            double sc=sheet.EyeScale;
            X(pos.X,pos.Y,0,side*sc,sc);
            if(p.Blush>.04){
                Alpha(p.Blush*.9);
                E(18,38,53,25,"*E3FF9399/7BFF9598/00FFA8A9");
                for(int i=0;i<4;i++)L(7+i*6,43,12+i*6,31,"9FE7767D",1.8);
                Pop();
            }
            // Painted eyelid is a separate foreground surface. At full closure a curved lash replaces the pupil.
            string patch="M-39 -3 Q-42 -19 -31 -26 Q-24 -38 0 -40 L16 -42 L20 -46 L27 -39 L33 -35 L44 -36 L42 -32 L57 -25 L49 -9 Q47 18 27 27 Q12 32 -24 31 Q-42 17 -39 -3Z";
            Alpha(1);
            P(patch,"*FFFFF5F1/FFFFF6F2:0.77/BFFFEBE7:0.93/57FFEAE4");
            E(-2,11,49,36,"*FFFFF7F2/00FFF4EF");
            E(13,33,36,11,"*8EFFB6B2/00FFACAE");
            Pop();
            if(p.Joy>.33){
                P("M-30 5 C-23 -11 5 -20 27 -6 Q33 -5 40 -10 L36 -3 L44 -4 Q38 4 28 4 Q0 -14 -30 5Z","54203A");
                S("M-29 4 Q-4 -15 26 0","4D1E32",2.6);
                P("M10 -10 Q17 -9 21 -5 L15 -6Z","C96B77");
            }else{
                P("M-32 1 Q-8 17 29 -1 L38 -2 L34 3 L44 1 Q37 9 28 9 Q-4 21 -32 1Z","51203A");
                S("M-14 15 Q4 19 20 13","8FE7858F",1.5);
            }
            Pop();
        }
        void PortraitFace()
        {
            PortraitEye(-1,sheet.LeftEye);PortraitEye(1,sheet.RightEye);
            if(sheet.Station==6)return;
            if(p.Mouth>.055||p.Shy>.5){
                X(sheet.Mouth.X,sheet.Mouth.Y,0,sheet.EyeScale,sheet.EyeScale);
                E(0,0,31,15,"*FFFFF6F2/FFFFF6F2:0.68/00FFF7F3");
                Mouth();Pop();
            }
        }
        void PaintInterior()
        {
            if(p.OC){
                // Short-haired costumes use the reverse of the cape as a lining at the armhole.
                // The negative space between sleeves and hair stays open.
                P("M-47 -15 L49 -15 L76 94 L144 222 L-141 222 L-84 108Z","F9EBE6/FFFEFF/BEE1DE","855C65",1.2);
                return;
            }
            // Continuation of the back locks at either shoulder. Project the clean central
            // section of hair, avoiding the hands and hem visible in the rear model view.
            Rect back=sheet.Rear.Bounds;
            const string mask="M-165 -126 H165 Q212 -29 200 152 L160 176 L-162 175 L-201 151Z";
            const double sx=1.28,sy=1.36,dy=35;
            Clip(mask);
            X(0,0,0,sx,sy,back.Left+back.Width*.5,sheet.Y-dy);
            Texture(sheet.Rear);Pop(2);
        }
    }
}
