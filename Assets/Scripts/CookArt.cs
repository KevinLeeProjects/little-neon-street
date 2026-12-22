using System;

namespace LittleNeonStreet
{
    // Native atlas coordinates. Separate head, chest, sleeves, forearms,
    // fingers, cookware and food are composed in depth order for every pose.
    sealed class CookArt
    {
        const int S=StartMenu.CartArtSize;
        public const int X=208,Y=164,Width=308,Height=272;
        public readonly uint[] Street=new uint[116*116];
        readonly uint[] still=new uint[Width*Height],wall=new uint[Width*Height];
        readonly uint[] head=new uint[192*164];
        readonly int[] canopy=new int[Width];
        const uint Ink=0xff22142a,Deep=0xff401e31,Glint=0xfffff1bf,Gold=0xffffbd44,
            Copper=0xffb25926,Iron=0xff474055,Steel=0xffa497a6;
        uint skin,shadow,light,cloth,fold,trim;
        bool pixel;
        int outfit;
        uint[] dst;
        static int At(int x,int y){return (y-Y)*Width+x-X;}
        static int Round(double n){return (int)Math.Round(n);}
        static double Clamp(double x){return Math.Max(0,Math.Min(1,x));}
        static double Smooth(double x){x=Clamp(x);return x*x*(3-2*x);}
        static double Ease(double t,double a,double b){return Smooth((t-a)/(b-a));}
        static int Lerp(int a,int b,double t){return a+Round((b-a)*t);}
        static uint Mix(uint a,uint b,int f){
            uint n=(uint)Math.Max(0,Math.Min(256,f)),m=256-n;
            return 0xff000000|((((a&0xff00ff)*m+(b&0xff00ff)*n)>>8)&0xff00ff)
                |((((a&0xff00)*m+(b&0xff00)*n)>>8)&0xff00);
        }
        public void Prepare(uint[] art,uint[] street,uint[] raw,ClassicOwner owner,bool classic,uint[] mini,int[] look,uint[][] dyes){
            pixel=!classic;outfit=look[5];
            skin=classic&&look[1]==1?0xffffc8a6:dyes[1][look[1]];
            shadow=Mix(skin,0xff902b42,111);light=Mix(skin,Glint,94);
            cloth=classic&&look[6]==7?0xff393657:dyes[6][look[6]];
            fold=Mix(cloth,Ink,117);trim=Mix(cloth,0xffffc98e,52);
            Array.Copy(street,Street,street.Length);
            for(int y=Y;y<Y+Height;y++){
                Array.Copy(art,y*S+X,still,(y-Y)*Width,Width);
                Array.Copy(raw,y*S+X,wall,(y-Y)*Width,Width);
            }
            for(int x=X;x<X+Width;x++)canopy[x-X]=owner.TrimAt(x);
            for(int y=162;y<326;y++)for(int x=238;x<430;x++){
                uint c=0;
                if(classic)c=owner.HeadPixel(x,y);
                else{
                    int i=x*116/S-46,j=y*116/S-35;
                    if((uint)i<32&&(uint)j<24)c=mini[j*32+i];
                }
                head[(y-162)*192+x-238]=c;
            }

            // Rebuild only the wall behind the painted pose. Keep the lamp
            // wire, the scalloped canopy, the trays and the counter intact.
            for(int y=Y;y<375;y++)for(int x=242;x<411;x++){
                int p=At(x,y);
                if(y<canopy[x-X]){wall[p]=still[p];continue;}
                bool body=y>=294&&x>=247&&x<=394&&y<365;
                if(x>=273&&x<=308&&y>=358&&y<=370)body=true;
                bool face=y<309&&x>=271&&x<=407&&y>=197;
                if(!body&&!face)continue;
                if(x>=396&&y<=225||x>=397&&y>=271)continue;
                if(x>=394&&y>309)continue;
                if(y>357&&x<273)continue;
                int edge=y-(338-(x-247)/5);
                uint c=Mix(0xffab7473,0xff91616b,(y-238)*2+(x-270)/3);
                if(edge<0){
                    if(x>=388&&x<391)c=Mix(c,Ink,50);
                    int wire=222-(x-275)/5;
                    if(y<wire+3)c=0xff422432;
                    else if(y<wire+5)c=0xffd5883d;
                    else if(y<262){
                        int r=(x-369)*(x-369)+(y-211)*(y-211);
                        c=r<68?Glint:r<117?Gold:Mix(c,0xffff8b41,Math.Max(0,174-r/4));
                        int glow=(x-266)*(x-266)+(y-239)*(y-239);
                        if(glow<520)c=raw[y*S+532-x];
                        if(x>=397)c=raw[y*S+x];
                    }
                }
                else c=edge<3?0xff52364b:Mix(0xff684457,0xff39243a,edge*6);
                if(y<322&&x<269)c=Mix(raw[y*S+242],c,(x-247)*12);
                if(y>=356&&x>=273&&x<=337)c=0xff492e3c;
                wall[p]=c;
            }
            // Fill the old spoon from the opposite side of the pan.
            for(int y=355;y<=396;y++){
                int center=303+(y-355)*3/5;
                for(int x=center-8;x<=center+8;x++){
                    int mirror=720-x;
                    wall[At(x,y)]=y<365?0xff492e3c:raw[y*S+mirror];
                }
            }
            for(int y=Y;y<Y+Height;y++)for(int x=X;x<X+Width;x++){
                if(y<canopy[x-X]||x<238||x>=430&&y<216)wall[At(x,y)]=still[At(x,y)];
            }
        }
        void CopyPlate(uint[] plate,uint[] surface){
            for(int y=0;y<Height;y++)Array.Copy(plate,y*Width,surface,(Y+y)*S+X,Width);
        }
        public void Restore(uint[] art){CopyPlate(still,art);}
        void Dot(int x,int y,uint c){
            if((uint)(x-X)<Width&&(uint)(y-Y)<Height)dst[y*S+x]=c;
        }
        void Bar(int x,int y,int w,int h,uint c){
            int l=Math.Max(X,x),r=Math.Min(X+Width,x+w);
            for(int j=Math.Max(Y,y);j<Math.Min(Y+Height,y+h);j++)
                for(int i=l;i<r;i++)dst[j*S+i]=c;
        }
        void Disc(int x,int y,int rx,int ry,uint c){
            for(int j=-ry;j<=ry;j++){
                int w=Round(rx*Math.Sqrt(Math.Max(0,1-j*j/(double)(ry*ry))));
                Bar(x-w,y+j,2*w+1,1,c);
            }
        }
        // A capsule with round ends. Rasterize a row or column per step.
        void Rod(int x,int y,int u,int v,int r,uint c){
            int dx=u-x,dy=v-y,n=Math.Max(Math.Abs(dx),Math.Abs(dy));
            if(n>0){
                int half=Round(r*Math.Sqrt(dx*dx+dy*dy)/n);
                if(Math.Abs(dx)>Math.Abs(dy)){
                    for(int j=0;j<=n;j++)Bar(x+j*dx/n,y+j*dy/n-half,1,2*half+1,c);
                }else for(int j=0;j<=n;j++)Bar(x+j*dx/n-half,y+j*dy/n,2*half+1,1,c);
            }
            if(r>0){Disc(x,y,r,r,c);Disc(u,v,r,r,c);}
        }
        void Head(int dx,int dy,double angle){
            // Rotate the complete customized head rigidly about the neck.
            int co=Round(1024*Math.Cos(angle)),si=Round(1024*Math.Sin(angle));
            for(int y=182;y<333;y++){
                int u=(334<<10)+(225-334-dx)*co+(y-298-dy)*si+512;
                int v=(298<<10)-(225-334-dx)*si+(y-298-dy)*co+512;
                for(int x=225;x<465;x++,u+=co,v-=si){
                    int a=(u>>10)-238,b=(v>>10)-162;
                    if((uint)a>=192||(uint)b>=164||y<canopy[x-X])continue;
                    uint c=head[b*192+a];if(c!=0)dst[y*S+x]=c;
                }
            }
        }
        void Torso(int dx,int dy){
            // Upper body follows the hands while the hips stay at the counter.
            for(int y=296;y<367;y++){
                int offset=dx*(367-y)/71;
                int sy=y-dy*(367-y)/71;
                int left=sy<306?315-(sy-296)*2:286;
                int right=sy<309?345+(sy-296):363;
                for(int x=left;x<=right;x++){
                    uint c=still[At(x,sy)];
                    if(!pixel&&sy>=361)c=still[At(x,359)];
                    if(!pixel&&x<=307&&sy>335)c=x<303?fold:cloth;
                    if(pixel&&(x<297||x>=373))c=cloth;
                    Dot(x+offset,y,c);
                }
            }
            Rod(327+dx,293+dy,332+dx,306+dy,9,shadow);
            Rod(331+dx,295+dy,335+dx,307+dy,6,skin);
        }

        void Arm(int sx,int sy,int hx,int hy,int side){
            // Solve shoulder -> elbow -> grip with an outward elbow bend.
            double vx=hx-sx,vy=hy-sy,dist=Math.Max(1,Math.Sqrt(vx*vx+vy*vy));
            double bend=Math.Sqrt(Math.Max(0,38*38-dist*dist*.25));
            int ex=Round((hx+sx)*.5+side*vy/dist*bend);
            int ey=Round((hy+sy)*.5-side*vx/dist*bend);
            ey=Math.Max(sy+4,ey);
            int cuffX=(ex*5+hx)/6,cuffY=(ey*5+hy)/6;
            Rod(sx,sy,ex,ey,16,Ink);Rod(ex,ey,cuffX,cuffY,15,Ink);
            Rod(sx,sy,ex,ey,13,fold);Rod(sx,sy-3,ex,ey-4,10,cloth);
            Rod(sx,sy-10,ex,ey-11,2,trim);
            if(outfit==3){
                Rod((sx+ex)/2-5,(sy+ey)/2-6,(sx+ex)/2+4,(sy+ey)/2+4,3,0xfff9dac6);
            }
            int nx=Round((hy-ey)*11/Math.Max(1.0,Math.Sqrt((hx-ex)*(hx-ex)+(hy-ey)*(hy-ey))));
            int ny=Round((ex-hx)*11/Math.Max(1.0,Math.Sqrt((hx-ex)*(hx-ex)+(hy-ey)*(hy-ey))));
            Rod(cuffX-nx,cuffY-ny,cuffX+nx,cuffY+ny,5,Ink);
            Rod(cuffX-nx,cuffY-ny-2,cuffX+nx,cuffY+ny-2,3,outfit==2?Glint:trim);
            Rod(cuffX,cuffY,hx,hy,11,Ink);
            Rod(cuffX,cuffY,hx,hy,9,shadow);
            Rod(cuffX,cuffY-3,hx,hy-3,6,skin);
            Rod(cuffX,cuffY-7,(cuffX+hx)/2,(cuffY+hy)/2-7,1,light);
        }
        void Grip(int x,int y,int side){
            Disc(x,y,13,12,Deep);
            Disc(x,y-1,11,10,shadow);
            Disc(x,y-4,10,7,skin);
            for(int i=0;i<3;i++){
                int a=x+side*(i*6-5),b=y+3-Math.Abs(i-1);
                Rod(a,b-2,a+side,b+5,3,shadow);
                Rod(a,b-3,a+side,b+3,2,skin);
            }
            Rod(x-side*8,y-4,x+side*2,y-7,4,skin);
            Rod(x-side*6,y-7,x+side*1,y-8,1,light);
        }
        void Rice(int x,int y,int slope){
            Rod(x-6,y+slope,x+6,y-slope,4,0xff9f2f15);
            Rod(x-5,y+slope-1,x+5,y-slope-1,3,0xffff7632);
            Rod(x-3,y+slope-3,x+5,y-slope-3,1,0xffffdc84);
        }
        void Cup(int x,int y,int dish,bool filled){
            for(int j=0;j<34;j++){
                int w=22-j/6;
                Bar(x-w,y+j,w*2,1,Deep);
                Bar(x-w+2,y+j,w*2-4,1,j<6||j>=24&&j<28?0xffef5450:0xfff6b99a);
                if(j>=6&&j<24)Bar(x-w+2,y+j,w+6,1,0xffffe7c6);
            }
            Disc(x,y+34,17,3,Deep);Disc(x,y+32,15,3,0xfff59777);
            Disc(x,y,23,8,Deep);Disc(x,y,21,6,0xffffecd0);
            Disc(x,y,18,4,filled?0xffcb381b:0xffb86c53);
            if(filled){
                if(dish==0){Rice(x-6,y-3,2);Rice(x+7,y-2,-1);Bar(x,y-8,4,3,0xff6cc23b);}
                if(dish==1)Skewer(x-7,y-50,11,36);
                if(dish==2){Disc(x,y-7,17,15,Deep);Disc(x,y-8,15,14,0xffdc7b22);Disc(x-2,y-10,11,10,Gold);}
            }
        }
        void Metal(int x,int y,int tx,int ty){
            Rod(x-6,y-5,tx,ty,5,Ink);
            Rod(x-6,y-5,tx,ty,3,0xff70617a);
            Rod(x-6,y-6,tx-1,ty-2,1,0xffffe6db);
        }
        void Steam(int x,int y,double p){
            for(int i=0;i<3;i++){
                double t=(p*2+i*.33)%1;
                int u=x-14+i*13+Round(4*Math.Sin(t*6+i)),v=y-Round(27*t);
                uint c=Mix(dst[v*S+u],Glint,Round((1-t)*159));
                Bar(u,v,3+i,2,c);Bar(u+2,v-3,3,2,c);
            }
        }
        void Skewer(int x,int y,int dx,int length){
            int endX=x+dx,endY=y+length;
            Rod(x,y,endX,endY,3,Deep);
            Rod(x,y,endX,endY,1,Gold);
            for(int i=0;i<4;i++){
                int v=length-3-i*9,u=x+v*dx/length;
                Rod(u-8,y+v+2,u+8,y+v-2,6,0xff74371f);
                Rod(u-7,y+v+2,u+7,y+v-2,4,i%2==0?0xffee8626:0xffffac3b);
                Rod(u-7,y+v-1,u+5,y+v-4,2,0xffffdc75);
                Bar(u+7,y+v-3,3,3,0xfffff1ba);
            }
        }
        void Griddle(int x,int y){
            Disc(x,y+7,81,27,Ink);Disc(x,y+5,79,25,0xff6b4960);
            Disc(x,y,81,27,Ink);Disc(x,y,79,25,Steel);
            Disc(x,y,76,23,Iron);Disc(x,y-1,70,20,0xff352538);
            for(int i=0;i<13;i++){
                int a=x-52+(i*31)%108,b=y-10+(i*13)%20;
                Bar(a,b,3+i%5,2,i%2==0?0xffc37432:0xff916042);
            }
        }
        void Pancake(int x,int y,double angle,bool browned){
            int height=Round(13*Math.Abs(Math.Cos(angle)));
            Disc(x,y,37,height+5,Deep);
            Disc(x,y,34,height+3,Copper);
            Disc(x,y-2,33,height+1,Gold);
            if(height<3)return;
            Disc(x,y-3,30,height-1,browned?0xffcd681a:0xffffdb7e);
            for(int i=0;i<12;i++){
                int a=x-21+i*17%42,b=y-3+(i*7%13-6)*height/12;
                Disc(a,b,3+i%4,1+i%2,i%3==0?0xffffe399:browned?0xff943e1e:0xffe49a39);
            }
        }
        void Scoop(double t,double reach){
            // Dip, drag through the sauce, lift and tip into a waiting cup.
            double load=Ease(t,.06,.30),lift=Ease(t,.30,.59),tip=Ease(t,.59,.76);
            int x=Lerp(325,361,load)+Round(27*lift-8*tip-45*Ease(t,.79,1));
            int y=388+Round(5*Math.Sin(load*Math.PI)-70*lift+17*tip+53*Ease(t,.78,1));
            int dx=Round(11*reach+5*Math.Sin(load*Math.PI)),dy=Round(8*load-11*lift+3*tip);
            int cx=396,cy=Lerp(363,345,reach);
            int hx=x-Round(24+27*lift-14*Ease(t,.78,1));
            int hy=y-Round(36-24*lift+15*Ease(t,.78,1));
            Arm(355+dx,325+dy,cx+15,cy+14,1);
            Torso(dx,dy);Head(dx+Round(4*load),dy,.12*reach-.07*lift);
            Cup(cx,cy,0,t>.68);
            Grip(cx+15,cy+14,-1);
            Arm(299+dx,319+dy,hx,hy,-1);
            Metal(hx,hy,x,y);
            Disc(x,y,18,7,Ink);Disc(x,y-1,16,5,Steel);Disc(x,y-3,14,4,Iron);
            if(t>.17&&t<.73){
                int slip=Round(10*tip);
                Disc(x+slip,y-4,15,5,0xffc33518);
                Rice(x-6+slip,y-7,2);Rice(x+6+slip,y-6,-2);
                Bar(x+slip,y-12,5,3,0xff85b92f);
                if(t>.38&&t<.60)Disc(x-4,y+8+Round(42*(t-.38)*4),2,4,0xfffc6c20);
                Steam(x,y-15,t);
            }
            if(t>.66&&t<.79){
                double fall=Ease(t,.66,.79);
                Rice(cx-4,Lerp(y-4,cy-5,fall*fall),4);
            }
            Grip(hx,hy,1);
        }
        void Odeng(double t,double reach){
            // Take the leftmost folded fish cake from the broth and drain it
            // before lowering it into the cup. The remaining sticks stay put.
            double grab=Ease(t,0,.22),up=Ease(t,.22,.48);
            double across=Ease(t,.41,.72),down=Ease(t,.70,.87);
            int dx=Round(15*reach-19*across),dy=Round(8*grab-11*up+6*down);
            int cx=393,cy=Lerp(367,348,reach);
            int stickX=428-Round(up+38*across);
            int stickY=292-Round(39*up-39*down-18*Ease(t,.82,1));
            int tilt=Round(17-13*up+5*across);
            if(t>=.22){
                for(int j=290;j<367;j++){
                    int a=427+(j-290)/3;
                    if(j<328)Bar(a-8,j,16,1,dst[j*S+a-11]);
                    else if(j<344)Bar(a-8,j,16,1,dst[j*S+a-12]);
                    else{int w=10-(j-344)/4;Bar(a-w,j,w*2,1,0xff9b5127);Bar(a-w+1,j,w,1,0xffe38a31);}
                }
            }
            int hx=Lerp(383,stickX+2,grab),hy=Lerp(349,stickY+7,grab);
            hx=Lerp(hx,393,Ease(t,.87,1));hy=Lerp(hy,347,Ease(t,.87,1));
            Torso(dx,dy);Head(dx+Round(4*reach-9*across),dy,.08*reach);
            Arm(356+dx,321+dy,hx,hy,1);
            Arm(296+dx,321+dy,cx-20,cy+12,-1);
            Cup(cx,cy,1,false);
            Grip(cx-17,cy+13,1);
            if(t>=.22){
                Skewer(stickX,stickY,tilt,Math.Min(70,cy-stickY+2));
                if(t>.34&&t<.59){
                    int d=Round((t-.34)*270);
                    Disc(stickX+tilt+4,stickY+72+d,2,4,Gold);
                }
                Steam(stickX+tilt,stickY+37,t);
            }
            Grip(hx,hy,-1);
        }
        void Hotteok(double t,double reach){
            const int cx=356,cy=386;
            double scoop=Ease(t,.04,.26),flip=Clamp((t-.32)/.38),press=Ease(t,.72,.85);
            int dx=Round(-9*reach+15*scoop),dy=Round(7*scoop-14*Math.Sin(flip*Math.PI)+4*press);
            int hx=Round(278+26*scoop-14*Math.Sin(flip*Math.PI));
            int hy=Round(329+25*scoop-37*Math.Sin(Math.Min(1,flip*1.6)*Math.PI)+7*press);
            int tx=Round(307+43*scoop-11*Math.Sin(flip*Math.PI)),ty=Round(346+36*scoop-37*Math.Sin(Math.Min(1,flip*1.6)*Math.PI)-17*press);
            Arm(356+dx,325+dy,409,356,1);
            Torso(dx,dy);Head(dx,dy,.07*reach-.15*Math.Sin(flip*Math.PI));
            Rod(397,369,421,344,8,Ink);
            Rod(397,369,421,344,5,Iron);
            Rod(403,360,420,343,2,Steel);
            Grip(408,358,-1);
            Griddle(cx,cy);
            Arm(294+dx,317+dy,hx,hy,-1);
            Metal(hx,hy,tx,ty);
            Disc(tx,ty,27,8,Ink);Disc(tx,ty-2,25,6,Steel);
            for(int i=-1;i<=1;i++)Bar(tx+i*8,ty-5,3,6,Iron);
            Grip(hx,hy,1);
            int arc=Round(4*flip*(1-flip)*70);
            Pancake(cx+Round(12*Math.Sin(2*flip*Math.PI)),cy-8-arc,Math.PI*flip,flip>.5);
            if(t>.77){
                Disc(tx,ty+1,24,7,Ink);Disc(tx,ty-1,22,6,Steel);
                Rod(tx-15,ty-3,tx+10,ty-3,1,Glint);
            }
            Steam(cx+20,cy-18,t);
        }
        void Serve(double t,double reach,int dish){
            int dx=Round(29*reach),x=380+Round(70*reach),y=331-Round(19*reach);
            Arm(354+dx,322,x-17,y+15,1);Torso(dx,1);
            Head(dx+4,Round(5*Math.Sin(t*6.28)),.06*reach);
            Arm(294+dx,320,300+dx,354,-1);Grip(300+dx,354,1);
            Cup(x,y,dish,true);Grip(x-17,y+14,1);
        }
        public void Draw(uint[] surface,int dish,double t,int served){
            dst=surface;
            CopyPlate(wall,dst);
            double reach=Ease(t,0,.23)*(1-Ease(t,.82,1));
            switch(dish){
                case 0:Scoop(t,reach);break;
                case 1:Odeng(t,reach);break;
                case 2:Hotteok(t,reach);break;
                default:Serve(t,reach,served);break;
            }
        }
    }
}
