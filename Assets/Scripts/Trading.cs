using System;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        internal FoodCart shop=new FoodCart();
        int tab;
        double accumulator;
        const double DeliverySeconds=1.8;
        double deliveryLeft;
        readonly int[] delivered=new int[10];
        int deliveryCost,deliveryCount;
        int kitDish;
        internal bool Delivering{get{return deliveryLeft>0;}}
        bool AtCounter{get{return tab==1&&!Delivering;}}
        bool closePrompt;
        readonly string[] sections={"STREET","COUNTER","SUPPLIERS","INVENTORY","MENU","FINANCE"};
        readonly string[] tierNotes={"QUARTER PACK / 140%","HALF PACK / 115%","1 PACK / 100%","3 PACKS / 80%","6 PACKS / 65%"};
        readonly string[] portions={"100G RICE / 40G SAUCE / 16G FISH CAKE / 6G ONION / CUP + PICK",
            "1 ODENG STICK / 4G BROTH MIX / CUP","50G FILLED MIX / 5ML OIL / CUP"};
        const uint Plum=0xff463361,Muted=0xff392b53,Line=0xff705485,Peach=0xffff9f89;
        void RestoreShop(string data){
            ResetTurns();
            shop=FoodCart.Decode(data);
            tab=shop.Closed?5:shop.Open?1:0;
            ViewingUnlocks=readingOrder=closePrompt=false;accumulator=0;deliveryLeft=0;
        }
        void AdvanceShop(double elapsed){
            // Only the receipt is transient. The purchase and the next lesson
            // are committed together before this real-time pause begins.
            if(Delivering){
                deliveryLeft=Math.Max(0,deliveryLeft-Math.Max(0,elapsed));
                return;
            }
            if(Current!=Page.World||paused||tab>=2||closePrompt||ReadingPanel||elapsed<=0)return;
            accumulator+=Math.Min(.5,elapsed)*shop.Speed;
            while(accumulator>=.099999){
                accumulator-=.1;
                if(Practicing){
                    // Only the pan and first guest need time. Let players read
                    // at their own pace without losing a sale or starting a rush.
                    // The short tutorial skips Finance. Finish the handoff on
                    // either path without advancing the shift behind the receipt.
                    if((lesson==Lesson.Finance||lesson==Lesson.Receipt)&&shop.DepartTime>0)
                        shop.DepartTime--;
                    if(!LessonWaiting)continue;
                }
                shop.Step();UpdateTurns(true);
                if(shop.Closed){FinishShift();break;}
            }
        }
        void SetTab(int n){
            if(shop.Closed&&n!=5)return;
            if(!shop.Closed&&!HasTab(n))return;
            if(n!=1)deliveryLeft=0;
            tab=n;place=-1;closePrompt=false;hidden=false;
            shop.MessageLife=0;
        }
        void FinishShift(){
            shop.Close();SetTab(5);paused=false;CommitProgress();
        }
        void NewNight(){
            shop.Tomorrow();SetTab(1);paused=false;CommitProgress();
        }
        bool TradeKey(Key key){
            if(ReadingPanel){if(key==Key.Back)ViewingUnlocks=readingOrder=false;return true;}
            if(Delivering)return true;
            if(key==Key.Back){
                if(shop.Closed){LeaveStreet();return true;}
                if(closePrompt){closePrompt=false;return true;}
                if(tab==6){SetTab(1);return true;}
                if(tab!=0){SetTab(0);return true;}
            }
            if(key==Key.Accept&&tab==1&&!closePrompt){
                CounterAction();return true;
            }
            return false;
        }
        bool In(int x,int y,int w,int h){return px>=x&&px<x+w&&py>=y&&py<y+h;}
        void CounterAction(){
            if(paused){paused=false;return;}
            if(shop.Open){
                if(shop.Count>0&&shop.Ready[shop.Queue[0].Food]==0){
                    int d=shop.Queue[0].Food;
                    if(shop.Making[d]==0&&!shop.Cook(d,1))SetTab(2);
                }else shop.Serve();
            }else if(!shop.Offered[0]&&!shop.Offered[1]&&!shop.Offered[2])SetTab(4);
            else if(CanStart()&&shop.Start())CommitProgress();
        }
        bool CanStart(){return shop.CanStart();}
        bool TradeClick(int x,int y){
            px=x;py=y;
            if(UnlockClick()||OrderClick())return true;
            if(Delivering)return true;
            if(closePrompt){
                if(In(198,196,116,27))closePrompt=false;
                else if(In(326,196,116,27))FinishShift();
                return true;
            }
            if(shop.Closed){
                if(In(408,275,180,26))NewNight();
                else if(In(600,9,32,27))LeaveStreet();
                return true;
            }
            if(In(141,9,125,35)||In(568,9,62,27))return false;
            if(In(521,9,42,35)){shop.Speed=shop.Speed%3+1;return true;}
            if(tab==0&&place>=0)return false;
            if(In(10,322,582,29)){
                int n=(x-10)/97;
                if((x-10)%97<93&&n<VisibleTabs)SetTab(TabAt(n));return true;
            }
            if(tab==0){
                if(In(10,278,220,35)){SetTab(1);return true;}
                return false;
            }
            if(tab==1){
                if(shop.Level>0&&In(142,283,118,25)){
                    gearSelection=-1;SetTab(6);return true;
                }
                if(In(413,86,205,126)){
                    int d=(y-86)/42;
                    if(d<shop.DishCount&&(y-86)%42<34){
                        int row=88+42*d;
                        if(shop.Timer[d]>0){
                            if(shop.CanAddPan(d)&&In(581,row,36,31))shop.Cook(d,Math.Min(5,shop.Possible(d)));
                        }else if(shop.Has(FoodCart.Pan)){
                            if(In(528,row,28,31))shop.Cook(d,1);
                            if(In(559,row,28,31))shop.Cook(d,5);
                            if(In(590,row,28,31))shop.Cook(d,10);
                        }else if(x>=581)shop.Cook(d,5);
                        else if(x>=540)shop.Cook(d,1);
                    }
                }
                if(In(412,272,207,28))CounterAction();
                if(shop.Level>0&&In(421,60,90,19))shop.AutoCook=!shop.AutoCook;
                if(shop.Level>0&&In(517,60,96,19))shop.AutoServe=!shop.AutoServe;
                if(In(270,283,110,25)&&shop.Open)closePrompt=true;
                return true;
            }
            if(tab==6){GearClick();return true;}
            if(tab==2){
                if(shop.Level<3){KitClick();return true;}
                if(In(355,62,24,21)||In(575,62,24,21)){
                    shop.Vendor=(shop.Vendor+(x<400?4:1))%5;shop.Reprice();shop.MessageLife=0;
                }else if(In(42,108,557,151)){
                    int side=x>=323?1:0,i=(y-108)/30+5*side;
                    if((y-108)%30<27&&i<5+5*side&&x>=238+side*281&&x<312+side*281){
                        if(shop.Buy(i)){shop.Say("DELIVERED "+shop.Goods[i]);CommitProgress();}
                    }
                }else if(In(44,275,130,26))shop.AutoStock=!shop.AutoStock;
                else if(In(409,275,184,26)){
                    Array.Copy(shop.Stock,delivered,delivered.Length);
                    int price=shop.Basket;
                    if(shop.BuyEmpty()){
                        deliveryCost=price;deliveryCount=0;
                        for(int i=0;i<delivered.Length;i++){
                            delivered[i]=shop.Stock[i]-delivered[i];
                            if(delivered[i]>0)deliveryCount++;
                        }
                        SetTab(1);deliveryLeft=DeliverySeconds;
                        CommitProgress();
                    }
                }
            }else if(tab==3){
                if(In(410,275,180,26))SetTab(2);
            }else if(tab==4){
                for(int d=0;d<shop.DishCount;d++){
                    int yy=95+d*57;
                    if(In(210,yy,58,21))shop.Offered[d]=!shop.Offered[d];
                    if(In(278,yy,28,21))shop.SetPrice(d,-100);
                    if(In(390,yy,28,21))shop.SetPrice(d,100);
                    if(In(428,yy,65,21))shop.MarketPrice(d);
                }
                if(In(410,275,180,26))SetTab(1);
            }else if(tab==5){
                if(In(408,275,180,26)){
                    if(shop.Open)closePrompt=true;else SetTab(1);
                }else if(shop.CanBorrow&&In(45,275,164,26)){shop.Borrow();CommitProgress();}
            }
            return true;
        }

        // All numeric HUD glyphs are drawn directly, without formatting
        // a new string every frame.
        void Digit(char c,int right,int y,int k,uint color){
            int[] rows=Font[c];
            for(int j=0;j<7;j++)for(int i=0;i<5;i++)if((rows[j]&(16>>i))!=0)
                Box(right-5*k+i*k,y+j*k,k,k,color);
        }
        void Amount(long n,int right,int y,uint color,bool won=true,int k=1){
            bool negative=n<0;if(negative)n=-n;
            int digits=0;
            do{
                if(won&&digits>0&&digits%3==0){Digit(',',right,y,k,color);right-=5*k;}
                Digit((char)('0'+n%10),right,y,k,color);right-=6*k;n/=10;digits++;
            }while(n>0);
            if(won){Digit('\u20a9',right,y,k,color);right-=6*k;}
            if(negative)Digit('-',right,y,k,color);
        }
        void Clock(int x,int y){
            int minutes=1080+shop.Steps/5;
            Digit((char)('0'+minutes/600),x+5,y,1,White);
            Digit((char)('0'+minutes/60%10),x+11,y,1,White);
            Text(":",x+12,y,1,Lilac);
            Digit((char)('0'+minutes%60/10),x+23,y,1,White);
            Digit((char)('0'+minutes%10),x+29,y,1,White);
        }
        void TradeHeader(){
            Card(271,9,245,35,Line);
            Text("CASH",280,16,1,Lilac);
            Amount(shop.Cash,365,28,Gold);
            Box(374,15,1,23,Line);
            Text("NIGHT",383,16,1,Lilac);Amount(shop.Night,437,16,White,false);
            Clock(383,28);
            string state=shop.Closed?"CLOSED":paused||closePrompt||ReadingPanel||tab>=2||Delivering?"PAUSED":!shop.Open?"PREP":shop.Rush?"RUSH":"OPEN";
            Panel(446,16,61,20,shop.Rush&&shop.Open?0xff923e56:Plum);
            Center(state,476,23,1,shop.Open&&!paused?Mint:Gold);
            TradeButton(521,9,42,35,shop.Speed==1?"1X":shop.Speed==2?"2X":"3X",Plum);
        }
        void TradeButton(int x,int y,int w,int h,string label,uint color){
            bool hot=In(x,y,w,h);
            bool bright=color==Gold||color==Mint||color==Peach;
            Panel(x,y+2,w,h,Ink);Panel(x,y,w,h,hot?White:bright?color:Line);
            Panel(x+1,y+1,w-2,h-2,hot?Gold:color);
            Center(label,x+w/2,y+(h-7)/2,1,hot||bright?Ink:White);
        }
        // Tiny hand-drawn menu icons, also used in the queue and receipt.
        void Dish(int d,int x,int y){
            const uint red=0xffed5942,toast=0xffce6b34;
            if(d==0){
                Box(x+1,y+7,20,10,Ink);Box(x+4,y+16,14,4,Ink);
                Box(x+2,y+8,18,7,White);Box(x+5,y+14,12,4,Peach);
                Box(x+1,y+6,20,6,red);Box(x+4,y+4,14,3,red);
                for(int i=0;i<3;i++){
                    int a=x+3+6*i,b=y+7-(i%2)*3;
                    Box(a,b,5,3,Gold);Box(a+1,b,3,1,White);
                }
                Box(x+7,y+5,3,2,0xff70ce70);Box(x+13,y+10,2,2,0xff70ce70);
                Box(x+17,y,2,6,Gold);
            }else if(d==1){
                for(int i=0;i<18;i++)Box(x+1+i,y+19-i,3,2,Gold);
                for(int i=0;i<4;i++){
                    int a=x+3+i*3,b=y+10-i*3;
                    Box(a-1,b,10,5,Ink);Box(a,b,8,5,toast);Box(a,b,8,3,Gold);Box(a,b,4,1,White);
                    Box(a+7,b+2,2,2,Peach);
                }
            }else{
                Panel(x,y+2,22,17,Ink);Panel(x+1,y+3,20,15,toast);
                Panel(x+2,y+3,18,12,Gold);Panel(x+5,y+5,13,9,0xffed983d);
                Box(x+5,y+5,7,2,White);Box(x+3,y+7,2,3,White);
                for(int i=0;i<5;i++)Box(x+6+i*2,y+9+(i*3)%4,2,2,toast);
            }
        }
        void DrawGuests(){
            if(!shop.Open)return;
            for(int i=shop.Count-1;i>=0;i--){
                var g=shop.Queue[i];
                int x=772+18*i+g.Walk*4,y=FloorY(x)+99;
                Walker(g.Type,x,99,-1,Motion&&g.Walk>0?ambient:0);
                if(hidden)continue;
                int a=SX(x),b=SY(y-34)-26;
                if(a<0||a>640||b<45)continue;
                Card(a-14,b,28,24,i==0?Gold:Mint);Dish(g.Food,a-11,b+1);
                Box(a-1,b+24,3,3,Gold);
                Box(a-10,b+21,20*(g.Limit-g.Wait)/g.Limit,2,g.Wait*4>g.Limit*3?Pink:Mint);
            }
            if(shop.DepartTime>0){
                int n=22-shop.DepartTime;
                int x=772+shop.DepartSlot*18+n*2,y=FloorY(x)+106+n*2;
                Walker(shop.Depart,x,y-FloorY(x),1,Motion?ambient:0);
                if(!hidden){
                    int a=SX(x),b=SY(y-34)-18;
                    if(shop.Payment>0){
                        if(Motion){
                            int start=SX(759),end=SX(784);
                            int u=Math.Min(10,n),cx=start+(end-start)*u/10,cy=SY(CartFeet-38)-u*(10-u)/2+u*3;
                            if(n<=10)Dish(shop.LastSale,cx-12,cy-14);
                            Star(a-35,b+6,3,Gold);Star(a+35,b+12,2,White);
                        }
                        Card(a-29,b,58,17,Mint);Text("+",a-22,b+5,1,Mint);Amount(shop.Payment,a+21,b+5,Mint);
                    }else{
                        Card(a-48,b,96,17,Peach);Center(shop.Thoughts[shop.Reason],a,b+5,1,Peach);
                    }
                }
            }
        }
        void DimStreet(){
            for(int i=0;i<Pixels.Length;i++)Pixels[i]=0xff08091c+((Pixels[i]>>2)&0x003f3f3f);
        }
        void TradeScreen(){
            if(tab==0){
                Card(10,278,220,35,Gold);
                Text(!shop.Open?"BEFORE OPENING":shop.Count==0?"OPEN FOR ORDERS":"ORDER WAITING",20,285,1,Lilac);
                Text("GO TO COUNTER  >",20,298,1,Gold);
                MiniCart(181,278,Awning);
            }else if(AtCounter)Counter();
            else{
                for(int y=48*W;y<320*W;y++)Pixels[y]=0xff08091c+((Pixels[y]>>2)&0x003f3f3f);
                Card(29,52,582,260,tab==5?Gold:0xffb287bd);
                if(Delivering&&shop.Level<3)KitDelivery();
                else if(Delivering)DeliveryReceipt();
                else if(tab==2&&shop.Level<3)KitStore();
                else if(tab==2)Supplier();
                if(tab==3)Inventory();
                if(tab==4)MenuBoard();
                if(tab==5)Receipt();
                if(tab==6)GearStore();
            }
            if(!shop.Closed&&shop.Level<3&&!Practicing)GrowthBar();
            if(!shop.Closed)for(int i=0;i<VisibleTabs;i++){
                int x=10+97*i;
                int id=TabAt(i);
                bool selected=(Delivering?2:tab)==id;
                TradeButton(x,322,93,28,id==2&&shop.Level<3?"SUPPLIES":sections[id],selected?Mint:Muted);
                if(selected)Box(x+8,348,77,2,White);
            }
            EveningNews();
            if(GroupVisible)GroupCard();
            if(ViewingUnlocks)UnlockPanel();
            if(closePrompt){
                DimStreet();Card(171,117,298,122,Gold);
                Center("CLOSE EARLY?",320,133,2,Gold);
                Center(shop.Pending?"YOUR GROUP BOOKING WILL BE LOST.":"WAITING GUESTS LEAVE.",320,161,1,White);
                Center(shop.Has(FoodCart.Warmer)?"WARMER SAVES UP TO 3 FRESH CUPS PER DISH.":"FOOD IN PANS AND ON TRAYS GOES TO WASTE.",320,174,1,White);
                TradeButton(198,196,116,27,"KEEP OPEN",Mint);
                TradeButton(326,196,116,27,"CLOSE NIGHT",Peach);
            }
        }

        void FoodName(FoodCart.FoodLabel label,int x,int top,int gap=13){
            Text(label.Name,x,top+2,1,White);
            Text(label.English,x,top+gap,1,AtCounter?0xffe0d8fb:Lilac);
        }
        void Counter(){
            Card(389,51,241,259,Gold);
            if(shop.Level==0)Text("TODAY'S SPECIAL",402,66,1,Gold);
            else{
                TradeButton(421,60,90,19,shop.AutoCook?"COOK AUTO":"COOK MANUAL",shop.AutoCook?Mint:Plum);
                TradeButton(517,60,96,19,shop.AutoServe?"SERVE AUTO":"SERVE MANUAL",shop.AutoServe?Mint:Plum);
            }
            for(int d=0;d<shop.DishCount;d++){
                int y=86+d*42;
                bool cooking=shop.Timer[d]>0;
                bool wanted=shop.Count>0&&shop.Queue[0].Food==d;
                Panel(397,y,223,36,wanted?0xff51334d:0xff32254d);
                if(wanted)Box(397,y+4,2,28,Gold);
                Dish(d,400,y+6);FoodName(shop.Dishes[d],425,y+2);
                Text("READY",425,y+26,1,Mint);Amount(shop.Ready[d],474,y+26,Mint,false);
                if(cooking){
                    bool extra=shop.CanAddPan(d);
                    int w=extra?37:72;
                    Text(extra?"PAN":"COOKING",535,y+7,1,Gold);Amount(shop.Making[d],535+w,y+7,Gold,false);
                    Box(536,y+21,w,4,Ink);
                    Box(536,y+21,w-w*shop.Timer[d]/shop.DurationFor(d),4,Gold);
                    if(extra){
                        int n=Math.Min(5,shop.Possible(d));
                        TradeButton(581,y+2,36,31,extraLabels[n],n>0?Plum:Ink);
                    }else if(shop.ExtraDish==d){
                        Box(536,y+27,w,3,Ink);
                        Box(536,y+27,w-w*shop.ExtraTime/shop.CookTicks(d,shop.ExtraQty),3,Mint);
                    }
                }else{
                    if(shop.Level>0){
                        Text("/",480,y+26,1,Lilac);
                        Amount(shop.Possible(d),510,y+26,shop.Possible(d)==0?Pink:White,false);
                    }
                    if(shop.Has(FoodCart.Pan)){
                        TradeButton(528,y+2,28,31,"+1",shop.Possible(d)>0?Plum:Ink);
                        TradeButton(559,y+2,28,31,"+5",shop.Possible(d)>=5?Plum:Ink);
                        TradeButton(590,y+2,28,31,"+10",shop.Possible(d)>=10?Plum:Ink);
                    }else{
                        TradeButton(540,y+2,37,31,"+1",shop.Possible(d)>0?Plum:Ink);
                        TradeButton(581,y+2,36,31,"+5",shop.Possible(d)>=5?Plum:Ink);
                    }
                }
            }
            if(shop.Level==0)FirstCounter();
            Box(413,211,206,1,Line);
            string label;
            if(!shop.Open){
                Text("OPEN 18:00   /   CLOSE 24:00",417,222,1,Gold);
                if(shop.Level==0){
                    Text(CanStart()?"OPEN WHEN READY.":"ONE PACK MAKES 5 CUPS.",417,240,1,White);
                    Text(CanStart()?"SERVE EACH GUEST IN LINE.":"BUY A PACK TO BEGIN.",417,253,1,White);
                }else{
                    Text(CanStart()?"COOK WITH +1 OR +5. OPEN WHEN":"BUY STOCK FOR A LISTED DISH.",417,240,1,White);
                    Text(CanStart()?"READY. TAP SERVE FOR EACH SALE.":"CHECK YOUR MENU.",417,253,1,White);
                }
                  label="OPEN FOR BUSINESS";
                if(!shop.Offered[0]&&!shop.Offered[1]&&!shop.Offered[2])label="CHOOSE MENU ITEMS";
            }else if(shop.Count==0){
                Text("READY FOR THE NEXT GUEST",418,224,1,Mint);
                Text("SOLD",418,245,1,Lilac);Amount(shop.Served,467,245,White,false);
                Amount(shop.Revenue,607,245,Gold);
                label="WAITING FOR ORDERS";
            }else{
                var g=shop.Queue[0];int d=g.Food;
                Text(shop.People[g.Type],417,216,1,Lilac);
                Text("IN LINE",539,216,1,Lilac);Amount(shop.Count,605,216,Mint,false);
                FoodName(shop.Dishes[d],417,227);Amount(g.Ticket,605,233,Gold);
                Text("PATIENCE",417,252,1,Lilac);Box(477,253,130,5,Muted);
                Box(477,253,130*(g.Limit-g.Wait)/g.Limit,5,g.Wait*4>g.Limit*3?Pink:Mint);
                label=g.Walk>0?"APPROACHING":shop.Ready[d]>0?"SERVE ORDER  >":
                    shop.Making[d]>0?"COOKING":shop.Possible(d)>0?"COOK ORDER":"GET SUPPLIES";
            }
            if(!paused&&!shop.Open&&!CanStart()&&label=="OPEN FOR BUSINESS")
                Center(shop.Level<3?"USE THE SUPPLIES TAB":"USE THE SUPPLIERS TAB",515,282,1,Mint);
            else TradeButton(412,272,207,28,paused?"RESUME":label,shop.Open&&shop.Count==0?Muted:Gold);
            if(shop.Level>0)TradeButton(142,283,118,25,"UPGRADES",Plum);
            if(shop.Open)TradeButton(270,283,110,25,"CLOSE EARLY",Plum);
            if(shop.MessageLife>0){
                Card(14,54,270,23,Gold);Text(shop.Message,24,62,1,Gold);
            }else{
                Card(14,54,177,23,Line);
                if(shop.Open){
                    Text("SALES",23,62,1,Lilac);Amount(shop.Revenue,120,62,Gold);
                    Text("QTY",135,62,1,Lilac);Amount(shop.Served,179,62,Mint,false);
                }else Text(shop.Level==0?"PREPARE YOUR FIRST CUP":"READY  /  CAN MAKE",24,62,1,White);
                if(shop.Open){Box(19,72,165,2,Plum);Box(19,72,165*shop.Steps/FoodCart.Duration,2,Mint);}
            }
        }
        void DeliveryReceipt(){
            Text("SUPPLIES DELIVERED",45,65,2,Mint);
            Text("PAID",308,69,1,Lilac);Amount(deliveryCost,401,69,Gold);
            Text("CASH LEFT",424,69,1,Lilac);Amount(shop.Cash,585,69,White);
            for(int col=0;col<2;col++){
                int x=42+col*281;
                Text("GOODS",x+7,94,1,Lilac);Text("ADDED",x+110,94,1,Mint);
                Text("IN STOCK",x+203,94,1,White);
                for(int j=0;j<5;j++){
                    int i=5*col+j,y=108+j*30;
                    bool added=delivered[i]>0;
                    Panel(x,y,273,27,added?0xff243e4e:Muted);
                    FoodName(shop.Goods[i],x+6,y+3);
                    if(added){
                        Text("+",x+102,y+10,1,Mint);
                        Amount(delivered[i],x+141,y+10,Mint,false);
                        Text(shop.Unit[i],x+145,y+10,1,Mint);
                    }else Text("-",x+121,y+10,1,Lilac);
                    Amount(shop.Stock[i],x+232,y+10,White,false);
                    Text(shop.Unit[i],x+236,y+10,1,White);
                }
            }
            Amount(deliveryCount,61,277,Mint,false);
            Text(deliveryCount==1?"ITEM RESTOCKED":"ITEMS RESTOCKED",68,277,1,White);
            Text("NEXT   /   COUNTER  >",463,277,1,Gold);
            Box(46,294,547,4,Muted);
            Box(46,294,(int)(547*(1-deliveryLeft/DeliverySeconds)),4,Mint);
        }
        void Supplier(){
            bool practice=lesson==Lesson.Restock;
            if(practice){
                Panel(42,59,554,29,Muted);
                Text("LOW MEANS YOU HAVE TOO LITTLE FOR ONE SERVING.",50,64,1,Peach);
                Text("RESTOCK LOW BUYS THE QTY SHOWN FOR EACH LOW ITEM.",50,76,1,White);
                Box(362,63,1,21,Line);
                Text("RESTOCK LOW IS A ONE-TIME ORDER.",376,64,1,Gold);
                Text("AUTO STOCK REORDERS DURING SERVICE.",376,76,1,Mint);
            }else{
                Text("SUPPLIERS",45,65,2,White);
                Text(tierNotes[shop.Vendor],207,69,1,Gold);
                TradeButton(355,62,24,21,"<",Plum);TradeButton(575,62,24,21,">",Plum);
                Center(shop.Source[shop.Vendor],477,69,1,Mint);
            }
            int lowCount=0;
            for(int col=0;col<2;col++){
                int x=42+col*281;
                Text("GOODS",x+7,94,1,Lilac);Text("QTY",x+106,94,1,Lilac);
                Text("LEFT",x+148,94,1,Lilac);Text("BUY",x+221,94,1,Gold);
                for(int j=0;j<5;j++){
                    int i=5*col+j,y=108+j*30;
                    Panel(x,y,273,27,j%2==0?Muted:0xff312549);
                    FoodName(shop.Goods[i],x+6,y+3);
                    Amount(shop.OrderSize(i),x+123,y+10,Mint,false);
                    Text(shop.Unit[i],x+126,y+10,1,Mint);
                    bool low=shop.Low(i);
                    Amount(shop.Stock[i],x+184,y+(low?4:10),low?Peach:White,false);
                    if(low){
                        lowCount++;
                        Text("LOW",x+166,y+16,1,Peach);
                    }
                    bool hot=In(x+196,y,74,27);
                    Panel(x+196,y+2,74,23,hot?Gold:Plum);
                    Amount(shop.Bundle(i),x+258,y+10,hot?Ink:shop.Bundle(i)>shop.Cash?Pink:Gold);
                }
            }
            RestockPreview(lowCount,practice);
        }
        void RestockPreview(int count,bool practice){
            int due=shop.Basket;
            bool shortfall=due>shop.Cash,hover=In(409,275,184,26);
            Amount(count,57,262,Peach,false);
            Text(count==1?"LOW ITEM":"LOW ITEMS",63,262,1,Peach);
            Text("CASH",141,262,1,Lilac);Amount(shop.Cash,249,262,White);
            if(due>0){
                Text(shortfall?"SHORT BY":"AFTER ORDER",269,262,1,Lilac);
                Amount(Math.Abs(shop.Cash-due),411,262,shortfall?Pink:Mint);
            }
            TradeButton(44,275,130,26,shop.AutoStock?"AUTO STOCK ON":"AUTO STOCK OFF",shop.AutoStock?Mint:Plum);
            if(practice){
                Text("ONE CUP NEEDS 100G OF RICE CAKES.",185,278,1,White);
                Text("WITH 80G LEFT, THEY WOULD BE LOW.",185,291,1,Peach);
            }else if(shop.MessageLife>0&&!hover)Text(shop.Message,185,285,1,Gold);
            else if(In(44,275,130,26)){
                Text("AUTO STOCK REORDERS DURING SERVICE",185,278,1,Mint);
                Text("WHILE YOU HAVE ENOUGH CASH.",185,291,1,Lilac);
            }else if(due>0){
                Text("LOW MEANS LESS THAN ONE SERVING.",185,278,1,Peach);
                Text("BUY THE QTY SHOWN FOR EACH LOW ITEM",185,291,1,White);
            }else{
                Text("NO ITEMS NEED RESTOCKING.",185,278,1,Mint);
                Text("CLICK A PRICE TO BUY MORE.",185,291,1,Lilac);
            }
            if(!practice)Text(due>0?"ONE-TIME ORDER":"NO ORDER NEEDED",458,262,1,Lilac);
            Panel(409,275,184,26,hover&&due>0?White:shortfall?Peach:due>0?Gold:Plum);
            uint ink=due==0?Lilac:Ink;
            Text(due>0?"RESTOCK LOW":"ALL STOCKED",419,285,1,ink);
            Amount(due,580,285,ink);
        }
        void Inventory(){
            Text("INVENTORY",45,65,2,White);
            Text("OLDEST FIRST   /   NIGHTS LEFT UNTIL EXPIRY",312,69,1,Lilac);
            for(int i=0;i<10;i++){
                int x=43+i/5*281,y=91+i%5*34;
                Panel(x,y,270,31,Muted);FoodName(shop.Goods[i],x+8,y+5);
                Amount(shop.Stock[i],x+141,y+7,Mint,false);Text(shop.Unit[i],x+144,y+7,1,Mint);
                int cap=shop.Pack[i]*FoodCart.Capacity,n=shop.Stock[i];
                Box(x+101,y+21,65,4,Ink);
                if(n>0)Box(x+101,y+21,Math.Max(1,n*65/cap),4,n<shop.Pack[i]/5?Peach:Mint);
                if(shop.Low(i))Text(n==0?"EMPTY":"LOW",x+185,y+7,1,Pink);
                else if(shop.Life[i]==0)Text("NO EXPIRY",x+185,y+7,1,Lilac);
                else{
                    Amount(shop.NightsLeft(i),x+195,y+7,shop.NightsLeft(i)==1?Peach:Gold,false);
                    Text("NIGHTS",x+201,y+7,1,Lilac);
                }
                Text("MAX",x+184,y+19,1,Lilac);Amount(cap,x+249,y+19,Lilac,false);
            }
            Text("VALUE INCL. PREP",48,279,1,Lilac);Amount(shop.StockValue,235,279,Gold);
            Text("PREPARED FOOD EXPIRES AT CLOSE.",48,292,1,White);
            TradeButton(410,275,180,26,"ORDER SUPPLIES  >",Gold);
        }
        void MenuBoard(){
            Text("MENU",45,65,2,White);
            Text("CHANGE BY 100 WON   /   AUTO ADDS 100 DURING RUSH",279,69,1,Lilac);
            for(int d=0;d<shop.DishCount;d++){
                int y=95+57*d;
                Panel(43,y-4,551,53,Muted);
                Dish(d,50,y+8);
                FoodName(shop.Dishes[d],81,y+1,15);
                TradeButton(210,y,58,21,shop.Offered[d]?"LISTED":"HIDDEN",shop.Offered[d]?Mint:Ink);
                TradeButton(278,y,28,21,"-",Plum);Amount(shop.Price[d],380,y+7,Gold);
                TradeButton(390,y,28,21,"+",Plum);
                TradeButton(428,y,65,21,shop.Automatic[d]?"AUTO":"MANUAL",shop.Automatic[d]?Mint:Plum);
                Text("EST. COST",518,y+2,1,Lilac);Amount(shop.Cost[d],572,y+14,Peach);
                Text(portions[d],81,y+32,1,Lilac);Text("FAIR",502,y+32,1,Lilac);
                Amount(shop.Fair[d],573,y+32,Mint);
            }
            Text(shop.Level<3?"ESTIMATED COST PER SERVING.":"COST USES THE SELECTED SUPPLIER.",46,278,1,Lilac);
            Text("QUEUED GUESTS KEEP THEIR QUOTED PRICE.",46,291,1,White);
            TradeButton(410,275,180,26,"BACK TO COUNTER  >",Gold);
        }
        void Ledger(string title,long value,int y,uint tint){
            Text(title,53,y,1,Lilac);Amount(value,290,y,tint);
        }
        void Receipt(){
            if(shop.Level<3){GrowthReceipt();return;}
            Text(shop.Closed?"CLOSING RECEIPT":"FINANCE",45,65,2,White);
            Text("NIGHT",344,69,1,Lilac);Amount(shop.Night,412,69,Gold,false);
            Text("SERVED",433,69,1,Lilac);Amount(shop.Served,496,69,Mint,false);
            Text("LOST",516,69,1,Lilac);Amount(shop.Lost,583,69,Peach,false);
            Panel(43,91,260,172,Muted);Panel(315,91,279,172,Muted);
            Ledger("SALES",shop.Revenue,101,Mint);
            Ledger("COST OF SALES",-shop.Consumed,116,White);Ledger("WASTE",-shop.Waste,131,Peach);
            Box(53,144,237,1,Line);Ledger("GROSS PROFIT",shop.Profit,151,shop.Profit>=0?Gold:Pink);
            Ledger("OPENING CASH",shop.Opening,174,White);
            Ledger("SUPPLY ORDERS",-shop.Spent,189,White);
            Ledger("ADVANCE LESS REPAYMENT",shop.Advance-shop.Repaid,204,White);
            Ledger("UPGRADES",-shop.Investment,219,White);
            Ledger("CASH NOW",shop.Cash,234,Mint);
            Ledger("CREDIT OWED",shop.Debt,249,Peach);
            for(int d=0;d<3;d++){
                int y=101+24*d;
                Dish(d,324,y-5);FoodName(shop.Dishes[d],352,y-6,12);
                Amount(shop.Sales[d],489,y+2,Mint,false);Amount(shop.Income[d],578,y+2,Gold);
            }
            Box(329,171,249,1,Line);Text("MISSED SALES",329,182,1,Peach);
            for(int i=0;i<5;i++){
                int x=329+i/3*130,y=200+i%3*20;
                Text(shop.Reasons[i],x,y,1,Lilac);Amount(shop.Miss[i],x+111,y,White,false);
            }
            if(shop.GroupSold>0){
                Panel(453,232,134,22,Ink);
                Text("GROUP NET",459,240,1,Lilac);
                long net=shop.GroupRevenue-shop.GroupCost;
                Amount(net,579,240,net>=0?Mint:Pink);
            }
            if(shop.CanBorrow){
                TradeButton(45,275,164,26,"BORROW 25,000 WON",Plum);
                Text("REPAY FROM CASH OVER 40K",219,285,1,Lilac);
            }else{
                Text(shop.Has(FoodCart.Warmer)?"WARMER SAVES 3 PER DISH FOR ONE NIGHT.":"UNUSED SUPPLIES STAY IN INVENTORY.",46,278,1,Lilac);
                Text("REMAINING STOCK",46,292,1,White);Amount(shop.StockValue,239,292,Gold);
            }
            TradeButton(408,275,180,26,shop.Closed?"NEXT NIGHT  >":shop.Open?"CLOSE EARLY":"BACK TO COUNTER",Gold);
        }
    }
}
