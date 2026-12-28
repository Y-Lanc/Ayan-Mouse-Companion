using System;

namespace Ayan.Baking
{
    internal partial class Art
    {
        internal Pose p;
        internal void Mouth()
        {
            const string lip="B04758";
            if(p.Mouth>.055){
                X(0,-1,0,1+.15*p.Joy,Math.Max(.17,p.Mouth));
                P("M-17 -4 Q-9 1 0 -4 Q8 0 17 -4 C14 20 0 24 -9 15 Q-15 9 -17 -4Z","852F51/D65C73/FF9293",lip,2.3);
                P("M-11 10 Q1 2 10 10 Q1 24 -11 10Z","FFA5AB");
                P("M6 -1 L12 -2 L9 4Z","FFFFF9");Pop();
            }else if(p.Shy>.5)S("M-12 -1 Q-1 8 12 -1",lip,2.1);
            else S("M-16 -2 Q-10 6 0 -1 Q10 6 16 -2",lip,2.15);
        }
    }
}
