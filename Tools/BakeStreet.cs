using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Offline bakery. The shared player only reads packed, top-down ARGB pixels.
class BakeStreet {
    const int W=1536,H=896;
    readonly int[] map=new int[W*H];
    readonly Random rng=new Random(247);
    static int Ground(int x){return 408-(int)Math.Round((x-768)*.215);}
    static int Mix(int c,int b,int t){
        t=Math.Max(0,Math.Min(256,t)); int f=256-t;
        return (int)0xff<<24|(((c&0xff00ff)*f+(b&0xff00ff)*t)>>8&0xff00ff)|(((c&0xff00)*f+(b&0xff00)*t)>>8&0xff00);
    }
    void Dot(int x,int y,int c,int t){
        if(x<0||x>=W||y<0||y>=H)return;
        int i=y*W+x;map[i]=Mix(map[i],c,t);
    }
    void Glow(int cx,int cy,int w,int h,int color,int power) {
        for(int y=-h;y<=h;y++)for(int x=-w;x<=w;x++){
            double d=1.0-x*x/(double)(w*w)-y*y/(double)(h*h);
            if(d>0)Dot(cx+x,cy+y,color,(int)(d*d*power));
        }
    }
    void Paving(){
        for(int y=0;y<H;y++) for(int x=0;x<W;x++){
            int d=y-Ground(x),u=x-768-(int)(d*1.15);
            int c=0x585076;
            if(d<-12)c=Mix(0x201c47,0x554477,200-y/2);
            else if(d<=98||d>=212){
                int v=d>200?d-212:98-d;
                int j=(u+4096+(v/12%2)*16)%32;
                int seed=(((u+4096+(v/12%2)*16)/32)*37481^(v/12)*77631);
                c=Mix(0x39345f,0x9782ac,56+(seed%31));
                if(v%12==0||j==0)c=0x393054;
                if(v%12==1||j==1)c=Mix(c,0xcfbbda,45);
                if(v==0||v==9)c=0x363050;
                else if(v<9)c=j==0?0x564969:v==1?0xffdecf:0xac94ab;
                if(d>212)c=Mix(c,0x231c45,90);
            }else{
                c=Mix(0x211d40,0x423e75,Math.Min(210,(d-99)*6));
                if(d<105)c=d==104?0x1e1835:0x4b375a;
                if(d>207)c=d==211?0xe9c8bd:0x72567d;
                if((d==111||d==112||d==202||d==203)&&x%6!=0)c=0xf3ad50;
                if(d>=155&&d<158&&((x+7)%51)<31)c=0xffcb67;
                int cross=u+58;
                if((Math.Abs(cross-32)<33||Math.Abs(cross-488)<33||Math.Abs(cross+416)<33)&&d>=116&&d<199){
                    c=(d-116)%12<7?0xd0b8bf:0x383353;
                }
                if((d-118)%22==0&&x%119<96)c=Mix(c,0x11112a,47);
            }
            int grain=rng.Next(-15,16);
            map[y*W+x]=Mix(c,grain>0?0xe0bbcf:0x070623,Math.Abs(grain));
        }
        for(int i=0;i<2100;i++){
            int x=rng.Next(W),y=Ground(x)+rng.Next(105,211);
            for(int k=0,n=rng.Next(2,26);k<n;k++)Dot(x+k,y,0x171633,rng.Next(25,100));
        }
    }
    // Broken neon streaks become wider and dimmer farther from the shop.
    void Shine(int x,int start,int length,int width,int col,int strength){
        for(int d=start;d<start+length;d++){
            double f=(d-start)/(double)length; int w=width+(int)(f*11);
            int off=rng.Next(-6,7),glint=rng.Next(50,165);
            if(d>100&&d<209)glint=rng.Next(15,220);
            for(int j=-w;j<=w;j++){
                int xx=x+off+j;
                int t=(int)((1-f*.76)*(1-Math.Abs(j)/(double)w)*strength*glint/140);
                Dot(xx,Ground(xx)+d,col,t);
            }
        }
    }
    static int[] Sprite(Bitmap src,int id,int size){
        using(var dest=new Bitmap(size,size,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(dest)){
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImage(src,new Rectangle(0,0,size,size),new Rectangle((id%2)*627,(id/2)*627,627,627),GraphicsUnit.Pixel);
            }
            var bits=dest.LockBits(new Rectangle(0,0,size,size),ImageLockMode.ReadOnly,dest.PixelFormat);
            var result=new int[size*size]; Marshal.Copy(bits.Scan0,result,0,result.Length);
            dest.UnlockBits(bits);
            for(int i=0;i<result.Length;i++)if((uint)result[i]>>24<105)result[i]=0;else result[i]|=unchecked((int)0xff000000);
            return result;
        }
    }
    void Stamp(int[] src,int s,int x,int y,bool dim){
        for(int j=0;j<s;j++)for(int k=0;k<s;k++){
            int c=src[j*s+k];if(c!=0)Dot(x+k,y+j,dim?Mix(c,0x252051,163):c,256);
        }
    }
    void Scene(Bitmap shops){
        Paving();
        int[][] facades=new int[4][];
        for(int n=0;n<4;n++)facades[n]=Sprite(shops,n,280);
        for(int row=3;row>0;row--)for(int n=6;n>=-4;n--){
            int x=768+n*195-row*72;
            Stamp(facades[(n+row+8)%4],280,x-174,Ground(x)-255-187*row,true);
        }
        for(int n=5;n>=-5;n--){
            int x=768+n*195,id=(n+5)%4,y=Ground(x);
            int col=new[]{0xff8637,0x49ffe7,0xff339e,0xffb23e}[id];
            Glow(x,y+16,174,102,col,85);
            for(int k=-80;k<=80;k+=40)Shine(x+k,0,rng.Next(154,245),rng.Next(11,30),k==0||k==40?col:id==2?0x704cfc:0xffb950,105);
            for(int k=-80;k<=80;k+=77)Shine(x+k,0,230,9,col,142);
            Glow(x,y+1,180,21,0x170f35,173);
            Stamp(facades[id],280,x-174,y-256,false);
        }
        for(int n=-2;n<=2;n++){
            int x=768-141+390*n,y=Ground(x)+88;
            Glow(x,y,45,14,0xffac53,91);Shine(x+15,91,133,12,0xffbe53,181);
            Shine(x+19,93,136,5,0xffdfa1,146);
        }
        Glow(720,Ground(720)+79,94,32,0xff8a47,140);
        Shine(688,87,126,18,0xff4728,133);Shine(745,92,116,15,0xffb842,193);
        for(int i=0;i<310;i++){
            int x=rng.Next(W), d=rng.Next(5,270); if(d>102&&d<207)continue;
            int y=Ground(x)+d;
            Dot(x,y,0x37234a,128);Dot(x+1,y-1,0xef7e26,224);Dot(x+2,y-1,0xffc850,239);
        }
        // A second sidewalk with a fence at the edge of the railway.
        for(int x=0;x<W;x++){
            int y=Ground(x)+292;
            if(x%11<2)for(int j=0;j<29;j++)Dot(x,y-j,0x17132c,255);
            for(int j=0;j<9;j++)Dot(x,y+j,j==0?0x8875a0:0x231d3d,256);
            for(int j=0;j<5;j++)Dot(x,y-27-j,j==4?0xb4a0ba:0x241a39,256);
            if(x%66<6)for(int j=0;j<36;j++)Dot(x,y-j,j==35?0xf2bb73:0x17122b,256);
        }
        for(int n=-2;n<=2;n++){
            int x=768-141+390*n;
            Glow(x,Ground(x)+89,24,6,0x170f27,248);
            x-=123;Glow(x,Ground(x)+70,61,18,0x170f27,241);
        }
        Glow(720,Ground(720)+80,72,15,0x150a28,254);
    }
    // Fixed 1.5x counter camera. Resample the shop atlas at the actual
    // display size instead of enlarging already filtered street sprites.
    int[] CounterView(Bitmap shops){
        const int left=581,top=318;
        var frame=new int[640*360];
        for(int j=0;j<360;j++)for(int i=0;i<640;i++)
            frame[j*640+i]=map[(top+j*2/3)*W+left+i*2/3];
        for(int n=5;n>=-5;n--){
            int cx=768+n*195;
            int x=(int)Math.Round((cx-174-left)*1.5),y=(int)Math.Round((Ground(cx)-256-top)*1.5);
            if(x>=640||x+420<=0)continue;
            var facade=Sprite(shops,(n+5)%4,420);
            for(int j=Math.Max(0,-y);j<Math.Min(420,360-y);j++)
            for(int i=Math.Max(0,-x);i<Math.Min(420,640-x);i++){
                int c=facade[j*420+i];
                if(c!=0)frame[(y+j)*640+x+i]=c;
            }
        }
        return frame;
    }
    static void Write(BinaryWriter writer,int[] data){
        byte[] bytes=new byte[data.Length*4];Buffer.BlockCopy(data,0,bytes,0,bytes.Length);writer.Write(bytes);
    }
    static void Main(){
        using(var shops=new Bitmap("Tools/Art/Shops.png"))
        using(var props=new Bitmap("Tools/Art/Props.png"))
        using(var writer=new BinaryWriter(File.Create("Assets/Resources/FirstBlock.bytes"))){
            var b=new BakeStreet();b.Scene(shops);Write(writer,b.map);
            foreach(int k in new[]{116,135,148,108}){
                int id=k==116?0:k==135?1:k==148?2:3;
                writer.Write(k);Write(writer,Sprite(props,id,k));
            }
            // Native-resolution window around the cook. Kept alongside the four
            // unchanged sprites for the wardrobe and color matching at the counter.
            for(int y=120;y<440;y++)for(int x=166;x<486;x++)
                writer.Write(props.GetPixel(x,y).ToArgb());
            // Preserve the original counter artwork for fullscreen close-ups.
            var raw=props.LockBits(new Rectangle(0,0,627,627),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{
                var row=new byte[627*4];
                for(int y=0;y<627;y++){
                    Marshal.Copy(IntPtr.Add(raw.Scan0,y*raw.Stride),row,0,row.Length);
                    writer.Write(row);
                }
            }finally{props.UnlockBits(raw);}
            Write(writer,b.CounterView(shops));
            Write(writer,Sprite(props,3,162));
        }
    }
}
