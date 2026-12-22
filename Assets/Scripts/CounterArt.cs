using System;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        // The close view uses one cached, native-size cart behind the normal
        // pixel layer. Only the interior is cut out, keeping silhouettes,
        // lantern glow, moving guests and steam on the correct side of the cart.
        internal const int CartArtSize=627, CartSpan=174;
        internal uint[] CartArt {get;private set;}
        internal int CartRevision {get;private set;}
        internal int CartBaseRevision {get;private set;}
        internal int CartX {get;private set;}
        internal int CartY {get;private set;}
        internal bool ShowCartArt {get;private set;}
        uint[] cartSource,cartThumbnail,counterView,counterLamp;
        bool[] cartInterior;
        int cachedAwning=-1;

        void ReadCounterArt(byte[] data,int offset){
            cartSource=new uint[CartArtSize*CartArtSize];
            Buffer.BlockCopy(data,offset,cartSource,0,cartSource.Length*4);
            offset+=cartSource.Length*4;
            counterView=new uint[W*H];counterLamp=new uint[162*162];
            Buffer.BlockCopy(data,offset,counterView,0,counterView.Length*4);
            Buffer.BlockCopy(data,offset+counterView.Length*4,counterLamp,0,counterLamp.Length*4);
        }
        void DrawCounterLamp(int cx,int feet){
            int x=SX(cx)-81,y=SY(feet)-162;
            for(int j=Math.Max(0,-y);j<Math.Min(162,H-y);j++)
            for(int i=Math.Max(0,-x);i<Math.Min(162,W-x);i++){
                uint c=counterLamp[j*162+i];
                if(c!=0)Pixels[(y+j)*W+x+i]=c;
            }
        }
        void PrepareCounterArt(){
            if(cachedAwning==Awning)return;
            if(CartArt==null){
                CartArt=new uint[cartSource.Length];
                cartThumbnail=new uint[CartSpan*CartSpan];
                cartInterior=new bool[cartThumbnail.Length];
            }
            Array.Copy(cartSource,CartArt,cartSource.Length);
            if(Awning!=0){
                for(int i=0;i<CartArtSize*216;i++)CartArt[i]=DyeCanopy(CartArt[i],paint[Awning]);
            }
            if(classic){
                // A cancelled preview may have drawn a different outfit.
                illustration.Build(outfit,dyes,0,apron);
                illustration.ApplyToCounter(CartArt);
            }else{
                for(int y=35;y<68;y++)for(int x=46;x<78;x++){
                    int p=y*116+x;
                    if(carts[Awning][p]==cleanCarts[Awning][p])continue;
                    for(int v=y*CartArtSize/116;v<(y+1)*CartArtSize/116;v++)
                    for(int u=x*CartArtSize/116;u<(x+1)*CartArtSize/116;u++)
                        CartArt[v*CartArtSize+u]=carts[Awning][p];
                }
            }

            // Cache a native 174px sprite for the software renderer and edge
            // pixels. Keep a one-texel guard around transparency for scaling.
            for(int y=0;y<CartSpan;y++)for(int x=0;x<CartSpan;x++){
                int a=x*CartArtSize/CartSpan,b=(x+1)*CartArtSize/CartSpan;
                int c=y*CartArtSize/CartSpan,d=(y+1)*CartArtSize/CartSpan;
                int red=0,green=0,blue=0,n=0;
                bool solid=a>0&&c>0&&b<CartArtSize-1&&d<CartArtSize-1;
                for(int j=Math.Max(0,c-1);j<Math.Min(CartArtSize,d+2);j++)
                for(int i=Math.Max(0,a-1);i<Math.Min(CartArtSize,b+2);i++){
                    uint v=CartArt[j*CartArtSize+i];
                    if((v>>24)<180)solid=false;
                    if(i<a||i>=b||j<c||j>=d||(v>>24)<105)continue;
                    red+=(int)(v>>16)&255;green+=(int)(v>>8)&255;blue+=(int)v&255;n++;
                }
                int p=y*CartSpan+x;
                cartInterior[p]=solid;
                cartThumbnail[p]=n*2<(b-a)*(d-c)?0:0xff000000|(uint)(red/n<<16|green/n<<8|blue/n);
            }
            cookArt.Prepare(CartArt,carts[Awning],cartSource,illustration,classic,owner.Image,outfit,dyes);
            lastPose=-1;
            cachedAwning=Awning;
            CartRevision++;
            CartBaseRevision=CartRevision;
        }
        void DrawCounterCart(){
            PrepareCounterArt();
            CartX=SX(720)-CartSpan/2;
            CartY=SY(CartFeet)-CartSpan;
            for(int y=0;y<CartSpan;y++){
                int p=(CartY+y)*W+CartX;
                for(int x=0;x<CartSpan;x++){
                    int i=y*CartSpan+x;
                    if(cartThumbnail[i]!=0)
                        Pixels[p+x]=ShowCartArt&&cartInterior[i]?0:cartThumbnail[i];
                }
            }
        }
    }

    sealed partial class ClassicOwner
    {
        public void ApplyToCounter(uint[] surface){
            for(int y=0;y<W;y++)for(int x=0;x<W;x++){
                int p=y*W+x;
                if(art[p]!=original[p])
                    surface[(Y+y)*StartMenu.CartArtSize+X+x]=art[p];
            }
        }
    }
}
