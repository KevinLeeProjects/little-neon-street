using System;

namespace LittleNeonStreet
{
    // Native coordinates of the little cook in the 627 px prop atlas.
    // Build a material map once. Only the small portrait is recomposed on edits.
    sealed partial class ClassicOwner
    {
        const int X=166,Y=120,W=320;
        const uint Ink=0xff221323,Light=0xffffefce,Gold=0xffffbc4e;
        readonly uint[] original=new uint[W*W],art=new uint[W*W];
        readonly byte[] region=new byte[W*W];
        public readonly uint[] Portrait=new uint[188*188],Badge=new uint[32*25];
        uint hair,low,glint,top,fold,hem,skin;
        bool replacedHair;
        static int At(int x,int y){return (y-Y)*W+x-X;}
        public void Read(byte[] bytes,int offset){
            Buffer.BlockCopy(bytes,offset,original,0,original.Length*4);
            PrepareHair();PrepareWardrobe();PrepareOutline();
            // Separate channels for the forearms, face, hair, shirt and leather.
            Mask(1,295,276,303,269,317,269,324,254,340,247,356,242,368,237,380,250,378,285,373,295,356,306,339,304,339,322,317,311,316,295,298,291);
            Mask(1,256,342,261,331,273,327,305,344,309,364,300,370,279,365,276,356,259,354);
            Mask(1,368,364,374,354,384,353,395,366);
            Mask(1,397,364,405,356,421,361,425,376);
            Mask(3,275,257,282,257,288,230,303,220,322,208,330,198,350,201,362,214,379,218,400,241,395,244,406,253,397,261,384,277,378,282,376,255,365,242,360,257,345,264,345,247,334,256,323,264,318,281,306,270,296,275,298,286,311,293,315,302,293,291,285,274);
            Mask(6,249,348,252,324,270,313,308,302,318,300,341,319,340,305,356,309,369,321,391,352,392,357,378,351,365,365,309,364,304,344,272,327,260,331,255,354);
            Mask(7,306,305,315,303,321,335,348,335,349,311,355,312,360,363,309,365);
            for(int i=0;i<region.Length;i++){
                uint c=original[i];
                int r=(int)(c>>16)&255,g=(int)(c>>8)&255,b=(int)c&255;
                if((region[i]==1&&(r<90||g<r/3||b>g+30))||
                   (region[i]==3&&(r>g+36||g>b+5||r>205))||
                   (region[i]==6&&(b<r||r>122))||
                   (region[i]==7&&(r<g+14||g<b-10||r>230)))region[i]=0;
            }
        }
        void Mask(byte value,params int[] xy){FillMask(region,value,xy);}
        static void FillMask(byte[] target,byte value,params int[] xy){
            int a=xy[0],b=xy[0],c=xy[1],d=xy[1];
            for(int i=2;i<xy.Length;i+=2){
                a=Math.Min(a,xy[i]);b=Math.Max(b,xy[i]);c=Math.Min(c,xy[i+1]);d=Math.Max(d,xy[i+1]);
            }
            for(int y=c;y<=d;y++)for(int x=a;x<=b;x++){
                bool inside=false;
                for(int i=0,j=xy.Length-2;i<xy.Length;j=i,i+=2){
                    int yi=xy[i+1],yj=xy[j+1];
                    if((yi>y)!=(yj>y)&&x<xy[i]+(xy[j]-xy[i])*(y-yi)/(yj-yi))inside=!inside;
                }
                if(inside)target[At(x,y)]=value;
            }
        }
        static uint Mix(uint a,uint b,int n){
            uint f=(uint)Math.Max(0,Math.Min(256,n)),r=256-f;
            return 0xff000000|((((a&0xff00ff)*r+(b&0xff00ff)*f)>>8)&0xff00ff)
                             |((((a&0xff00)*r+(b&0xff00)*f)>>8)&0xff00);
        }
        static uint Tint(uint c,uint dye,int mid){
            int r=(int)(c>>16)&255,g=(int)(c>>8)&255,b=(int)c&255;
            int l=(r+g*2+b)/4;
            if(l<19)return c;
            return l<mid?Mix(Ink,dye,(l-18)*256/(mid-18)):Mix(dye,0xffffdca8,(l-mid)*190/(255-mid));
        }
        public void Build(int[] look,uint[][] dyes,uint awning,bool apron){
            skin=dyes[1][look[1]];hair=dyes[3][look[3]];
            low=Mix(hair,Ink,140);glint=Mix(hair,0xfff5aa91,70);
            top=look[6]==7?0xff353457:dyes[6][look[6]];fold=Mix(top,Ink,140);hem=Mix(top,Light,100);
            Array.Copy(original,art,art.Length);
            // The preview includes the awning. The street keeps its own cart art.
            if(awning!=0)for(int y=120;y<211;y++)for(int x=X;x<X+W;x++){
                int p=At(x,y);uint c=art[p];
                int r=(int)(c>>16)&255,g=(int)(c>>8)&255,b=(int)c&255;
                if(y>238-x/6||r<70||r-g<39||b>r*.85f||g>b+34)continue;
                art[p]=Tint(c,awning,185);
            }
            for(int i=0;i<region.Length;i++){
                int m=region[i];if(m==0)continue;
                uint c=original[i];
                if(m==1&&look[1]!=1){
                    int g=(int)(c>>8)&255;
                    art[i]=g<199?Mix(0xff54172b,skin,g*256/199):Mix(skin,Light,(g-199)*3);
                }
                if(m==3&&look[2]==0&&look[3]!=0)art[i]=Tint(c,hair,62);
                if(m==6&&look[6]!=7)art[i]=Tint(c,top,71);
                if(m==7&&look[7]!=5)art[i]=Tint(c,dyes[7][look[7]],116);
            }
            Clothes(look[5],apron);
            bool foreground=look[2]!=0||look[9]!=0;
            if(foreground)Canopy(false);
            replacedHair=look[2]!=0;
            Array.Clear(facePixels,0,facePixels.Length);markingFace=true;
            if(replacedHair)ReplaceHair(look[2],look[9]);
            Face(look[4],look[8]);Hat(look[9]);
            markingFace=false;
            if(foreground)Canopy(true);
            for(int y=0;y<188;y++)for(int x=0;x<188;x++){
                int p=(y*W/188)*W+x*W/188;
                Portrait[y*188+x]=Mix(Mix(art[p],art[p+1],128),Mix(art[p+W],art[p+W+1],128),128);
            }
            for(int y=0;y<25;y++)for(int x=0;x<32;x++){
                int p=At(258+x*5,174+y*6);
                Badge[y*32+x]=Mix(art[p],art[p+W+1],128);
            }
        }
        // Apply a box filter only where art changed. Untouched cart pixels stay
        // byte-identical to the original, including the trim of the chosen awning.
        public void Dress(uint[][] surfaces){
            for(int y=28;y<70;y++)for(int x=43;x<79;x++){
                if(UnderTrim(x,y))continue;
                int r=0,g=0,b=0,n=0;
                int x0=x*627/116,y0=y*627/116;
                int x1=(x+1)*627/116,y1=(y+1)*627/116;
                // Rebuild whole filter cells around the old silhouette. Blending
                // over the downscaled vendor here would reintroduce old bangs.
                bool whole=false;
                if(changedShirt&&y0>=294&&y0<367)
                    for(int v=y0;v<y1&&!whole;v++)for(int u=x0;u<x1;u++)
                        if(garment[At(u,v)]!=0){whole=true;break;}
                if(!whole&&replacedHair&&x0>=264&&x0<=412&&y0>=194&&y0<=304)
                    for(int v=y0;v<y1&&!whole;v++)for(int u=x0;u<x1;u++)
                        if(hairMask[At(u,v)]!=0){whole=true;break;}
                for(int v=y0;v<y1;v++)for(int u=x0;u<x1;u++){
                    int p=At(u,v);
                    if(!whole&&art[p]==original[p])continue;
                    uint c=art[p];r+=(int)(c>>16)&255;g+=(int)(c>>8)&255;b+=(int)c&255;n++;
                }
                if(n==0)continue;
                uint col=0xff000000|(uint)(r/n<<16|g/n<<8|b/n);
                int i=y*116+x;
                for(int k=0;k<4;k++)surfaces[k][i]=whole?col:Mix(surfaces[k][i],col,n*10);
            }
        }
        // Layer details use the same warm edge light and dark outlines as the apron.
        void Box(int x,int y,int w,int h,uint c){
            for(int j=0;j<h;j++){
                int p=At(x,y+j);
                for(int i=0;i<w;i++){art[p+i]=c;if(markingFace)facePixels[p+i]=1;}
            }
        }
        void Oval(int x,int y,int rx,int ry,uint c){
            for(int dy=-ry;dy<=ry;dy+=2){
                int w=(int)(rx*Math.Sqrt(1-dy*dy/(double)(ry*ry)));
                Box(x-w,y+dy,w*2+1,2,c);
            }
        }
        void Stroke(int x,int y,int u,int v,int w,uint col){
            int steps=Math.Max(1,Math.Max(Math.Abs(u-x),Math.Abs(v-y))/2);
            for(int i=0;i<=steps;i++)Box(x+(u-x)*i/steps-w/2,y+(v-y)*i/steps-w/2,w,w,col);
        }
        void Eye(int x,int y,int w,bool serious){
            Oval(x,y,w+3,8,skin);Oval(x,y,w,5,Light);Oval(x+2,y,4,6,Ink);
            Box(x,y-3,3,3,Light);Stroke(x-w,y-5,x+w,y-(serious?2:5),3,Ink);
        }
        void Face(int mood,int item){
            if(mood!=0){
                Eye(334,270,9,mood==2);
                if(mood!=3)Eye(367,273,7,mood==2);
                Oval(350,289,12,9,skin);
                if(mood==2)Stroke(346,289,355,289,3,Ink);
                else{Stroke(343,287,350,291,3,Ink);Stroke(350,291,357,288,3,Ink);}
            }
            if(item==1||item==2){
                for(int i=0;i<2;i++){
                    int x=i==0?334:368,y=i==0?259:262,w=i==0?15:12;
                    for(int j=-11;j<=11;j++){
                        int u=(int)(w*Math.Sqrt(1-j*j/121.0));
                        if(item==2||Math.Abs(j)>8)Box(x-u,y,2*u+1,1,Ink);
                        else{Box(x-u,y,3,1,Ink);Box(x+u-2,y,3,1,Ink);}
                        y++;
                    }
                }
                Stroke(306,267,320,269,3,Ink);Stroke(348,270,357,271,3,Ink);
                if(item==2){Stroke(325,269,333,264,3,glint);Stroke(362,272,368,268,3,glint);}
            }
            if(item==3)for(int i=0;i<3;i++){Box(322+5*i,277+3*(i%2),2,2,0xff963e3d);Box(361+5*i,280+3*(i%2),2,2,0xff963e3d);}
            if(item==4){Oval(304,292,5,6,Ink);Oval(304,292,3,5,Gold);Box(302,288,3,3,Light);Oval(304,301,3,4,Gold);}
            if(item==5){
                Stroke(315,287,336,300,6,low);Stroke(335,300,358,305,6,low);Stroke(358,305,373,293,5,hair);
                Stroke(341,300,356,301,3,hair);
            }
            if(item==6){
                Stroke(295,267,298,240,8,Ink);Stroke(298,240,317,218,7,Ink);Stroke(298,240,317,218,3,hem);
                Oval(300,272,15,19,Ink);Oval(299,271,12,16,top);Oval(297,271,8,12,fold);Box(295,264,3,8,hem);
            }
        }

    }
}
