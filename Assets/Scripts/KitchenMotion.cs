using System;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        // One cook, three simultaneous timers. Share the available time among
        // pending dishes in deadline order, then repeat for longer batches.
        int working=-1,visited,turnTicks,elapsedTicks,previousMask;
        readonly CookArt cookArt=new CookArt();
        int lastPose=-1;
        internal int WorkingDish{get{return working;}}
        void ResetTurns(){
            working=-1;visited=previousMask=turnTicks=elapsedTicks=0;
        }
        void UpdateTurns(bool tick){
            int mask=0;
            for(int i=0;i<3;i++)if(shop.Timer[i]>0)mask|=1<<i;
            if(mask==0){ResetTurns();return;}
            if(tick)elapsedTicks++;
            visited&=mask;
            if(working<0||shop.Timer[working]==0||elapsedTicks>=turnTicks){
                if((mask&~visited)==0)visited=0;
                int due=100;
                for(int i=0;i<3;i++){
                    if((mask&~visited&(1<<i))==0||shop.Timer[i]>=due)continue;
                    working=i;due=shop.Timer[i];
                }
                visited|=1<<working;
                elapsedTicks=0;
                turnTicks=due>=30?due/2:due;
                previousMask=0;
            }
            if((mask&~previousMask)!=0){
                int first=100,last=0,count=0;
                for(int i=0;i<3;i++)if((mask&~visited&(1<<i))!=0){
                    first=Math.Min(first,shop.Timer[i]);last=Math.Max(last,shop.Timer[i]);count++;
                }
                if(count>0){
                    int share=Math.Min(first/2,last/(count+1));
                    turnTicks=Math.Min(turnTicks,elapsedTicks+Math.Max(5,share));
                }
            }
            previousMask=mask;
        }

        // Only update the workspace on changed animation frames. The cart,
        // canopy and customized clothing remain cached between poses.
        void AnimateCook(){
            UpdateTurns(false);
            int dish=working;
            // Three poses per simulation tick at normal speed, even on
            // high-refresh displays. Keep the frame fixed during a pause.
            double fraction=Math.Floor(Math.Min(1,Math.Max(0,accumulator*10))*3+.00001)/3;
            double phase=(elapsedTicks+fraction)/Math.Max(1,turnTicks);
            if(dish<0&&shop.Payment>0&&shop.DepartTime>12){
                dish=3;phase=(20-shop.DepartTime+fraction)/8;
            }
            if(!Motion)dish=-1;
            if(dish<0&&lastPose<0)return;
            PrepareCounterArt();
            int frame=Math.Min(60,Math.Max(0,(int)(phase*60)));
            int pose=dish<0?-1:(dish==3?3+shop.LastSale:dish)*100+frame;
            if(pose==lastPose)return;
            if(dish<0)cookArt.Restore(CartArt);
            else cookArt.Draw(CartArt,dish,frame/60.0,shop.LastSale);
            lastPose=pose;
            CartRevision++;
            UpdateWorkArea(cartThumbnail,CartSpan);
            if(dish<0)Array.Copy(carts[Awning],cookArt.Street,cookArt.Street.Length);
            else UpdateWorkArea(cookArt.Street,116);
        }
        void UpdateWorkArea(uint[] dest,int width){
            int x0=CookArt.X*width/CartArtSize,x1=(CookArt.X+CookArt.Width)*width/CartArtSize+1;
            int y0=CookArt.Y*width/CartArtSize,y1=(CookArt.Y+CookArt.Height)*width/CartArtSize+1;
            for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){
                int a=x*CartArtSize/width,b=(x+1)*CartArtSize/width;
                int c=y*CartArtSize/width,d=(y+1)*CartArtSize/width;
                int r=0,g=0,blue=0,n=0;
                for(int j=c;j<d;j++)for(int i=a;i<b;i++){
                    uint v=CartArt[j*CartArtSize+i];if((v>>24)<105)continue;
                    r+=(int)(v>>16)&255;g+=(int)(v>>8)&255;blue+=(int)v&255;n++;
                }
                if(n*2>=(b-a)*(d-c))dest[y*width+x]=0xff000000|(uint)(r/n<<16|g/n<<8|blue/n);
            }
        }
    }

    sealed partial class ClassicOwner
    {
        // Preserve the actual face and outfit selected in the editor. The
        // replacement hair, hats and glasses write their own silhouette.
        readonly byte[] facePixels=new byte[W*W],outline=new byte[W*W];
        bool markingFace;
        void PrepareOutline(){
            FillMask(outline,1,274,258,280,252,282,237,287,231,284,225,295,220,
                303,217,299,214,315,210,322,204,332,202,334,198,349,200,
                356,205,361,211,372,211,382,217,392,226,400,229,395,234,
                400,247,405,249,399,257,395,258,397,266,391,269,386,278,
                377,283,375,292,370,300,360,304,352,306,333,303,321,300,
                311,299,303,294,296,293,295,290,289,287,292,282,282,280,286,273,279,270,282,264);
            FillMask(outline,2,296,275,304,269,310,273,315,279,318,280,320,253,
                330,245,356,240,372,250,381,261,379,279,377,285,375,294,369,301,
                358,305,347,305,339,303,324,300,317,295,305,293,298,289,294,282);
        }
        public uint HeadPixel(int x,int y){
            int p=At(x,y);
            if(y<edge[x-238])return 0;
            return facePixels[p]!=0||outline[p]==2||(!replacedHair&&outline[p]==1)?art[p]:0;
        }
        public int TrimAt(int x){return edge[Math.Max(0,Math.Min(191,x-238))];}
    }
}
