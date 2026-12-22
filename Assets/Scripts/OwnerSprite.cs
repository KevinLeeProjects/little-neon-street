using System;

namespace LittleNeonStreet
{
    // Each layer is expressed in sprite pixels, so the same art works at the counter
    // and in the portrait. Rebuild only when a choice changes.
    sealed class OwnerSprite
    {
        public const int Width=32, Height=44;
        public readonly uint[] Image=new uint[Width*Height];
        const uint Edge=0xff19132f,Milk=0xfffff5da,Gold=0xffffbf50;
        uint hair,shine,shadow,skin,shade,top,fold,trim,pants;
        void Rect(int x,int y,int w,int h,uint color){
            for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)Image[j*Width+i]=color;
        }
        void Pair(int x,int y,int w,int h,uint color){
            Rect(x,y,w,h,color);Rect(Width-x-w,y,w,h,color);
        }
        static uint Blend(uint a,uint b,int n){
            uint f=(uint)n,r=256-f;
            return 0xff000000|((((a&0xff00ff)*r+(b&0xff00ff)*f)>>8)&0xff00ff)
                             |((((a&0xff00)*r+(b&0xff00)*f)>>8)&0xff00);
        }
        void Oval(int x,int y,int w,int h,uint c){
            Rect(x+2,y,w-4,h,c);Rect(x+1,y+1,w-2,h-2,c);Rect(x,y+2,w,h-4,c);
        }
        public void Build(int[] look,uint[][] dyes,ClassicOwner illustration){
            Array.Clear(Image,0,Image.Length);
            skin=dyes[1][look[1]];shade=Blend(skin,0xff712d47,80);
            hair=dyes[3][look[3]];shine=Blend(hair,0xffffcebc,67);shadow=Blend(hair,Edge,118);
            top=dyes[6][look[6]];fold=Blend(top,Edge,95);trim=Blend(top,Milk,91);
            pants=dyes[7][look[7]];
            int cut=look[2];
            if(cut==3||cut==4){
                Oval(4,9,24,cut==4?22:16,Edge);Oval(5,10,22,cut==4?20:14,shadow);
                Pair(5,14,2,cut==4?13:7,hair);Pair(5,17,1,4,shine);
            }
            if(cut==5){
                Oval(3,0,11,10,Edge);Oval(4,1,9,8,hair);Rect(6,2,4,1,shine);
                Rect(6,6,6,2,Gold);
            }
            Clothes(look[5]);
            Face(look[4]);
            if(cut>=8)illustration.MiniHair(cut,hair,Image);
            else Hair(cut);
            Extras(look[8],look[9]);
        }
        void Clothes(int style){
            // Trousers, two-tone sneakers and sleeves
            Pair(9,32,7,10,Edge);Pair(10,34,5,6,pants);
            Pair(10,34,2,5,Blend(pants,Milk,40));Pair(11,35,4,1,Blend(pants,Edge,87));
            Pair(8,40,8,4,Edge);Pair(9,40,6,3,fold);Pair(9,42,6,1,Milk);
            Pair(10,40,3,1,trim);Pair(11,39,3,1,Milk);
            Oval(6,23,20,10,Edge);Pair(7,25,4,7,fold);Pair(8,25,2,4,top);
            Pair(6,30,5,5,Edge);Pair(7,31,3,3,shade);Pair(7,31,2,2,skin);
            Pair(7,29,3,2,trim);
            Rect(9,23,14,12,Edge);Rect(10,24,12,10,top);Rect(10,33,12,1,fold);
            Pair(10,26,1,7,fold);Pair(11,25,1,5,trim);
            Rect(13,22,6,4,Edge);Rect(14,23,4,3,shade);
            if(style==0){
                Pair(11,24,2,9,0xff443047);Rect(11,28,10,7,0xff443047);
                Rect(12,29,8,5,0xff805052);Pair(12,27,1,1,Gold);
                Rect(13,31,6,2,0xff583449);Rect(14,31,4,1,0xffb2705b);
            }else if(style==1){
                Pair(10,23,4,3,trim);Pair(12,25,3,2,fold);Pair(13,26,1,3,Milk);
                Rect(12,30,8,3,fold);Rect(13,30,6,2,top);Rect(10,33,12,1,trim);
            }else if(style==2){
                Rect(14,26,4,8,Milk);Pair(12,24,2,5,fold);
                Pair(13,25,1,2,trim);Rect(18,28,3,1,Gold);Pair(7,29,3,1,Milk);
            }else if(style==3){
                Rect(10,27,12,2,Milk);Rect(10,31,12,2,Milk);
                Pair(7,27,3,2,Milk);Rect(18,27,2,2,Gold);
            }else{
                Pair(12,24,2,2,Milk);Pair(13,26,2,1,Milk);Pair(14,28,1,1,Edge);
                Pair(14,30,1,1,Edge);Pair(14,32,1,1,Edge);Pair(7,28,3,3,Milk);
            }
        }
        void Face(int eyes){
            Oval(6,6,20,17,Edge);Rect(10,21,12,3,Edge);Rect(12,23,8,2,Edge);
            Pair(4,14,4,6,Edge);Pair(5,15,3,4,shade);Pair(5,15,2,2,skin);
            Oval(7,7,18,15,shade);Rect(10,20,12,3,shade);Rect(12,22,8,2,shade);
            Rect(8,11,16,9,skin);Rect(10,19,12,3,skin);Rect(12,21,8,2,skin);
            Pair(8,18,3,2,Blend(skin,0xffed5b60,110));
            Pair(10,13,4,1,shadow);
            if(eyes==1){Pair(10,16,3,1,Edge);Pair(11,15,1,1,Edge);}
            else{
                Pair(10,15,4,3,Milk);Pair(11,15,3,3,Edge);
                Pair(11,15,1,1,Milk);Pair(12,17,1,1,0xff693d56);
                if(eyes==2){Pair(9,14,4,1,Edge);Pair(13,15,1,1,Edge);Pair(10,17,4,1,skin);}
                if(eyes==3){Pair(9,14,5,1,Edge);Pair(9,13,1,1,Edge);Pair(10,17,4,1,0xff663c54);}
            }
            Rect(15,18,2,1,shade);
            Rect(14,20,4,1,0xff702f45);
            if(eyes==1){Rect(14,20,4,2,0xff7e2940);Rect(15,21,2,1,0xffff7e73);}
            else if(eyes!=2)Rect(18,19,1,1,0xff702f45);
        }
        void Hair(int style){
            if(style==7){
                Oval(6,5,20,10,Edge);Oval(7,6,18,9,shade);Oval(8,6,16,9,skin);
                Rect(8,11,16,4,skin);Rect(11,7,4,1,Blend(skin,Milk,50));
                Pair(10,13,4,1,shadow);return;
            }
            if(style==6){
                Oval(6,5,20,9,Edge);Oval(7,6,18,7,hair);Rect(9,5,14,2,hair);
                Pair(7,10,2,4,shadow);Rect(9,11,14,2,skin);
                Rect(10,6,9,1,shine);
                for(int i=0;i<6;i++)Rect(10+i*2,10,1,1,shadow);
                return;
            }
            Oval(5,4,22,10,Edge);Rect(8,3,16,6,Edge);Rect(11,2,10,2,Edge);
            Oval(6,5,20,8,hair);Rect(8,4,16,6,hair);Rect(11,3,10,2,hair);
            Pair(6,10,3,6,Edge);Pair(7,10,2,5,shadow);Pair(6,8,2,5,hair);
            Rect(9,11,14,3,skin);Pair(10,13,4,1,shadow);
            if(style==0||style==4||style==5){
                Pair(8,10,4,3,shadow);Pair(8,9,4,3,hair);Pair(11,9,3,2,shadow);
                Pair(11,8,3,2,hair);Pair(13,8,2,1,hair);
                Pair(8,7,4,1,shine);Pair(11,6,3,1,shine);Pair(6,9,2,1,shine);
                Rect(15,5,1,3,shadow);Rect(16,6,1,2,shadow);
            }else if(style==1){
                Rect(9,10,10,2,shadow);Rect(11,11,5,2,hair);Rect(10,12,3,2,shadow);
                Rect(8,6,2,3,shine);Rect(10,6,6,1,shine);Rect(16,5,3,1,shine);
                Rect(18,9,2,2,shadow);Rect(22,10,2,3,shadow);Rect(21,7,3,1,shine);
                Rect(9,2,4,3,Edge);Rect(11,3,3,3,hair);
            }else if(style==2){
                for(int j=0;j<4;j++){
                    int x=5+j*5,y=j==0||j==3?6:3;
                    Oval(x,y,7,7,Edge);Oval(x+1,y+1,5,5,hair);
                    Rect(x+2,y+2,2,1,shine);Rect(x+3,y+5,2,1,shadow);
                    Rect(x+1,10,5,2,hair);Rect(x+2,12,3,1,shadow);
                }
            }else if(style==3){
                Rect(8,10,16,2,shadow);Rect(8,9,16,2,hair);Pair(8,10,1,4,hair);
                Rect(9,7,13,1,shine);Rect(13,10,1,2,skin);Rect(20,10,1,2,skin);
            }
        }
        void Extras(int item,int hat){
            if(item==1||item==2){
                Pair(8,14,7,1,Edge);Pair(8,15,1,3,Edge);Pair(14,15,1,3,Edge);
                Pair(9,18,5,1,Edge);Rect(14,15,4,1,Edge);Pair(6,15,2,1,Edge);
                if(item==2){Pair(9,15,5,3,Edge);Pair(9,15,3,1,0xff625788);Pair(9,16,1,1,0xff938bb6);}
            }
            if(item==3){Pair(8,18,1,1,shade);Pair(10,19,1,1,shadow);Pair(12,18,1,1,shade);}
            if(item==4){Pair(5,18,2,3,Gold);Pair(5,18,1,1,Milk);Pair(5,21,1,1,Milk);}
            if(item==5){Pair(8,19,2,3,shadow);Pair(10,21,2,2,shadow);Rect(12,22,8,2,shadow);
                Rect(14,23,4,1,hair);Pair(12,19,3,1,shadow);}
            if(item==6){Pair(3,12,4,8,Edge);Pair(3,14,3,5,top);Pair(4,14,1,3,trim);Pair(5,8,1,6,trim);}
            if(hat==1||hat==2){
                Oval(5,1,22,9,Edge);Rect(9,0,14,2,Edge);Oval(6,2,20,7,top);Rect(10,1,12,2,trim);
                Rect(7,4,2,3,trim);Rect(5,7,22,3,Edge);Rect(6,7,20,2,fold);
                if(hat==1){Rect(5,8,22,1,trim);Rect(10,7,3,2,Milk);Rect(11,7,1,1,Gold);}
                else {Rect(9,8,20,3,Edge);Rect(10,8,18,2,top);Rect(14,4,4,2,Milk);Rect(15,3,2,4,Gold);}
            }
            if(hat==3){
                for(int i=0;i<3;i++){int y=i==1?0:2;Oval(5+i*6,y,10,8,Edge);Oval(6+i*6,y+1,8,6,Milk);}
                Rect(7,6,18,5,Edge);Rect(8,6,16,4,Milk);Rect(8,9,16,1,0xffd2b7ce);
            }
            if(hat==4){Rect(5,8,22,3,Edge);Rect(6,8,20,2,top);Rect(6,8,20,1,trim);
                Rect(3,9,5,4,Edge);Rect(4,10,3,2,top);Rect(3,12,2,4,fold);}
        }
    }
}
