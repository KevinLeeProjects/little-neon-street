using System;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        readonly string[] fields={"NAME","SKIN","HAIR","HAIR COLOR","EXPRESSION","OUTFIT","TOP COLOR","TROUSERS","ACCESSORY","HEADWEAR"};
        readonly string[][] stylesByRow={null,null,
            new[]{"CURTAINS","SIDE SWEEP","CURLS","BOB","LONG","TOP KNOT","CROP","BALD"},null,
            new[]{"BRIGHT","CHEERFUL","FOCUSED","LASHES"},
            new[]{"APRON","HOODIE","JACKET","STRIPES","CHEF COAT"},null,null,
            new[]{"NONE","GLASSES","SHADES","FRECKLES","EARRINGS","BEARD","HEADPHONES"},
            new[]{"NONE","BEANIE","CAP","CHEF HAT","HEADBAND"}};
        readonly uint[][] dyes={null,
            new uint[]{0xffffe2cd,0xffffc49a,0xffe9a477,0xffca8159,0xffae6648,0xff8f4d39,0xff703c32,0xff522d2b},null,
            new uint[]{0xff302539,0xff724037,0xffb55534,0xfff2bf65,0xffd9dbef,0xffdb578e,0xff9363d3,0xff318295},null,null,
            new uint[]{0xfff05467,0xffffa138,0xffffd967,0xff43cbbb,0xff5a89ed,0xffa17bf5,0xffffefd7,0xff423759},
            new uint[]{0xff292743,0xff455995,0xff558bb5,0xff3d786b,0xff754951,0xffb7805f,0xffbaa1cc,0xfff3d7b3},null,null};
        readonly ClassicOwner illustration=new ClassicOwner();
        readonly int[] classicDefaults={0,1,0,0,0,0,7,5,0,0};
        readonly uint[][] cleanCarts=new uint[4][];
        readonly uint[] savedBadge=new uint[32*25];
        readonly string[] classicHair={"ORIGINAL","FRINGE","CURLS","BOB","LONG","BUN","PONYTAIL","BRAID"};
        // Preserve the saved IDs of the first eight styles. New cuts follow Original in the UI.
        const string CutCodes="0123456789ABCDEF";
        readonly int[] cutOrder={0,8,9,10,11,12,13,14,15,1,2,3,4,5,6,7};
        readonly string[] seoulCuts={"COMMA HAIR","6:4 PART","TWO BLOCK","SHADOW PERM","WOLF CUT","CENTER PART","SWEPT BACK","HUSH CUT"};
        readonly string[] cutNumbers={"01/16","02/16","03/16","04/16","05/16","06/16","07/16","08/16",
            "09/16","10/16","11/16","12/16","13/16","14/16","15/16","16/16"};
        readonly string[] classicFace={"LAUGHING","BRIGHT","FOCUSED","WINK"};
        bool classic=true,tryClassic,apron=true,tryApron;
        readonly OwnerSprite owner=new OwnerSprite(),model=new OwnerSprite();
        readonly int[] outfit=new int[10],trial=new int[10];
        readonly Random dice=new Random();
        string ownerName="MIN",tryName="";
        bool fromStreet,selectName;
        const int FirstRow=61,RowStep=23,ChipX=380;
        public string OwnerName{get{return ownerName;}}
        int Choices(int row){if(row==2)return cutOrder.Length;return dyes[row]!=null?dyes[row].Length:stylesByRow[row].Length;}

        public string OwnerData(){
            string s=classic?"2":"3";
            // The upper bit of the illustrated apron swatch records an override.
            // Older records use the natural default for each outfit.
            for(int i=1;i<outfit.Length;i++){
                int index=outfit[i];
                if(i==7&&classic&&apron!=(outfit[5]==0))index+=8;
                s+=CutCodes[index];
            }
            return s+"|"+ownerName;
        }
        bool ValidOwner(string data){
            // Older saves have no owner record. Invalid records leave the current look intact.
            if(data==null||data.Length<12||data.Length>23||(data[0]<'1'||data[0]>'3')||data[10]!='|')return false;
            for(int i=1;i<10;i++){
                int value=CutCodes.IndexOf(data[i]);
                int limit=i==7&&data[0]=='2'?16:Choices(i);
                if(value<0||value>=limit)return false;
            }
            for(int i=11;i<data.Length;i++)if(!ValidName(data[i]))return false;
            return !string.IsNullOrWhiteSpace(data.Substring(11));
        }
        public void LoadOwner(string data){
            if(!ValidOwner(data))return;
            string name=data.Substring(11).Trim();
            for(int i=1;i<10;i++)outfit[i]=CutCodes.IndexOf(data[i]);
            classic=data[0]=='2'||(data[0]=='1'&&data.StartsWith("1100003100|",StringComparison.Ordinal));
            if(data[0]=='1'&&classic)Array.Copy(classicDefaults,outfit,10);
            apron=(outfit[5]==0)^(outfit[7]>=8);
            outfit[7]&=7;
            ownerName=name;RefreshOwner();
        }
        bool ValidName(char c){return Font.ContainsKey(c)&&c!='<'&&c!='>'&&c!='_';}
        void RestoreLook(){
            Array.Copy(outfit,trial,10);tryClassic=classic;tryApron=apron;tryName=ownerName;PreviewLook();
        }
        void PreviewLook(){
            int a=fromStreet?Awning:style;
            if(tryClassic)illustration.Build(trial,dyes,a==0?0:paint[a],tryApron);
            else model.Build(trial,dyes,illustration);
        }
        void ChooseStyle(bool original){
            tryClassic=original;
            if(original){Array.Copy(classicDefaults,trial,10);tryApron=true;}
            PreviewLook();
        }
        public void DesignOwner(){
            if(Current!=Page.World&&Current!=Page.Cart)return;
            fromStreet=Current==Page.World;
            if(fromStreet&&(shop.Closed||Practicing||Delivering||ReadingPanel))return;
            pressedInWorld=false;
            RestoreLook();Show(Page.Character);selectName=true;
        }
        void CloseDesign(bool save){
            if(save){
                if(tryName.Trim()==""){Selection=0;return;}
                ownerName=tryName.Trim();classic=tryClassic;apron=tryApron;Array.Copy(trial,outfit,10);RefreshOwner();
                if(!fromStreet){Awning=style;Stall=draft.Trim();}
                CommitProgress();
            }
            if(fromStreet){Show(Page.World);previous=-1;hidden=false;place=-1;px=py=-1;}
            else if(save)EnterWorld();
            else{Current=Page.Cart;Selection=2;replace=false;}
        }
        void TypeName(char c){
            if(Selection!=0||!ValidName(c))return;
            if(selectName)tryName="";
            selectName=false;
            if(tryName.Length<12&&(c!=' '||tryName.Length>0))tryName+=c;
        }
        void DesignKey(Key key){
            if(key==Key.Back){CloseDesign(false);return;}
            if(key==Key.Delete){
                if(Selection==0&&tryName.Length>0)tryName=selectName?"":tryName.Substring(0,tryName.Length-1);
                selectName=false;return;
            }
            if(key==Key.Down||key==Key.Up){
                Selection=(Selection+16+(key==Key.Up?-1:1))%16;
                selectName=Selection==0;return;
            }
            if(Selection==0){if(key==Key.Accept)Selection=1;return;}
            if(Selection>=14){
                if(key==Key.Left||key==Key.Right)Selection=Selection==14?15:14;
                else if(key==Key.Accept)ChooseStyle(Selection==14);
                return;
            }
            if(Selection>=10){
                if(key==Key.Left||key==Key.Right){Selection=10+(Selection-10+(key==Key.Left?3:1))%4;return;}
                if(key!=Key.Accept)return;
                if(Selection==10){
                    for(int j=1;j<10;j++)trial[j]=dice.Next(Choices(j));
                    tryApron=trial[5]==0;
                    PreviewLook();
                }else if(Selection==11)RestoreLook();
                else CloseDesign(Selection==13);
                return;
            }
            if(tryClassic&&Selection==7&&key==Key.Accept){
                tryApron=!tryApron;PreviewLook();return;
            }
            int n=Choices(Selection);
            int index=Selection==2?Array.IndexOf(cutOrder,trial[2]):trial[Selection];
            index=(index+(key==Key.Left?n-1:1))%n;
            trial[Selection]=Selection==2?cutOrder[index]:index;
            if(Selection==5)tryApron=index==0;
            if(Selection==7)tryApron=true;
            PreviewLook();
        }
        void DesignClick(int x,int y){
            if(y>=25&&y<=48&&x>=371&&x<580){
                Selection=x<500?14:15;DesignKey(Key.Accept);return;
            }
            if(y>=FirstRow&&y<FirstRow+10*RowStep&&x>=270&&x<580){
                int row=(y-FirstRow)/RowStep;
                Selection=row;selectName=row==0;
                if(tryClassic&&row==7&&x<357){DesignKey(Key.Accept);return;}
                if(row==0||x<357)return;
                if(dyes[row]!=null&&x>=ChipX&&x<ChipX+176){
                    if(row==7)tryApron=true;
                    trial[row]=(x-ChipX)/22;PreviewLook();return;
                }
                DesignKey(x<468?Key.Left:Key.Right);return;
            }
            if(y<301||y>329)return;
            int id=x>=60&&x<173?10:x>=179&&x<258?11:x>=270&&x<375?12:x>=382&&x<580?13:-1;
            if(id>=0){Selection=id;DesignKey(Key.Accept);}
        }
        void DesignButton(int id,int x,int width,string label,uint baseColor){
            bool over=lastX>=x&&lastX<x+width&&lastY>=301&&lastY<=329;
            bool active=Selection==id||over;
            Panel(x,303,width,27,Ink);Panel(x,301,width,27,active?White:baseColor);
            Panel(x+2,303,width-4,23,active?Gold:id==13?baseColor:0xff392b55);
            Center(label,x+width/2,311,1,active||id==13?Ink:White);
        }
        void StyleChip(int x,int w,int id,string label,bool selected){
            bool focus=Selection==id||(lastY>=25&&lastY<=48&&lastX>=x&&lastX<x+w);
            Panel(x,25,w,23,focus?White:selected?Mint:0xff6c5382);
            Panel(x+2,27,w-4,19,selected?Mint:0xff392b55);
            Center(label,x+w/2,33,1,selected?Ink:White);
        }
        void DesignScreen(float t){
            for(int k=0;k<Pixels.Length;k++)Pixels[k]=0xbb090621;
            Panel(38,17,564,334,Ink);Panel(39,13,562,334,0xffad87ba);
            Panel(41,15,558,330,Ink);Panel(44,18,552,324,0xff201934);
            Star(68,37,5,Gold);Text("YOUR CHARACTER",82,30,2,White);
            StyleChip(371,125,14,"ORIGINAL LOOK",tryClassic);
            StyleChip(502,78,15,"PIXEL",!tryClassic);
            Box(60,53,520,1,0xff58446f);
            Panel(59,61,200,230,0xff88689d);Panel(61,63,196,226,Ink);
            if(tryClassic){
                for(int j=0;j<188;j++)Array.Copy(illustration.Portrait,188*j,Pixels,(67+j)*W+65,188);
                Box(65,255,188,1,0xffbd7952);
                Box(65,256,188,29,0xff302040);
            }else{
            // Tiny night skyline and illuminated platform.
            for(int y=0;y<218;y++){
                uint sky=0xff251d4b+(uint)(Math.Min(160,y)/4)*0x020101;
                Box(65,67+y,188,1,sky);
            }
            Panel(197,83,36,36,0xffed907c);Panel(200,86,30,30,0xffffdb93);
            for(int b=0;b<17;b++){
                int x=65+11*b,h=30+(b*37)%61;
                Box(x,232-h,11,h,0xff392655);Box(x+2,229-h,4,3,0xff392655);
                for(int k=0;k<h/7;k++)if((b+k*5)%3==1)Box(x+3,236-h+k*7,4,2,0xffffad77);
            }
            for(int i=0;i<14;i++){
                int a=72+(i*47)%172,b=80+(i*31)%70;
                Star(a,b,i%3==0?2:1,i%2==0?White:Gold);
            }
            Box(65,222,188,64,0xff32224c);Box(65,222,188,2,0xffb46bb3);
            for(int i=0;i<5;i++)Box(65,230+i*11,188,1,0xff493467);
            Panel(90,238,138,21,Ink);Panel(90,233,138,22,0xff9868ad);
            Panel(92,233,134,20,0xff80e0dc);Panel(94,233,130,17,0xff72548e);
            Panel(111,236,96,11,0xff332348);
            int bob=Motion?(int)(Math.Sin(t*3)*1.4):0;
            for(int j=0;j<44;j++)for(int i=0;i<32;i++){
                uint c=model.Image[j*32+i];if(c==0)continue;
                Box(95+i*4,69+j*4+(j<34?bob:0),4,j==33?4-bob:4,c);
            }
            }
            Center(tryName.Length>0?tryName:"OWNER",159,266,2,Gold);
            for(int n=0;n<10;n++){
                int y=FirstRow+n*RowStep;
                bool focus=Selection==n,over=lastX>=270&&lastX<580&&lastY>=y&&lastY<y+22;
                Panel(270,y,310,21,focus?0xff554266:over?0xff403055:0xff2d2346);
                if(focus)Box(270,y+3,3,15,Gold);
                Text(tryClassic&&n==7?"APRON":fields[n],280,y+7,1,focus?Gold:Lilac);
                if(tryClassic&&n==7){
                    bool hover=over&&lastX<357;
                    Panel(316,y+3,35,15,hover?White:tryApron?Mint:0xff705782);
                    Center(tryApron?"ON":"OFF",333,y+7,1,hover||tryApron?Ink:White);
                }
                if(n==2)Text(cutNumbers[Array.IndexOf(cutOrder,trial[2])],315,y+7,1,trial[2]>=8?Mint:Lilac);
                if(n==0){
                    Text(tryName,382,y+4,2,White);
                    if(tryName.Length==0)Text("ENTER A NAME",390,y+7,1,Gold);
                    if(focus&&(!Motion||t%1<.55f))Box(382+tryName.Length*12,y+4,2,14,Mint);
                    Text("EDIT",546,y+7,1,Mint);continue;
                }
                Text("<",360,y+4,2,focus?Gold:Mint);Text(">",562,y+4,2,focus?Gold:Mint);
                if(dyes[n]==null){
                    string[] values=tryClassic&&n==2?classicHair:tryClassic&&n==4?classicFace:stylesByRow[n];
                    bool modern=n==2&&trial[2]>=8;
                    string label=modern?seoulCuts[trial[2]-8]:values[trial[n]];
                    if(tryClassic&&n==5&&trial[5]==0)label="BUTTON UP";
                    Center(label,468,y+7,1,modern?Mint:White);
                }
                else for(int k=0;k<8;k++){
                    int x=ChipX+22*k;
                    bool pick=trial[n]==k&&(!tryClassic||n!=7||tryApron);
                    Box(x+1,y+1,20,19,pick?White:Ink);
                    Box(x+3,y+3,16,15,dyes[n][k]);
                    if(pick){Box(x+8,y+15,6,4,Ink);Box(x+9,y+16,4,2,Gold);}
                }
            }
            DesignButton(10,60,113,"RANDOMIZE",0xffa084b7);
            DesignButton(11,179,79,"RESET",0xffa084b7);
            DesignButton(12,270,105,fromStreet?"CANCEL":"BACK",0xffa084b7);
            DesignButton(13,382,198,fromStreet?"SAVE CHARACTER":"OPEN STREET",tryName.Length==0?Lilac:Mint);
        }

        void RefreshOwner(){
            cachedAwning=-1;
            if(carts[0]==null)return;
            for(int k=0;k<4;k++)Array.Copy(cleanCarts[k],carts[k],carts[k].Length);
            if(classic){
                illustration.Build(outfit,dyes,0,apron);illustration.Dress(carts);
                Array.Copy(illustration.Badge,savedBadge,savedBadge.Length);
                return;
            }
            owner.Build(outfit,dyes,illustration);
            // Restore the cart before each change. Preserve the pans and utensils
            // in front of the cook and the awning above their head.
            for(int n=0;n<4;n++){
                uint[] surface=carts[n];
                for(int j=0;j<33;j++)for(int i=0;i<32;i++){
                    int x=i+46,y=j+35,p=y*size[0]+x;
                    if(illustration.UnderTrim(x,y)||(y>65&&x<53)||(y>59&&x>71)||(y>64&&x>68))continue;
                    uint c=owner.Image[j*32+i];
                    if(c==0){
                        c=props[0][p];
                        if(y>=38&&x>=51&&x<=73&&(y>=42||x>=55&&x<68))
                            c=props[0][y*size[0]+(y<55?75:44)];
                        if(y>=57&&x>=47&&x<=51)c=props[0][y*size[0]+44];
                    }
                    surface[p]=c;
                }
            }
        }
        void OwnerButton(){
            bool hover=px>=141&&px<266&&py>=9&&py<44;
            Card(141,9,125,35,hover?Gold:0xffa87eac);
            for(int y=0;y<25;y++)for(int x=0;x<32;x++){
                uint c=classic?savedBadge[y*32+x]:owner.Image[y*32+x];
                if(c!=0)Pixels[(y+13)*W+x+144]=c;
            }
            Text(ownerName,179,17,1,White);Text("C  /  EDIT",179,29,1,hover?Gold:Mint);
        }
    }
}
