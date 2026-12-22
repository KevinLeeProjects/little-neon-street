using System;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        int gearSelection=-1;
        readonly string[] extraLabels={"-","+1","+2","+3","+4","+5"};
        readonly string[] gearNames={"QUICK STOVE","LARGE PAN","NEON SIGN","FOOD WARMER","FRIDGE","SIDE COUNTER"};
        readonly string[] gearNotes={"25% LESS COOK TIME","COOK 10 IN ONE BATCH","20% LESS TIME BETWEEN GUESTS",
            "KEEP 3 PER DISH FOR ONE NIGHT","NEW PERISHABLES LAST 2 EXTRA NIGHTS","SECOND PAN FOR THE SAME DISH"};
        void GearClick(){
            if(In(45,274,104,27)){SetTab(1);return;}
            for(int i=0;i<6;i++)if(In(44+i%2*279,88+i/2*56,273,51)){
                gearSelection=i;return;
            }
            if(gearSelection>=0&&In(424,274,171,27)&&shop.Install(gearSelection))CommitProgress();
        }
        void GearStore(){
            Text("CART UPGRADES",45,65,2,White);
            Text("CASH",448,69,1,Lilac);Amount(shop.Cash,589,69,Gold);
            for(int i=0;i<6;i++){
                int x=44+i%2*279,y=88+i/2*56;
                bool owned=shop.Has(i),locked=shop.Level<=i/2;
                uint tint=owned?Mint:locked?Lilac:Gold;
                Panel(x,y,273,51,i==gearSelection?Gold:In(x,y,273,51)?White:Line);
                Panel(x+1,y+1,271,49,i==gearSelection?Plum:Muted);
                GearIcon(i,x+9,y+14);
                Text(gearNames[i],x+41,y+10,1,locked?Lilac:White);
                Text(gearNotes[i],x+41,y+31,1,locked?Lilac:White);
                if(owned)Text("INSTALLED",x+206,y+10,1,Mint);
                else if(locked)Text(i<4?"WITH HOTTEOK":"WITH FINANCE",x+190,y+10,1,Lilac);
                else Amount(shop.Prices[i],x+260,y+10,tint);
            }
            TradeButton(45,274,104,27,"< COUNTER",Plum);
            int id=gearSelection;
            bool buy=id>=0&&shop.CanInstall(id);
            string hint=shop.Open?"INSTALL BEFORE OPENING.":id<0?"SELECT AN UPGRADE.":shop.Has(id)?"ALREADY INSTALLED.":
                shop.Level<=id/2?"REACH THE NEXT SALES GOAL.":
                shop.Making[0]+shop.Making[1]+shop.Making[2]>0?"WAIT FOR YOUR PANS TO FINISH.":
                !buy?"NOT ENOUGH CASH.":"ONE-TIME COST. KEPT EVERY NIGHT.";
            Text(hint,161,284,1,White);
            TradeButton(424,274,171,27,buy?"BUY & INSTALL":"INSTALL",buy?Gold:Muted);
        }
        void GearIcon(int i,int x,int y){
            const uint steel=0xffbebad5,metal=0xff746683,red=0xffde5242,blue=0xff467ea2;
            if(i==FoodCart.Sign){
                Box(x+10,y,3,22,Ink);Panel(x,y+2,26,17,Ink);Panel(x+1,y+3,24,15,Pink);
                Panel(x+2,y+4,22,13,Muted);Star(x+7,y+10,3,Gold);
                Box(x+12,y+8,9,2,Mint);Box(x+12,y+12,7,1,White);return;
            }
            if(i==FoodCart.Fridge){
                Panel(x+3,y,20,23,Ink);Panel(x+4,y+1,18,20,blue);
                Box(x+5,y+2,14,17,steel);Box(x+6,y+2,2,17,White);
                Box(x+4,y+9,17,2,Ink);Box(x+15,y+12,2,5,Muted);Star(x+12,y+5,3,blue);return;
            }
            if(i==FoodCart.Warmer){
                Panel(x,y+3,26,19,Ink);Box(x+2,y+5,22,14,0xff753639);
                for(int j=0;j<2;j++){
                    Box(x+2,y+11+j*6,22,1,Gold);
                    for(int k=0;k<3;k++)Box(x+4+k*7,y+8+j*6,5,3,Peach);
                }
                Box(x+1,y+3,24,3,red);Box(x+6,y+6,2,12,White);return;
            }
            if(i==FoodCart.Extension){
                Box(x+2,y+8,22,14,Ink);Box(x+4,y+10,18,9,metal);
                Box(x+6,y+11,14,7,Muted);Box(x+10,y+12,6,1,steel);
                Box(x,y+6,26,4,Ink);Box(x+1,y+7,24,2,Gold);
                Box(x+4,y+2,18,5,Ink);Box(x+5,y+3,16,2,red);return;
            }
            if(i==FoodCart.Stove){
                Panel(x+1,y+11,24,10,Ink);Box(x+3,y+12,20,6,metal);
                Box(x+5,y+14,3,3,Gold);Box(x+10,y+14,3,3,Peach);
                for(int k=0;k<3;k++){
                    int u=x+5+k*6;Box(u,y+5,4,6,blue);Box(u+1,y+3-k%2*2,2,7,Mint);
                }
            }else{
                Box(x,y+9,26,3,Ink);Panel(x+3,y+6,20,13,Ink);Panel(x+4,y+7,18,10,Gold);
                Box(x+5,y+8,16,6,red);
                for(int j=0;j<3;j++)Box(x+6+5*j,y+9+j%2*2,4,2,White);
                Box(x+7,y+15,6,2,Peach);
            }
        }
        void SideCounter(){
            int y=CartFeet-45;
            const uint wood=0xff8f4841;
            Tile(651,y+37,25,3,0xff45314a);
            for(int i=0;i<2;i++){
                int x=654+18*i;
                Tile(x,y+9,4,29,Ink);Tile(x+1,y+10,2,26,wood);
                Tile(x+1,y+34,2,2,Gold);
            }
            Tile(656,y+25,18,4,Ink);Tile(657,y+26,16,1,Peach);
            Tile(650,y+6,28,7,Ink);Tile(651,y+7,26,4,wood);
            Tile(651,y+7,26,1,Peach);Tile(653,y+10,22,1,0xffbf6943);
            Tile(652,y+2,24,5,Ink);Tile(653,y+2,22,3,Line);
            Tile(654,y,20,4,Ink);Tile(655,y+1,18,2,0xff958594);
            if(shop.ExtraDish>=0){
                Tile(657,y,14,3,Gold);Tile(659,y+1,10,1,0xffdc441a);
                Tile(656,y+5,16,1,Mint);
            }
        }
        void ColdBox(){
            int y=CartFeet-32;
            Tile(669,y+26,24,3,0xff433353);
            Tile(670,y+2,22,25,Ink);Tile(672,y,18,2,Ink);
            Tile(671,y+2,19,23,0xff537283);Tile(674,y+1,15,2,0xff91bbb7);
            Tile(672,y+3,14,19,0xffb4d5cf);Tile(673,y+4,2,16,0xffecf6df);
            Tile(671,y+10,16,2,0xff384968);Tile(682,y+13,2,5,Ink);
            Tile(677,y+6,5,1,0xff446a94);Tile(679,y+4,1,5,0xff446a94);
            for(int i=0;i<4;i++)Tile(688,y+14+i*2,2,1,Ink);
        }
        void OutfitCart(){
            if(shop.Installed==0)return;
            int cx=SX(720),feet=SY(CartFeet);
            if(cx< -160||cx>W+160||feet<0)return;
            // Keep the side burner and cold box clear of the wheels and queue.
            if(shop.Has(FoodCart.Sign)){
                int y=SY(CartFeet-99);
                Panel(cx-21,y,42,13,Ink);Panel(cx-20,y+1,40,11,Pink);
                Panel(cx-19,y+2,38,9,Muted);Text(shop.Open?"OPEN":"PREP",cx-12,y+3,1,shop.Open?Mint:Lilac);
                Star(cx-16,y+6,2,Gold);Star(cx+16,y+6,2,Gold);
            }
            if(shop.Has(FoodCart.Extension))SideCounter();
            if(shop.Has(FoodCart.Fridge))ColdBox();
            if(shop.Has(FoodCart.Warmer)){
                int top=CartFeet-51;
                Tile(680,top+16,17,2,0xff632f37);Tile(680,top,17,16,Ink);Tile(681,top+1,15,14,0xff763037);
                for(int k=0;k<2;k++){
                    Tile(681,top+7+k*6,15,1,Gold);
                    for(int j=0;j<3;j++)Tile(682+j*5,top+4+k*6,3,3,Peach);
                }
                Tile(681,top+1,15,2,0xffeb5534);Tile(683,top+3,1,10,White);
            }
            if(shop.Has(FoodCart.Pan)){
                Tile(713,CartFeet-39,25,3,0xff83362c);Tile(714,CartFeet-39,23,1,Gold);
                for(int i=0;i<2;i++){
                    int x=709+i*29;
                    Tile(x,CartFeet-44,5,4,Ink);Tile(x+1,CartFeet-43,3,2,Gold);
                }
            }
            if(shop.Has(FoodCart.Stove)){
                Tile(716,CartFeet-36,19,5,Ink);
                for(int j=0;j<4;j++)Tile(718+j*4,CartFeet-35,2,2,shop.Making[0]>0?Mint:Peach);
            }
        }
        void EveningNews(){
            if(tab>1||Practicing||Delivering||place>=0||shop.Level==0||shop.Closed||shop.EventKind==0)return;
            int y=GroupVisible?161:83;
            bool crowd=shop.Crowd,rain=shop.Rain;
            Card(14,y,156,37,crowd?Gold:Line);
            string title=crowd?(shop.EventKind==1?"PC CAFE FINALS":shop.EventKind==2?"TRAIN DELAY":"MOVIE LETS OUT"):
                rain?"RAIN / FEWER GUESTS":shop.ForecastKind==1&&shop.Steps<300?"RAIN 19:00 - 21:00":
                shop.ForecastKind==2?"COLD NIGHT":"CLEAR SKIES";
            int d=crowd?shop.EventKind-1:shop.ForecastKind==1&&shop.Steps<900?1:
                shop.ForecastKind==2?(shop.DishCount==3?2:0):-1;
            Text(title,23,y+8,1,crowd?Gold:White);
            Text(d<0?"NORMAL FOOT TRAFFIC":d==0?"MORE TTEOKBOKKI ORDERS":d==1?"MORE ODENG ORDERS":"MORE HOTTEOK ORDERS",23,y+22,1,Mint);
        }
        void Rainfall(float time){
            if(!Motion||!shop.Rain)return;
            int drift=(int)(time*132);
            for(int i=0;i<86;i++){
                int y=(i*97+drift)%360,x=(i*137-y/5+640)%640;
                if(Math.Abs(x-SX(720))<scale*56&&y>SY(CartFeet-116)&&y<SY(CartFeet))continue;
                Box(x,y,1,3,0xff92a4cc);Box(x-1,y+3,1,2,0xffbcd6e4);
            }
        }
    }
}
