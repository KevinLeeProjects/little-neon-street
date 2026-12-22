using System;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        const int MapW=1536, MapH=896, CX=768, CY=423;
        readonly float[] steps={.84f,1f,1.25f,1.5f,2f};
        readonly int[] columns=new int[W];
        readonly int[] size=new int[4];
        readonly uint[][] props=new uint[4][];
        readonly uint[][] carts=new uint[4][];
        readonly string[] locations={"","SUNSET SNACK BAR","NIGHT MART","PIXEL CAT PC","EXIT 3","ROOFTOP FLATS"};
        readonly string[] lines={
            "Rice cakes simmer under the lanterns.",
            "Grandma Yun makes her broth at dawn.",
            "The night crew buys ice here before work.",
            "The last match ends after the last train.",
            "The evening crowd arrives from this exit.",
            "Basil and chilies grow on the roof."};
        readonly string[] progress={"EXPLORE  0/4","EXPLORE  1/4","EXPLORE  2/4","EXPLORE  3/4","BLOCK SEEN  4/4"};
        uint[] pavement;
        float camX,camY,left,top,scale,ambient,previous;
        int zoom,px,py,downX,downY,place=-1;
        bool editing,pressedInWorld,dragged,paused,hidden;
        public int Seen;
        public int Place {get{return place;}}
        public int ZoomLevel {get{return zoom;}}
        public void LoadBlock(byte[] data)
        {
            pavement=new uint[MapW*MapH];
            int p=pavement.Length*4;
            Buffer.BlockCopy(data,0,pavement,0,p);
            for(int i=0;i<4;i++){
                int w=BitConverter.ToInt32(data,p);p+=4;
                size[i]=w;props[i]=new uint[w*w];
                Buffer.BlockCopy(data,p,props[i],0,w*w*4);
                p+=w*w*4;
            }
            illustration.Read(data,p);
            ReadCounterArt(data,p+320*320*4);
            carts[0]=(uint[])props[0].Clone();
            for(int n=1;n<4;n++){
                uint[] img=carts[n]=(uint[])props[0].Clone();
                for(int j=0;j<size[0]*40;j++)img[j]=DyeCanopy(img[j],paint[n]);
            }
            for(int k=0;k<4;k++)cleanCarts[k]=(uint[])carts[k].Clone();
            RefreshOwner();
            for(int k=0;k<lines.Length;k++)lines[k]=lines[k].ToUpperInvariant();
        }
        static uint DyeCanopy(uint c,uint color){
            int r=(int)(c>>16)&255,g=(int)(c>>8)&255,b=(int)c&255;
            // Keep the cream stripes and tint only the red fabric at the seams.
            if(r<70||r-g<=72||b>r*.85f||g>b+34)return c;
            uint light=(uint)(r-20);
            uint dye=(((color&0xff00ff)*light>>8)&0xff00ff)|(((color&0xff00)*light>>8)&0xff00);
            uint a=(uint)Math.Min(256,(r-g-72)*6),f=256-a;
            uint rb=(((c&0xff00ff)*f+(dye&0xff00ff)*a)>>8)&0xff00ff;
            uint green=(((c&0xff00)*f+(dye&0xff00)*a)>>8)&0xff00;
            return (c&0xff000000)|rb|green;
        }
        void EnterWorld(){
            editing=pressedInWorld=paused=hidden=false;
            previous=-1;home=0;Show(Page.World);Recenter();
        }
        public void EditCart(){if(Current==Page.World&&!shop.Closed&&!Practicing&&!Delivering&&!ReadingPanel){SetTab(0);editing=true;Show(Page.Cart);}}
        public void TogglePause(){if(!Practicing&&!Delivering&&!ReadingPanel)paused=!paused;}
        public void HideInterface(){if(!shop.Closed&&!Practicing&&!Delivering&&!ReadingPanel){SetTab(0);hidden=!hidden;place=-1;}}
        public void Recenter(){
            camX=CX;camY=CY;zoom=1;place=-1;ClampView();
        }
        static int FloorY(int x){return 408-(int)Math.Round((x-CX)*.215);}
        void ClampView(){
            scale=steps[zoom];
            float limit=484-320/scale;
            camX=Math.Max(CX-limit,Math.Min(CX+limit,camX));
            float middle=FloorY((int)camX)+15;
            camY=Math.Max(middle-87,Math.Min(middle+84,camY));
            left=(float)Math.Round(camX-320/scale);top=(float)Math.Round(camY-180/scale);
            for(int i=0;i<W;i++)columns[i]=(int)(left+i/scale);
        }
        public void Pan(float x,float y,float seconds){
            if(Current!=Page.World||Practicing||ReadingPanel||tab!=0||(x==0&&y==0))return;
            float speed=230*Math.Min(.1f,seconds)/scale;
            camX+=x*speed;camY+=y*speed;ClampView();
        }
        public void Zoom(int delta,int x=320,int y=180){
            if(tab!=0||Practicing||ReadingPanel)return;
            int z=Math.Max(0,Math.Min(steps.Length-1,zoom+Math.Sign(delta)));
            if(z==zoom)return;
            float shift=1/scale-1/steps[z];zoom=z;
            camX+=(x-320)*shift;camY+=(y-180)*shift;ClampView();
        }
        int SX(int x){return (int)Math.Round((x-left)*scale);}
        int SY(int y){return (int)Math.Round((y-top)*scale);}
        public void WorldPointer(int x,int y,bool down,bool held,int wheel){
            if(Current!=Page.World)return;
            bool inside=x>=0&&x<W&&y>=0&&y<H;
            if(inside&&wheel!=0)Zoom(wheel,x,y);
            if(inside&&down){pressedInWorld=true;dragged=false;px=downX=x;py=downY=y;}
            if(pressedInWorld){
                if(Math.Abs(x-downX)+Math.Abs(y-downY)>3)dragged=true;
                if(tab==0&&!Practicing&&!ReadingPanel&&dragged&&(x!=px||y!=py)){camX+=(px-x)/scale;camY+=(py-y)/scale;ClampView();}
                if(!held){
                    pressedInWorld=false;
                    if(!dragged&&inside)Inspect(x,y);
                }
            }
            px=x;py=y;
        }
        int Hit(int x,int y){
            int wx=(int)(left+x/scale),wy=(int)(top+y/scale);
            int d=wy-FloorY(wx);
            if(Math.Abs(wx-720)<54&&wy>CartFeet-136&&wy<CartFeet+3)return 0;
            if(Math.Abs(wx-947)<70&&d>126&&d<269)return 4;
            if(d>6||d< -225)return -1;
            int id=(int)Math.Round((wx-CX)/195.0);
            return id< -1||id>1?5:2+id;
        }
        void Inspect(int x,int y){
            if(Practicing){LessonClick(x,y);return;}
            if(hidden){hidden=false;return;}
            if(TradeClick(x,y))return;
            if(x>=141&&x<266&&y>=9&&y<44){DesignOwner();return;}
            if(y>=9&&y<36&&x>=568&&x<630){
                if(x>=600)LeaveStreet();else TogglePause();return;
            }
            if(y>=257&&y<352&&x>=600&&x<631){
                if(y<288)Zoom(1);else if(y<320)Recenter();else Zoom(-1);return;
            }
            if(place>=0&&x>=167&&x<=473&&y>=295&&y<351){
                if(place==0&&x>=401)EditCart();else if(place==0&&x>=318&&y<326)SetTab(1);else place=-1;
                return;
            }
            place=Hit(x,y);
            if(place>0&&place<=4){
                int bit=1<<(place-1);
                if((Seen&bit)==0){Seen|=bit;CommitProgress();}
            }
        }
        // Static pixels are copied one scanline at a time at native zoom.
        void Backdrop(){
            if(zoom==1){
                int p=(int)top*MapW+(int)left;
                for(int y=0;y<H;y++,p+=MapW)Array.Copy(pavement,p,Pixels,y*W,W);
            }else for(int y=0;y<H;y++){
                int row=(int)(top+y/scale)*MapW,p=y*W;
                for(int x=0;x<W;x++)Pixels[p++]=pavement[row+columns[x]];
            }
        }
        void Prop(int id,int cx,int feet){
            uint[] src=id==0?(lastPose<0?carts[Awning]:cookArt.Street):props[id];
            int s=size[id],wx=cx-s/2,wy=feet-s;
            int x0=Math.Max(0,SX(wx)-1),x1=Math.Min(W,SX(wx+s)+2);
            int y0=Math.Max(0,SY(wy)-1),y1=Math.Min(H,SY(feet)+2);
            if(x1<=x0||y1<=y0)return;
            for(int y=y0;y<y1;y++){
                int v=(int)(top+y/scale)-wy;if((uint)v>=(uint)s)continue;
                int p=v*s;
                for(int x=x0;x<x1;x++){
                    int u=columns[x]-wx;if((uint)u>=(uint)s)continue;
                    uint c=src[p+u];if(c!=0)Pixels[y*W+x]=c;
                }
            }
        }
        void Tile(int x,int y,int w,int h,uint c){
            int a=SX(x),b=SY(y);
            Box(a,b,Math.Max(1,SX(x+w)-a),Math.Max(1,SY(y+h)-b),c);
        }
        readonly uint[] coats={0xffe97a42,0xff42c9c1,0xffc698ea,0xfff3ac34,0xff688deb,0xffec587a};
        void WarmLight(int x,int y,int radius,uint color,int strength){
            int r=(int)(radius*scale),cx=SX(x),cy=SY(y),q=r*r;
            for(int j=Math.Max(0,cy-r);j<Math.Min(H,cy+r);j++)
            for(int i=Math.Max(0,cx-r);i<Math.Min(W,cx+r);i++){
                int falloff=q-(cx-i)*(cx-i)-(cy-j)*(cy-j);
                if(falloff<=0)continue;
                uint a=(uint)(strength*falloff/q),c=Pixels[j*W+i];
                  if(ShowCartArt&&c==0){Pixels[j*W+i]=(a<<24)|(color&0xffffff);continue;}
                uint rb=((c&0xff00ff)*(256-a)+(color&0xff00ff)*a)>>8;
                uint g=((c&0xff00)*(256-a)+(color&0xff00)*a)>>8;
                Pixels[j*W+i]=0xff000000|(rb&0xff00ff)|(g&0xff00);
            }
        }
        void Walker(int id,int x,int depth,int dir,float t){
            int y=FloorY(x)+depth;
            if(SX(x)<-40||SX(x)>W+40||SY(y)<0||SY(y)>H+90)return;
            int phase=(int)(t*7+id)%4,k=phase==0?2:phase==2?-2:0;
            uint hair=id%3==0?0xff5e3242:0xff28213e,coat=coats[id%6],skin=id%4==1?0xffdc8e5d:0xffffc786;
            Tile(x-10,y-2,20,2,0xff433660);Tile(x-7,y-3,14,4,0xff33264d);
            for(int n=-1;n<=1;n+=2){
                int a=x+n*(3+k)-2;
                Tile(a,y-8,4,8,Ink);Tile(a+1,y-7,2,4,0xff544868);Tile(a+(dir<0?-1:0),y-2,5,2,Ink);Tile(a+dir,y-2,3,1,White);
            }
            if(k==0)y--;
            Tile(x-6,y-18,12,13,Ink);Tile(x-5,y-16,10,9,coat);
            Tile(x-5,y-8,10,1,0xff963550);Tile(x-4,y-16,8,2,White);Tile(x+2*dir,y-13,1,5,0xff743655);
            Tile(x-3-dir*6,y-14,6,8,Ink);Tile(x-2-dir*6,y-13,4,5,0xff775078);
            Tile(x-5-dir*k,y-13,6,8,Ink);Tile(x-4-dir*k,y-13,4,6,coat);
            Tile(x-4-dir*k,y-12,1,3,White);Tile(x-4-dir*k,y-9,3,3,skin);
            Tile(x-8,y-29,16,13,Ink);Tile(x-6,y-31,12,17,Ink);
            Tile(x-6+dir,y-26,12,11,skin);Tile(x-2+dir,y-15,5,1,skin);
            Tile(x-6+dir,y-24,12,2,0xffe99067);
            Tile(x-7,y-28,14,6,hair);Tile(x-5,y-30,10,3,hair);
            Tile(x-2-dir*5,y-24,4,7,hair);Tile(x-3,y-24,4,3,hair);
            Tile(x-5,y-28,5,1,0xff8c5370);Tile(x+1,y-28,2,1,0xff8c5370);
            Tile(x-6,y-27,3,1,0xff995974);
            Tile(x-3*dir,y-23,2,3,hair);Tile(x+5*dir,y-23,1,2,hair);
            Tile(x+dir*2,y-17,2,1,0xffa7484a);
            for(int e=-1;e<=1;e+=2)Tile(x+dir*2+e*3,y-21,2,3,Ink);
            Tile(x-2*dir,y-18,2,1,Pink);
            if(id%3==0){Tile(x-3-dir*6,y-21,5,3,hair);Tile(x-3-dir*6,y-20,2,1,0xffc17171);}
            if(id%4==2){Tile(x-3-dir*7,y-29,5,9,Ink);Tile(x-2-dir*7,y-28,3,7,0xff66394a);}
            if(id%3==1){
                Tile(x-8,y-30,16,6,Ink);Tile(x-6,y-32,12,3,Ink);Tile(x-5,y-31,10,5,coat);
                Tile(x-7,y-29,14,4,coat);Tile(x-7+dir*3,y-25,14,2,White);
            }
            if(id%3==2){Tile(x-3-dir*7,y-27,5,8,Ink);Tile(x-2-dir*7,y-26,3,6,coat);}
        }
        int CartFeet {get{return FloorY(720)+87;}}
        void DrawBlock(float now){
            float oldX=camX,oldY=camY;int oldZoom=zoom;
            if(AtCounter){camX=794;camY=438;zoom=3;ClampView();}
            if(previous>=0&&!paused&&Motion)ambient+=Math.Max(0,Math.Min(.1f,now-previous));
            previous=now;float t=ambient;
            if(AtCounter)Array.Copy(counterView,Pixels,Pixels.Length);
            else Backdrop();
            for(int i=0;i<9;i++){
                int dir=i%2==0?1:-1;
                int x=(int)(i*171+Math.Floor(t*(22+i%4*3))*dir+102)%1536;
                if(x<0)x+=1536;
                Walker(i,x,20+i%3*11,dir,t);
            }
            for(int j=-2;j<=2;j++){
                int x=627+390*j-123;Prop(1,x,FloorY(x)+79);
            }
            AnimateCook();
            if(AtCounter)DrawCounterCart();else Prop(0,720,CartFeet);
            OutfitCart();
            int pulse=(int)(6*Math.Sin(t*2));
            WarmLight(698,CartFeet-59,17,0xffff712d,58+pulse);
            WarmLight(761,CartFeet-72,17,0xffff712d,58+pulse);
            // Active cookware draws its own steam at the food's position.
            if(lastPose<0&&Motion)for(int i=0;i<7;i++){
                float f=(t*.68f+i*.31f)%1;
                int x=717+(i%3)*4+(int)(Math.Sin(i+f*5)*3-4*f);
                Tile(x,CartFeet-46-(int)(f*19),2+(int)(2*f),1,0xffffe6c6);
            }
            for(int j=-2;j<=2;j++){
                int x=627+390*j;
                if(AtCounter)DrawCounterLamp(x+6,FloorY(x)+91);
                else Prop(3,x+6,FloorY(x)+91);
                WarmLight(x+17,FloorY(x)+11,25,0xffffc457,66+pulse);
            }
            for(int i=0;i<7;i++){
                int x=(int)(i*211+t*28+114)%1536;
                Walker(i+2,1535-x,238, -1,t);
            }
            DrawGuests();
            DrawGroupPickup();
            Prop(2,947,FloorY(947)+255);
            for(int j=-2;j<=2;j++){
                int x=666+390*j;Prop(1,x,FloorY(x)+290);
            }
            if(Motion)for(int i=0;i<33;i++){
                int x=(i*173+79)%1536;
                float f=(t*.65f+i*.39f)%1;
                int y=FloorY(x)+117+(i*67)%85;
                if(f<.25f)Tile(x,y,1+(int)(f*28),1,0xffffc7c2);
            }
            Rainfall(t);
            if(!hidden)Hud();
            if(AtCounter){camX=oldX;camY=oldY;zoom=oldZoom;ClampView();}
        }

        void Card(int x,int y,int w,int h,uint edge){
            Panel(x,y+2,w,h,Ink);Panel(x,y,w,h,edge);Panel(x+1,y+1,w-2,h-2,Ink);
            Panel(x+3,y+3,w-6,h-6,0xff241b3e);
        }
        void Control(int x,int y,string icon){
            bool over=px>=x&&px<x+29&&py>=y&&py<y+26;
            Card(x,y,29,26,over?Gold:0xff99749f);
            if(icon=="MENU")for(int j=0;j<3;j++)Box(x+8,y+7+j*5,13,2,White);
            else if(icon=="PAUSE"){Box(x+10,y+7,3,12,Mint);Box(x+16,y+7,3,12,Mint);}
            else if(icon=="HOME")Icon(0,x+3,y+4,Gold);
            else Center(icon,x+14,y+6,2,over?Gold:White);
        }
        void Hud(){
            int a=SX(720),b=SY(CartFeet-116)-22;
            int w=Stall.Length*6+20;
            if(tab==0&&b>=48&&a>=0&&a<W){
                Card(a-w/2,b,w,19,Gold);Center(Stall,a,b+6,1,White);
                for(int j=0;j<4;j++)Box(a-3+j,b+19+j,7-2*j,1,Gold);
            }
            OwnerButton();
            Card(10,9,125,35,0xffa87eac);
            Star(24,25,5,Gold);Text("NIGHT MARKET",37,16,1,White);
            int count=0;for(int i=0;i<4;i++)count+=(Seen>>i)&1;
            Text(progress[count],37,29,1,Mint);
            TradeHeader();
            Control(568,9,paused?">":"PAUSE");Control(601,9,"MENU");
            if(tab!=0){TradeScreen();return;}
            Control(600,323,"-");Control(600,291,"HOME");Control(600,259,"+");
            if(place>=0){
                Card(167,295,306,54,Gold);
                Text(place==0?Stall:locations[place],178,305,2,Gold);
                Text(lines[place],178,331,1,White);
                if(place==0){Panel(318,302,79,20,Mint);Center("COUNTER",357,309,1,Ink);Panel(402,302,62,20,Gold);Center("EDIT",433,309,1,Ink);}
                else Text("X",454,307,1,White);
                return;
            }
            int hit=Practicing?-1:Hit(px,py);
            if(px>=0&&px<W&&py>42&&py<317&&hit>=0&&!(px>=600&&py>=257)){
                string name=hit==0?"YOUR CART":locations[hit];int ww=name.Length*6+17;
                int x=Math.Min(W-ww-4,px+9);
                Card(x,py-21,ww,18,Mint);Text(name,x+8,py-15,1,White);
            }
            TradeScreen();
        }
    }
}
