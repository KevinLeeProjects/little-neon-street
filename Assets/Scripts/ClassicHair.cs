using System;

namespace LittleNeonStreet
{
    sealed partial class ClassicOwner
    {
        // Keep the original artwork in slot zero. Saved style IDs are stable.
        // Generate once per atlas, then apply a color palette only during edits.
        readonly HairLayer[] cuts=new HairLayer[16];
        readonly uint[] palette=new uint[256];
        readonly byte[] hairMask=new byte[W*W];
        void PrepareHair(){
            for(int i=1;i<cuts.Length;i++)cuts[i]=new HairLayer(i);
            // Include anti-aliased edges and the original fringe between the brows.
            FillMask(hairMask,1,271,254,278,253,280,240,282,225,293,218,
                301,213,317,205,324,205,329,197,344,197,356,201,361,209,
                374,210,389,217,397,227,403,230,398,240,407,246,406,258,
                399,263,398,272,389,276,383,284,376,287,376,263,
                353,262,351,265,344,265,343,262,323,262,323,283,313,283,310,275,303,272,298,276,297,283,
                303,289,314,292,320,297,317,302,304,297,294,294,288,287,
                286,282,279,280,279,270,273,265);
        }

        void ReplaceHair(int cut,int hat){
            // Reconstruct the wall, forehead and edges of the ear before laying down
            // a single sprite. No old hair, including its highlights, is sampled here.
            for(int y=197;y<303;y++){
                uint wall=original[At(417,Math.Max(238,y))];
                for(int x=271;x<=407;x++){
                    int p=At(x,y);
                    if(hairMask[p]==0)continue;
                    art[p]=x<319&&y>=257?original[At(268,y)]:wall;
                    if(x>=388&&x<391)art[p]=Mix(wall,Ink,45);
                    int wire=222-(x-275)/5;
                    if(y<=wire+2)art[p]=y<wire-2?0xff60382f:0xff3b2126;
                    else if(y<=wire+4)art[p]=0xffd08a42;
                    else if(y<242)art[p]=Mix(wall,0xffe58c5c,(242-y)*3);
                }
            }
            // Face points slightly to camera right. Leave the actual eyes, cheek,
            // ear and lower face alone. Draw the same clean hairline for every tint.
            uint side=Mix(skin,0xffad4746,95),light=Mix(skin,Light,42);
            for(int y=218;y<=262;y++){
                int dy=262-y;
                int half=(int)Math.Sqrt(44*44-dy*dy);
                int a=338-half,b=338+half;
                for(int x=a;x<=b;x++){
                    if(y>=255&&x<317)continue;
                    int p=At(x,y);
                    if(hairMask[p]==0)continue;
                    int dist=Math.Min(x-a,b-x);
                    uint complexion=Mix(skin,light,(x-329)*7);
                    art[p]=dist<=2?Ink:Mix(side,complexion,System.Math.Min((dist-3)*33,(x-315)*27));
                }
            }
            for(int y=262;y<=265;y++)for(int x=343;x<=353;x++){
                if(hairMask[At(x,y)]!=0)art[At(x,y)]=Mix(skin,light,(x-329)*7);
            }
            Stroke(294,281,300,289,3,Ink);Stroke(300,289,307,292,3,Ink);
            Stroke(307,292,315,292,3,Ink);Stroke(314,292,319,298,3,Ink);
            // Connect the temple to the top of the ear.
            for(int y=259;y<=281;y++){
                int end=y<=269?380:379-(y-269)/5;
                for(int x=377;x<=end+2;x++)art[At(x,y)]=x>=end?Ink:side;
            }
            // Clear the full sideburn, including its antialiased bottom row.
            // Feather into intact cheek colors below the mask, never the wall.
            for(int x=308;x<=323;x++){
                uint cheek=art[At(Math.Max(313,x),285)];
                for(int y=255;y<=283;y++){
                    int p=At(x,y);
                    if(hairMask[p]==0)continue;
                    int shade=Math.Min(256,Math.Max(0,(320-x)*23));
                    int fade=Math.Min(256,Math.Max(0,(y-272)*26));
                    uint temple=Mix(skin,side,shade);
                    art[p]=fade==256?cheek:Mix(temple,cheek,fade);
                }
            }
            if(cut!=1){Stroke(324,256,331,253,3,low);Stroke(331,253,342,255,3,low);}
            Stroke(365,257,372,257,3,low);Stroke(372,257,378,260,3,low);

            SetPalette(hair);
            var sprite=cuts[cut].tones;
            for(int y=0;y<HairLayer.H;y++)for(int x=0;x<HairLayer.W;x++){
                int n=sprite[y*HairLayer.W+x];if(n==0)continue;
                int u=HairLayer.X+x*2,v=HairLayer.Y+y*2;
                // Tuck the crown and high bun into fitted hats. The ponytail
                // still emerges at the side, and a headband leaves the top free.
                if(hat>=1&&hat<=3&&v<219&&!(cut==6&&u<285&&v>=207))continue;
                Box(u,v,2,2,palette[n]);
            }
        }
        void SetPalette(uint dye){
            for(int i=1;i<=245;i++){
                palette[i]=i<110?Mix(0xff160f22,dye,(i-1)*256/109)
                    :Mix(dye,0xffffc48a,(i-110)*180/135);
            }
            palette[246]=Ink;palette[247]=0xffa24339;palette[248]=Gold;
        }
        // Reuse the silhouette on the smaller, front-facing avatar. The ears and
        // eyes stay in front, so the fringe never covers an expression.
        public void MiniHair(int cut,uint dye,uint[] pixels){
            if(cuts[cut]==null)PrepareHair();
            SetPalette(dye);
            var sprite=cuts[cut].tones;
            for(int y=0;y<31;y++)for(int x=0;x<32;x++){
                int u=(266+x*5-HairLayer.X)/2,v=(190+y*5-HairLayer.Y)/2;
                int tone=sprite[v*HairLayer.W+u];if(tone==0)continue;
                if(y>=14&&y<=22&&x>=9&&x<=22)continue;
                pixels[y*32+x]=palette[tone];
            }
        }

        // Shapes are quadratic paths in the prop's native coordinates, rasterized
        // on the same two-pixel grid as the vendor's face.
        sealed partial class HairLayer
        {
            public const int X=238,Y=162,W=96,H=96;
            public readonly byte[] tones=new byte[W*H];
            readonly float[] xs=new float[220],ys=new float[220],crossings=new float[220];
            void P(byte shade,int x,int y,params int[] curves){
                int count=1;xs[0]=x;ys[0]=y;
                for(int i=0;i<curves.Length;i+=4){
                    int cx=curves[i],cy=curves[i+1],ex=curves[i+2],ey=curves[i+3];
                    for(int j=1;j<=8;j++){
                        float t=j/8f,s=1-t;
                        xs[count]=s*s*x+2*t*s*cx+t*t*ex;
                        ys[count++]=s*s*y+2*t*s*cy+t*t*ey;
                    }
                    x=ex;y=ey;
                }
                for(int v=0;v<H;v++){
                    int n=0,line=Y+2*v+1;
                    for(int i=0,j=count-1;i<count;j=i++){
                        if((ys[i]>line)==(ys[j]>line))continue;
                        float c=xs[i]+(line-ys[i])*(xs[j]-xs[i])/(ys[j]-ys[i]);
                        int k=n++;
                        while(k>0&&crossings[k-1]>c){crossings[k]=crossings[k-1];k--;}
                        crossings[k]=c;
                    }
                    for(int j=0;j+1<n;j+=2){
                        int a=Math.Max(0,(int)Math.Ceiling((crossings[j]-X-1)/2));
                        int b=Math.Min(W,(int)Math.Ceiling((crossings[j+1]-X-1)/2));
                        for(int u=a;u<b;u++)tones[v*W+u]=shade;
                    }
                }
            }
            void Dot(byte tone,int x,int y,int rx,int ry){
                for(int j=0;j<H;j++){
                    int dy=Y+2*j+1-y;if(Math.Abs(dy)>ry)continue;
                    int half=(int)(rx*Math.Sqrt(1-dy*dy/(double)(ry*ry)));
                    for(int i=0;i<W;i++)if(Math.Abs(X+2*i+1-x)<=half)tones[j*W+i]=tone;
                }
            }
            // A two-tone tapered lock, curving from the part down to the tip.
            void Sweep(int x,int y,int cx,int cy,int ex,int ey,int w){
                P(22,x,y,cx-w,cy,ex,ey,cx+w,cy,x,y);
                P(108,x,y,cx-w+4,cy,ex,ey-3,cx+w-5,cy-4,x,y);
                P(142,x,y,cx-w+4,cy,ex,ey-4,cx-w/3,cy-1,x,y);
            }
            void Highlight(int x,int y,int w){
                P(162,x,y,x+w/2,y-5,x+w,y-4,x+w/2,y-1,x+2,y+3);
                Dot(211,x+w/3,y-1,3,2);
            }
            // The back of the head and sideburns. The ear sits in the cut-out.
            void Crown(){
                P(47,294,287,277,264,289,233,298,202,338,204,389,201,392,250,
                    391,271,379,282,383,257,367,239,343,222,322,249,
                    316,262,317,278,300,260,294,287);
                P(106,289,256,284,199,348,205,381,206,389,236,365,209,332,228,306,236,289,256);
                P(137,290,240,302,201,349,205,313,211,290,240);
                P(68,297,264,295,245,324,231,310,249,314,272,307,263,297,264);
                P(103,368,229,391,239,383,268,382,246,368,229);
            }
            void Fringe(){
                P(61,297,251,304,201,351,208,385,211,383,258,343,249,297,261);
                Sweep(324,212,302,226,310,263,22);
                Sweep(336,209,317,226,324,256,19);
                Sweep(345,208,328,222,338,251,21);
                Sweep(352,209,342,224,350,254,18);
                Sweep(362,210,356,226,363,251,17);
                Sweep(370,216,371,229,377,254,14);
                Highlight(300,235,14);Highlight(324,229,15);Highlight(344,228,9);Highlight(369,234,9);
            }
            void Curl(int x,int y,int r){
                Dot(15,x,y,r+1,r+1);Dot(66,x,y-1,r,r);
                Dot(116,x-2,y-3,r-2,r-3);
                P(53,x-3,y+3,x+6,y+6,x+6,y-3,x+10,y+6,x-3,y+3);
                Highlight(x-r/2,y-r/2,r-1);
            }
            void Curls(){
                for(int i=0;i<5;i++)Curl(302+i*17,224-(i<3?i:4-i)*7,15);
                Curl(292,242,15);Curl(293,259,12);Curl(385,244,13);Curl(380,229,13);
                Curl(309,235,14);Curl(328,229,16);Curl(354,227,16);
                Curl(371,239,12);Curl(314,249,12);Curl(334,243,13);Curl(352,245,11);
            }
            void Loose(bool longCut){
                int bottom=longCut?330:304;
                P(47,310,218,276,227,281,269,282,bottom-8,272,bottom,
                    293,bottom+7,313,bottom-3,305,278,314,247);
                P(92,297,222,276,250,277,bottom-3,294,bottom+4,300,bottom-4,281,255,307,225);
                P(48,373,220,401,228,399,273,397,bottom-9,405,bottom,
                    391,bottom+5,375,bottom-1,382,279,381,247);
                Sweep(379,227,399,253,longCut?393:383,bottom-2,18);
                Sweep(301,218,270,268,longCut?263:280,bottom+4,20);
                Sweep(311,225,290,273,longCut?296:304,bottom+3,19);
                if(longCut){
                    Sweep(300,219,257,275,283,340,23);
                    Sweep(383,232,402,297,380,325,14);
                    Sweep(337,209,316,253,295,279,22);
                    Sweep(345,207,319,243,310,272,20);
                    Sweep(350,210,372,210,384,266,19);
                    Highlight(295,244,16);Highlight(379,242,8);
                }else{
                    P(107,294,269,280,212,346,204,394,206,394,265,380,238,374,232,
                        343,247,311,246,306,266,294,269);
                    Sweep(348,210,349,239,311,252,24);
                    Sweep(340,207,325,245,292,257,24);
                    Sweep(357,210,365,238,335,245,18);
                    Highlight(294,235,17);Highlight(319,226,14);Highlight(341,225,9);
                }
            }
            void Tied(int cut){
                if(cut==5){
                    Dot(41,314,199,27,23);Dot(105,312,197,25,20);
                    Sweep(320,178,289,196,302,216,15);
                    Sweep(327,182,302,195,312,217,12);
                    Highlight(298,193,19);
                    P(247,291,214,306,203,331,204,313,214,295,221);
                    Dot(248,300,213,4,3);
                }else if(cut==6){
                    P(38,301,230,255,190,253,261,254,284,245,293,281,286,279,249,290,227,301,230);
                    Sweep(286,219,248,210,251,286,24);
                    Sweep(282,220,258,244,270,283,19);
                    Highlight(253,237,14);Dot(247,292,226,9,10);Dot(248,289,222,4,3);
                }else{
                    for(int i=0;i<6;i++){
                        int x=298-i*4,y=284+9*i;
                        Dot(21,x,y,11-i,10);
                        Sweep(x-9+i,y-9,x-7,y,x+2,y+8,9);
                        Sweep(x+9-i,y-9,x+7,y,x-2,y+8,9);
                        Dot(166,x-3,y-2,2,2);
                    }
                    Sweep(278,332,272,340,276,348,13);Dot(248,277,334,7,3);
                }
                P(88,296,259,270,233,323,211,351,195,373,224,321,222,296,259);
                Sweep(322,213,293,222,298,252,16);
                P(114,288,232,326,192,355,210,319,208,288,232);
                P(42,297,237,326,207,351,213,319,214,297,237);
                Highlight(305,216,17);Highlight(316,222,12);
                if(cut==5){
                    Sweep(344,211,316,210,313,269,16);
                    Sweep(354,214,372,223,381,252,13);
                }else if(cut==6){
                    Sweep(357,217,345,251,306,263,22);
                    Sweep(348,208,337,238,301,247,20);
                    Highlight(323,232,13);Sweep(367,217,381,224,380,254,12);
                }else{
                    Sweep(333,208,303,232,306,269,14);
                    Sweep(332,208,343,239,383,248,25);
                    Sweep(349,206,353,226,390,249,21);Highlight(352,225,13);
                }
            }
            public HairLayer(int cut){
                Crown();
                if(cut==1)Fringe();
                else if(cut==2)Curls();
                else if(cut==3||cut==4)Loose(cut==4);
                else if(cut<8)Tied(cut);
                else Seoul(cut);
                // Soft amber rim from the lantern above the vendor.
                for(int i=W+1;i<tones.Length-W-1;i++){
                    if(tones[i]==0||tones[i]>=246)continue;
                    int x=i%W,y=i/W;
                    if(tones[i-W]==0&&y<42)tones[i]=(byte)Math.Min(182,tones[i]+47);
                    else if(x>63&&tones[i+1]==0&&y<50)tones[i]=(byte)Math.Min(160,tones[i]+29);
                }
                for(int i=W+1;i<tones.Length-W-1;i++){
                    if(tones[i]==0&&(tones[i-1]>0&&tones[i-1]!=246||tones[i+1]>0||
                        tones[i-W]>0&&tones[i-W]!=246||tones[i+W]>0))tones[i]=246;
                }
            }
        }
    }
}
