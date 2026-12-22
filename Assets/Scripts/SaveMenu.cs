namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        int eraseIndex;
        readonly string[] slotNames={"01","02","03","04","05","06"};
        readonly string[] visits={"0/4","1/4","2/4","3/4","4/4"};
        int CardX(int n){return 55+n%2*269;}
        int CardY(int n){return 68+n/2*76;}
        void AskDelete(){
            if(Selection>=SlotCount||files[Selection]==null||storageOffline)return;
            eraseIndex=Selection;Show(Page.Erase);
        }
        void FileKey(Key key){
            if(Current==Page.Erase){
                if(key==Key.Back||key==Key.Accept){
                    if(key==Key.Accept&&Selection==1)DeleteFile(eraseIndex);
                    Show(Page.Files);Selection=eraseIndex;
                }else if(key!=Key.Delete)Selection=1-Selection;
                return;
            }
            if(key==Key.Back||key==Key.Accept&&Selection==SlotCount){Show(Page.Home);return;}
            if(key==Key.Delete){AskDelete();return;}
            if(key==Key.Accept){ChooseFile(Selection);return;}
            if(key==Key.Left||key==Key.Right){if(Selection<SlotCount)Selection^=1;return;}
            if(key==Key.Down)Selection=Selection==SlotCount?0:Selection>=4?SlotCount:Selection+2;
            if(key==Key.Up)Selection=Selection==SlotCount?4:Selection<2?SlotCount:Selection-2;
        }
        void FilePoint(int x,int y,bool pressed){
            if(Current==Page.Erase){
                if(!pressed||y<202||y>=231)return;
                if(x>=196&&x<312)Selection=0;
                else if(x>=328&&x<444)Selection=1;
                else return;
                FileKey(Key.Accept);return;
            }
            if(x>=55&&x<144&&y>=302&&y<330){
                Selection=SlotCount;if(pressed)FileKey(Key.Back);return;
            }
            for(int i=0;i<SlotCount;i++){
                int dx=x-CardX(i),dy=y-CardY(i);
                if(dx<0||dx>=261||dy<0||dy>=68)continue;
                Selection=i;
                if(pressed){
                    if(files[i]!=null&&dx>=200&&dy>=39)AskDelete();
                    else ChooseFile(i);
                }
                return;
            }
        }
        void FileAction(int x,int y,int w,string label,bool focus,uint color){
            Panel(x,y,w,27,focus?White:0xff785e93);
            Panel(x+2,y+2,w-4,23,focus?color:Slate);
            Center(label,x+w/2,y+10,1,focus?Ink:White);
        }
        void MiniCart(int x,int y,int styleIndex){
            uint c=paint[styleIndex];
            Box(x+4,y+8,32,24,Ink);Box(x+6,y+9,28,12,0xff733249);
            Box(x+7,y+22,26,7,c);Box(x+5,y+19,30,2,Gold);
            Box(x+9,y+31,5,4,Ink);Box(x+26,y+31,5,4,Ink);
            for(int i=0;i<7;i++){
                uint stripe=i%2==0?c:White;
                Box(x+3+i*5,y,5,7,stripe);Box(x+4+i*5,y+7,3,2,stripe);
            }
            Star(x+13,y+14,2,Gold);Star(x+27,y+14,2,Gold);
        }
        void DrawFile(int i){
            int x=CardX(i),y=CardY(i);var r=files[i];bool focus=Selection==i;
            Panel(x,y+2,261,68,Ink);
            Panel(x,y,261,68,focus?Gold:r==null?0xff50446c:0xff88699e);
            Panel(x+2,y+2,257,64,focus?0xff453153:r==null?0xff211c38:0xff30264b);
            uint accent=focus?Gold:Mint;
            Text(slotNames[i],x+12,y+9,1,accent);
            if(r==null){
                Box(x+25,y+28,3,17,accent);Box(x+18,y+35,17,3,accent);
                Text("NEW GAME",x+61,y+17,2,focus?White:Lilac);
                Text("EMPTY SLOT",x+61,y+42,1,Lilac);return;
            }
            if(r.Damaged){
                Text("UNREADABLE",x+61,y+14,2,Pink);Text("CHECK SAVE FILE",x+61,y+42,1,White);
            }else{
                MiniCart(x+9,y+23,r.Awning);
                Text(r.Stall,x+60,y+10,2,White);
                Text(r.Name,x+60,y+30,1,Mint);
                int c=0;for(int bit=0;bit<4;bit++)c+=(r.Seen>>bit)&1;
                if(InLesson(r.Tutorial))Text("TUTORIAL",x+148,y+30,1,Gold);
                Text(visits[c],x+231,y+12,1,Gold);
                Text(r.Recovered?"BACKUP AVAILABLE":r.Stamp,x+60,y+48,1,Lilac);
            }
            bool danger=lastX>=x+200&&lastX<x+261&&lastY>=y+39&&lastY<y+68;
            Panel(x+201,y+40,53,22,danger?Pink:0xff532843);
            Center("DELETE",x+227,y+48,1,danger?Ink:0xffffa4b1);
        }
        void FileScreen(){
            for(int k=0;k<Pixels.Length;k++)Pixels[k]=0xbb090621;
            if(Current==Page.Erase){
                var r=files[eraseIndex];
                Card(170,98,300,156,Pink);
                Center("DELETE SAVE "+slotNames[eraseIndex]+"?",320,117,2,Pink);
                Center(r.Damaged?"UNREADABLE FILE":r.Stall,320,146,2,White);
                Center("THIS CANNOT BE UNDONE",320,176,1,Lilac);
                FileAction(196,202,116,"CANCEL",Selection==0,Mint);
                FileAction(328,202,116,"DELETE",Selection==1,Pink);
                return;
            }
            Card(38,16,564,328,0xffab83b5);
            Star(65,41,5,Gold);Text("SAVE FILES",80,34,2,White);
            Text("AUTOSAVE EVERY 20 SEC",452,38,1,Mint);
            Box(55,57,530,1,0xff6d5184);
            for(int i=0;i<SlotCount;i++)DrawFile(i);
            FileAction(55,302,89,"< BACK",Selection==SlotCount,Gold);
            string status=storageOffline?"STORAGE UNAVAILABLE / SELECT TO RETRY":
                notice!=null&&now<noticeUntil?notice:"SELECT A SAVE TO PLAY OR AN EMPTY SLOT TO START";
            Text(status,581-status.Length*6,312,1,storageOffline?Pink:Lilac);
        }
        void SaveNotice(){
            if(active<0||(!saveFailed&&(hidden||notice==null||now>=noticeUntil)))return;
            int w=saveFailed?204:130;
            Card(320-w/2,51,w,20,saveFailed?Pink:Mint);
            Center(saveFailed?"SAVE FAILED / CHECK STORAGE":notice,320,58,1,White);
        }
    }
}
