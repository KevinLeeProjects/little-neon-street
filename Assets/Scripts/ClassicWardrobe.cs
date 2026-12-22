using System;

namespace LittleNeonStreet
{
    sealed partial class ClassicOwner
    {
        // Silhouette in the prop atlas. The neck, hands, pan and utensils are
        // foreground objects. Mark the bib and both straps separately.
        readonly byte[] garment=new byte[W*W];
        const int Left=244,Span=156,Shoulder=294,Height=76;
        readonly uint[] underlay=new uint[Span*Height];
        readonly uint[] trim=new uint[192*52];
        readonly int[] edge=new int[192],streetEdge=new int[36];
        bool changedShirt;
        void PrepareWardrobe(){
            FillMask(garment,1,250,348,250,334,253,326,260,320,267,316,275,315,287,309,
                296,306,305,305,315,300,321,300,322,305,337,318,341,320,342,306,
                350,309,358,313,364,318,370,325,379,338,386,345,390,354,382,352,
                378,353,372,357,369,363,337,363,316,366,308,359,305,347,300,342,
                288,337,276,331,272,329,266,330,260,335,257,342,257,350,254,352);
            FillMask(garment,2,306,306,312,303,317,314,321,336,349,336,348,310,
                354,313,357,333,360,345,360,363,335,363,316,366,308,359,309,339,310,325);
            // Trace the scalloped valance, including its dark bottom seam.
            // Its two render resolutions use the same contour.
            int[] points={238,212,249,211,260,206,269,197,276,203,286,206,
                296,206,305,203,312,198,317,189,323,194,331,196,341,196,
                351,193,358,188,364,180,374,186,385,188,395,187,409,179,430,177};
            for(int k=2;k<points.Length;k+=2){
                int x0=points[k-2],x1=points[k];
                for(int x=x0;x<x1;x++)edge[x-238]=points[k-1]+(points[k+1]-points[k-1])*(x-x0)/(x1-x0);
            }
            for(int x=43;x<79;x++){
                int limit=0;
                for(int u=x*627/116;u<(x+1)*627/116;u++)
                    limit=Math.Max(limit,edge[Math.Max(0,u-238)]);
                streetEdge[x-43]=(limit*116+626)/627;
            }
        }
        public bool UnderTrim(int x,int y){return y<streetEdge[x-43];}
        void Canopy(bool restore){
            // Keep the actual dyed fabric in front of the character.
            for(int y=162;y<214;y++){
                int p=At(238,y),dest=(y-162)*192;
                if(!restore)Array.Copy(art,p,trim,dest,192);
                else for(int i=0;i<192;i++){
                    int depth=y-edge[i];
                    if(depth<0)art[p+i]=trim[dest+i];
                    else if(depth<5&&art[p+i]!=trim[dest+i])
                        art[p+i]=Mix(art[p+i],Ink,194-depth*36);
                }
            }
        }
        void Clothes(int cut,bool apron){
            changedShirt=cut!=0||!apron;
            if(!changedShirt)return;
            for(int y=Shoulder;y<Shoulder+Height;y++)
                Array.Copy(art,At(Left,y),underlay,(y-Shoulder)*Span,Span);

            uint seam=Mix(fold,Ink,145),lit=Mix(top,Light,46);
            uint white=0xffffebce,shadow=0xffc18889;
            for(int y=300;y<367;y++)for(int x=249;x<391;x++){
                int p=At(x,y);
                if(garment[p]==0)continue;
                // Light from upper left, with deep folds under each sleeve.
                int light=215-(y-315)*2+Math.Min(35,(x-313)/2);
                if(x<301)light=220-(y-314)*3-Math.Abs(x-282)*2;
                if(x>=358)light=190-(x-358)*3-(y-320)*2;
                uint cloth=top;
                if(cut==3){
                    int row=y+(x<303?(294-x)/3:x>360?(x-360)/3:Math.Abs(x-333)/9);
                    if(row%18<8)cloth=white;
                }
                art[p]=Mix(Mix(Ink,cloth,75),cloth,light);
            }
            // Shoulder light, underarm creases and turned cuffs.
            Stroke(260,322,287,310,4,lit);Stroke(285,310,305,307,3,lit);
            Stroke(354,313,369,327,3,hem);
            Stroke(298,316,303,328,3,fold);Stroke(303,328,298,343,5,seam);
            Stroke(299,332,288,340,3,fold);Stroke(363,325,361,344,4,seam);
            Stroke(361,344,364,360,3,fold);
            Stroke(308,358,321,351,3,fold);Stroke(312,359,332,356,2,lit);
            Stroke(356,349,355,361,3,fold);
            uint cuff=cut==2||cut==3?seam:fold;
            Stroke(253,342,263,327,13,cuff);Stroke(263,327,275,326,13,cuff);
            Stroke(275,326,287,334,12,cuff);
            Stroke(252,335,261,322,3,lit);Stroke(261,322,275,320,3,lit);
            Stroke(275,320,289,329,3,lit);
            Stroke(365,357,377,347,13,cuff);Stroke(377,347,386,348,12,cuff);
            Stroke(362,353,374,342,3,lit);Stroke(374,342,384,342,3,lit);
            if(cut==0){
                // Exposed button placket when the original apron is removed.
                Stroke(339,321,339,364,6,seam);Stroke(337,324,337,363,3,lit);
                Stroke(315,305,320,324,11,fold);Stroke(320,324,330,316,9,fold);
                Stroke(312,304,320,326,3,lit);Stroke(320,326,330,317,3,lit);
                Stroke(342,316,351,322,8,fold);Stroke(342,314,351,322,3,lit);
                for(int i=0;i<3;i++)Oval(339,330+12*i,2,2,hem);
            }else if(cut==1){
                // Folded hood, drawstrings, metal tips and kangaroo pocket.
                Stroke(288,311,307,306,19,seam);Stroke(307,306,332,325,19,seam);
                Stroke(288,310,307,305,14,top);Stroke(307,305,332,324,14,top);
                Stroke(291,311,303,311,4,fold);Stroke(303,311,323,324,4,fold);
                Stroke(303,302,331,323,4,hem);Stroke(351,310,337,327,12,seam);
                Stroke(351,310,337,325,8,top);Stroke(351,308,338,323,3,hem);
                Stroke(315,364,320,355,3,fold);Stroke(320,355,349,355,3,fold);
                Stroke(349,355,354,363,3,fold);
                for(int i=0;i<2;i++){
                    int a=325+i*19,b=a+(i==0?-3:2),end=349-i*5;
                    Oval(a,329,4,4,seam);Stroke(a,329,b,end,3,white);Box(b-2,end,4,5,Gold);
                }
            }else if(cut==2){
                // Open varsity jacket, cream tee, ribbed trim and chest patch.
                for(int y=300;y<=365;y++){
                    int a=304+(y-300)/3,b=352-(y-300)/10;
                    Box(a,y,b-a,1,y<328?shadow:white);
                    Box(a-5,y,7,1,seam);Box(a-3,y,2,1,hem);
                    Box(b-2,y,6,1,seam);Box(b-1,y,2,1,hem);
                }
                Stroke(312,311,330,327,4,fold);Stroke(330,327,345,328,4,fold);
                Stroke(302,306,315,327,11,seam);Stroke(301,307,315,327,3,white);
                Stroke(351,311,350,326,9,seam);Stroke(351,311,350,325,2,white);
                Stroke(257,336,267,326,3,white);Stroke(267,326,277,327,3,white);
                Stroke(365,357,379,346,3,white);
                for(int i=0;i<3;i++)Oval(312+4*i,333+12*i,2,2,Gold);
                Oval(357,335,6,6,seam);Oval(357,334,4,4,Gold);Box(355,331,4,3,Light);
            }else if(cut==3){
                Stroke(311,303,323,320,10,seam);Stroke(323,320,335,325,10,seam);
                Stroke(335,325,346,321,10,seam);Stroke(346,321,347,311,9,seam);
                Stroke(311,303,324,319,4,top);Stroke(324,319,338,324,4,top);
                Stroke(338,324,347,318,4,top);
            }else{
                // Mandarin collar and double-breasted chef coat.
                Stroke(313,303,333,322,15,seam);Stroke(313,301,333,320,11,lit);
                Stroke(315,299,334,317,3,white);
                Stroke(348,308,321,331,11,seam);Stroke(348,306,321,329,7,lit);
                Stroke(321,333,321,364,4,seam);Stroke(324,330,324,363,2,hem);
                for(int i=0;i<2;i++)for(int j=0;j<3;j++){
                    int x=330+18*i,y=333+11*j;
                    Oval(x,y,3,3,Ink);Box(x-1,y-2,3,2,Gold);
                }
                Stroke(257,332,265,325,3,white);Stroke(265,325,276,326,3,white);
                Stroke(276,326,284,332,3,white);Stroke(366,355,380,345,3,white);
            }
            // Clip all styling to the shirt, preserving only the chosen leather
            // layer above it. The old collar and placket never show underneath.
            for(int y=Shoulder;y<Shoulder+Height;y++)for(int x=Left;x<Left+Span;x++){
                int p=At(x,y);
                if(garment[p]==0||(apron&&garment[p]==2))
                    art[p]=underlay[(y-Shoulder)*Span+x-Left];
            }
        }

        void Hat(int cut){
            if(cut==0)return;
            // The face turns toward camera right. The band wraps down behind
            // the near ear and rises over the brows, following the hairline.
            const uint cream=0xffffefd5,shade=0xffd49a94,white=0xfffff9eb;
            if(cut==3){
                for(int pass=0;pass<3;pass++){
                    uint color=pass==0?Ink:pass==1?shade:cream;
                    int shrink=pass==0?0:pass==1?3:5;
                    int dy=pass==2?-4:0;
                    Oval(306,218+dy,25-shrink,19-shrink,color);
                    Oval(335,211+dy,30-shrink,22-shrink,color);
                    Oval(366,213+dy,26-shrink,20-shrink,color);
                }
                Stroke(314,214,320,225,4,shade);Stroke(353,219,356,207,4,shade);
                Stroke(374,217,379,209,3,shade);
                Stroke(298,215,305,210,4,white);Stroke(360,203,367,201,4,white);
            }else if(cut!=4){
                for(int y=201;y<=267;y++)Array.Copy(art,At(Left,y),underlay,(y-201)*Span,Span);
                Oval(337,229,56,36,Ink);Oval(337,229,53,33,fold);
                Oval(342,227,48,31,top);
                // Cut back the lower arc below the band in the pass below.
                Stroke(303,230,317,204,3,fold);Stroke(317,204,334,197,3,hem);
                Stroke(347,196,357,210,3,fold);Stroke(357,210,359,228,3,fold);
            }
            int a=cut==3?291:280,b=cut==3?385:394;
            for(int x=a;x<=b;x++){
                int d=x-351,curve=d*d/335;
                int bottom=(cut==4?243:cut==3?240:236)+curve;
                int height=cut==1?19:cut==2?12:cut==3?17:11;
                int start=bottom-height;
                if(cut==1||cut==2){
                    for(int y=bottom+1;y<=267;y++)art[At(x,y)]=underlay[(y-201)*Span+x-Left];
                }
                Box(x,start,1,height+1,Ink);
                if(x<a+3||x>b-3)continue;
                uint baseTone=cut==3?cream:cut==1?fold:top;
                if(x<312)baseTone=Mix(baseTone,cut==3?shade:Ink,(312-x)*4);
                Box(x,start+2,1,height-4,baseTone);
                Box(x,start+2,1,2,cut==3?shade:hem);
                if(cut==1&&x%7<4)Box(x,start+5,1,11,top);
                if(cut==3)Box(x,bottom-5,1,3,shade);
            }
            if(cut==1){
                Box(303,227,14,13,Ink);Box(305,228,10,10,cream);Box(308,231,5,4,Gold);
            }else if(cut==2){
                // Short curved bill with a dark underside.
                for(int x=322;x<408;x++){
                    int dx=x-366,y=227+dx*dx/235;
                    int h=Math.Min(13,Math.Min((x-322)*2,(408-x)*2));
                    Box(x,y,1,h,Ink);
                    if(h>6){Box(x,y+2,1,h-6,top);Box(x,y+2,1,2,hem);}
                }
                Oval(344,214,9,9,fold);Oval(344,213,7,7,cream);Oval(344,213,4,4,Gold);
            }else if(cut==4){
                Stroke(285,249,268,269,9,Ink);Stroke(285,249,268,266,5,fold);
                Stroke(284,249,262,253,8,Ink);Stroke(284,249,264,253,5,top);
                Oval(285,249,8,7,Ink);Oval(285,249,6,5,top);Box(282,246,5,3,hem);
            }
        }
    }
}
