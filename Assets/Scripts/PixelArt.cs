using System;
using System.Collections.Generic;

namespace LittleNeonStreet
{
    // A transparent pixel layer shared by the Unity scene and the Windows preview.
    public sealed partial class StartMenu
    {
        public const int W = 640, H = 360;
        public readonly uint[] Pixels = new uint[W*H];
        readonly uint[] title = new uint[W*H];
        const uint Ink=0xff100e2a, White=0xfffff4d4, Gold=0xffffcc70, Pink=0xffff6388,
            Mint=0xff72f9e4, Slate=0xff262043, Lilac=0xffbfb4de;

        // Each small glyph is five columns wide, top row first.
        readonly Dictionary<char,int[]> Font = new Dictionary<char,int[]>();
        // Small hand-pixelled syllables for the food labels. Each row uses
        // eleven bits. Keep them separate from the fixed-width name editor.
        readonly Dictionary<char,int[]> Hangul = new Dictionary<char,int[]>{
            {'떡', new int[]{0x772,0x442,0x44e,0x442,0x442,0x772,0x002,0x3fe,0x002,0x002,0x002}},
            {'볶', new int[]{0x104,0x1fc,0x104,0x1fc,0x020,0x7ff,0x000,0x3de,0x042,0x042,0x042}},
            {'이', new int[]{0x002,0x3e2,0x412,0x412,0x412,0x412,0x412,0x412,0x3e2,0x002,0x002}},
            {'오', new int[]{0x0f8,0x104,0x104,0x104,0x104,0x0f8,0x000,0x020,0x020,0x7ff,0x000}},
            {'뎅', new int[]{0x7c9,0x409,0x439,0x409,0x409,0x7c9,0x000,0x0fc,0x102,0x102,0x0fc}},
            {'호', new int[]{0x070,0x000,0x3fe,0x000,0x0f8,0x104,0x104,0x0f8,0x020,0x020,0x7ff}},
            {'소', new int[]{0x000,0x020,0x050,0x088,0x306,0x000,0x020,0x020,0x020,0x7ff,0x000}},
            {'스', new int[]{0x000,0x000,0x020,0x050,0x088,0x306,0x000,0x000,0x000,0x7ff,0x000}},
            {'어', new int[]{0x002,0x3c2,0x422,0x422,0x43e,0x422,0x422,0x422,0x3c2,0x002,0x002}},
            {'묵', new int[]{0x1fc,0x104,0x104,0x1fc,0x000,0x7ff,0x020,0x3fe,0x002,0x002,0x002}},
            {'대', new int[]{0x012,0x7d2,0x412,0x412,0x41e,0x412,0x412,0x412,0x7d2,0x012,0x012}},
            {'파', new int[]{0x004,0x7f4,0x224,0x224,0x227,0x224,0x224,0x224,0x7f4,0x004,0x004}},
            {'꼬', new int[]{0x000,0x3de,0x042,0x042,0x042,0x042,0x020,0x020,0x020,0x7ff,0x000}},
            {'치', new int[]{0x1c2,0x002,0x7f2,0x082,0x082,0x142,0x222,0x412,0x412,0x002,0x002}},
            {'육', new int[]{0x0f8,0x104,0x104,0x0f8,0x000,0x7ff,0x088,0x3fe,0x002,0x002,0x002}},
            {'수', new int[]{0x020,0x050,0x088,0x306,0x000,0x000,0x7ff,0x020,0x020,0x020,0x020}},
            {'믹', new int[]{0x7f2,0x412,0x412,0x412,0x412,0x7f2,0x000,0x3fe,0x002,0x002,0x002}},
            {'식', new int[]{0x082,0x082,0x142,0x222,0x412,0x412,0x000,0x3fe,0x002,0x002,0x002}},
            {'용', new int[]{0x0f8,0x104,0x104,0x0f8,0x088,0x7ff,0x000,0x0f8,0x104,0x104,0x0f8}},
            {'유', new int[]{0x0f8,0x104,0x104,0x104,0x0f8,0x000,0x7ff,0x088,0x088,0x088,0x088}},
            {'종', new int[]{0x3fe,0x050,0x088,0x306,0x020,0x7ff,0x000,0x0f8,0x104,0x104,0x0f8}},
            {'컵', new int[]{0x7e2,0x022,0x7fe,0x022,0x022,0x000,0x202,0x202,0x3fe,0x202,0x3fe}},
            {'나', new int[]{0x004,0x404,0x404,0x404,0x407,0x404,0x404,0x404,0x7f4,0x004,0x004}},
            {'무', new int[]{0x1fc,0x104,0x104,0x104,0x1fc,0x000,0x7ff,0x020,0x020,0x020,0x020}},
        };
        void BuildFont()
        {
            string keys = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 .-+:/!?<>_&',%\u20a9()";
            string[] rows = {
                "0e11111f111111","1e11111e11111e","0f10101010100f","1e11111111111e","1f10101e10101f",
                "1f10101e101010","0f10101711110f","1111111f111111","0e04040404040e","0702020212120c",
                "11121418141211","1010101010101f","111b1515111111","11191915131311","0e11111111110e",
                "1e11111e101010","0e11111115120d","1e11111e141211","0f10100e01011e","1f040404040404",
                "1111111111110e","11111111110a04","1111111515150a","11110a040a1111","11110a04040404","1f01020408101f",
                "0e11131519110e","040c040404040e","0e11010204081f","1e01010e01011e","02060a121f0202",
                "1f101e0101011e","0e10101e11110e","1f010204080808","0e11110e11110e","0e11110f01010e",
                "00000000000000","00000000000606","0000001f000000","0004041f040400","00040000040000",
                "01010204081010","04040404040004","0e110102040004","00020408040200","00080402040800","0000000000001f",
                "0c12140c15120d","04040400000000","00000000000408","19190204081313","11111f111f0a0a",
                "02040808080402","08040202020408"
            };
            for(int n=0;n<keys.Length;n++)
            {
                var glyph=new int[7];
                for(int j=0;j<7;j++) glyph[j]=Convert.ToInt32(rows[n].Substring(2*j,2),16);
                Font.Add(keys[n],glyph);
            }
        }

        void Box(int x,int y,int w,int h,uint c)
        {
            int r=Math.Min(W,x+w), b=Math.Min(H,y+h);
            for(int j=Math.Max(0,y);j<b;j++)
                for(int i=Math.Max(0,x);i<r;i++) Pixels[j*W+i]=c;
        }
        void Panel(int x,int y,int w,int h,uint c)
        {
            Box(x+4,y,w-8,h,c); Box(x+2,y+2,w-4,h-4,c); Box(x,y+4,w,h-8,c);
        }
        void Text(string s,int x,int y,int k,uint c,int extra=0)
        {
            foreach(char ch in s)
            {
                int[] rows;
                if(ch>='가'&&Hangul.TryGetValue(ch,out rows)){
                    for(int j=0;j<11;j++)for(int i=0;i<11;i++)
                        if((rows[j]&(1024>>i))!=0)Box(x+i*k,y+(j-2)*k,k,k,c);
                    x+=12*k;continue;
                }
                if(!Font.TryGetValue(ch,out rows)) rows=Font['?'];
                for(int j=0;j<7;j++)for(int i=0;i<5;i++)
                    if((rows[j]&(16>>i))!=0) Box(x+i*k,y+j*k,k+extra,k,c);
                x+=6*k;
            }
        }
        void Center(string s,int x,int y,int k,uint c,int extra=0)
        { Text(s,x-((s.Length*6-1)*k+extra)/2,y,k,c,extra); }
        void Star(int x,int y,int s,uint c)
        {
            Box(x-s,y,2*s+1,1,c); Box(x,y-s,1,2*s+1,c);
            if(s>=3) Box(x-1,y-1,3,3,c);
            if(s>=5){ Box(x-1,y-3,3,7,c); Box(x-2,y-2,5,5,c); }
        }
        void Halo(int x,int y,int rx,int ry,uint c,int maxA)
        {
            for(int j=Math.Max(0,y-ry);j<=Math.Min(H-1,y+ry);j++)
            for(int i=Math.Max(0,x-rx);i<=Math.Min(W-1,x+rx);i++)
            {
                float d=1-(i-x)*(i-x)/(float)(rx*rx)-(j-y)*(j-y)/(float)(ry*ry);
                if(d<=0) continue;
                uint a=(uint)(d*d*maxA);
                if(a>Pixels[j*W+i]>>24)Pixels[j*W+i]=(c&0xffffff)|(a<<24);
            }
        }

        readonly string[] Big={
            "11000011/11100011/11110011/11110011/11011011/11001111/11001111/11000111/11000011/11000011",
            "1111111/1111111/1100000/1100000/1111110/1111110/1100000/1100000/1111111/1111111",
            "01111110/11111111/11000011/11000011/11000011/11000011/11000011/11000011/11111111/01111110",
            "11000011/11100011/11110011/11110011/11011011/11001111/11001111/11000111/11000011/11000011"};
        readonly string[] Small={
            "011111/110000/110000/011110/000011/000011/111110",
            "111111/111111/001100/001100/001100/001100/001100",
            "111110/110011/110011/111110/111100/110110/110011",
            "111111/110000/110000/111110/110000/110000/111111",
            "111111/110000/110000/111110/110000/110000/111111",
            "111111/111111/001100/001100/001100/001100/001100"};
        void Lettering(string[] letters,int center,int top,int scale,bool neon)
        {
            int width=-scale;
            foreach(string g in letters) width+=(g.IndexOf('/')+1)*scale;
            int x=center-width/2, h=(neon?10:7)*scale;
            bool[] mask=new bool[W*H];
            foreach(string g in letters)
            {
                string[] rows=g.Split('/');
                for(int j=0;j<h;j++)
                for(int i=0;i<rows[0].Length*scale;i++)
                    if(rows[j/scale][i/scale]=='1') mask[(j+top)*W+x+i]=true;
                x+=(rows[0].Length+1)*scale;
            }
            for(int layer=0;layer<4;layer++)
            for(int y=top;y<top+h;y++)
            for(int i=center-width/2;i<=center+width/2;i++)
            {
                int p=y*W+i;
                if(!mask[p])continue;
                switch(layer)
                {
                    case 0: Box(i-4,y-4,9,15,0xff100c27);break;
                    case 1: Box(i-2,y+1,5,6,neon?0xff8a2259:0xffa4404c);break;
                    case 2: Box(i-1,y-1,3,4,neon?0xfffb376d:0xfff67c49);break;
                    default:
                        int dy=y-top;
                        uint col = neon?(dy<12?0xffffb3be:dy<25?0xffff839b:dy<38?0xffff5e82:0xffff426d):
                            (dy<13?0xfffff5cd:dy<22?0xffffdf97:0xffffb968);
                        if(!mask[p-W]||!mask[p-2*W]) col=neon?0xffffe4d6:0xffffffff;
                        else if(!mask[p+W]) col=neon?0xffe52e6d:0xffec8749;
                        Pixels[p]=col;
                        break;
                }
            }
        }
        void MakeTitle()
        {
            Halo(126,82,126,78,0xffe83175,109);
            Halo(126,34,72,28,Mint,50);
            for(int i=0;i<3;i++)Center("LITTLE",126,29+i,3,0xff115874,1);
            Center("LITTLE",126,27,3,Mint,1);
            for(int n=0;n<2;n++){
                int x=n==0?42:186;
                Box(x,36,24,2,0xff5eccc8);Box(x+(n==0?10:0),41,14,1,0xff348097);
            }
            Lettering(Big,126,56,5,true);
            Lettering(Small,126,120,4,false);
            Star(31,54,5,Gold);Star(216,40,3,Mint);Star(226,96,5,Gold);
            Star(27,127,3,Mint);Star(199,157,2,Mint);
            Array.Copy(Pixels,title,Pixels.Length);
        }

        // Tiny pictograms for the four actions.
        readonly string[] Signs={
            "00111111100/00111111100/01111111110/11111111111/01010101010/01000000010/01011100010/01011100010/01111111110",
            "00001110000/01101110110/01111111110/00110001100/11110001111/11110001111/00110001100/01111111110/01101110110/00001110000",
            "00000100000/00001110000/00001110000/11111111111/01111111110/00111111100/00111111100/01111011110/01100000110",
            "11111000000/11000001000/11000001100/11000000110/11011111111/11000000110/11000001100/11000001000/11111000000"};
        void Icon(int id,int x,int y,uint c)
        {
            int start=x;
            foreach(char k in Signs[id])
            {
                if(k=='/'){y+=2;x=start;continue;}
                if(k=='1') Box(x,y,2,2,c);
                x+=2;
            }
        }
    }
}
