using System;
using System.Collections.Generic;
using System.IO;

namespace LittleNeonStreet
{
    // One independent, offline business per slot. Money stays in whole won.
    // Only purchases allocate lots. Open hours advance in 100 ms steps.
    internal sealed partial class FoodCart
    {
        public const int Duration=1800,Capacity=12,MaxQueue=5;
        internal struct FoodLabel {
            public readonly string Name,English;
            public FoodLabel(string name,string english){Name=name;English="("+english+")";}
            public override string ToString(){return Name+" "+English;}
        }
        public readonly FoodLabel[] Goods={
            new FoodLabel("떡","RICE CAKES"),new FoodLabel("떡볶이 소스","SPICY SAUCE"),
            new FoodLabel("어묵","FISH CAKES"),new FoodLabel("대파","GREEN ONION"),
            new FoodLabel("오뎅꼬치","ODENG STICKS"),new FoodLabel("육수","BROTH MIX"),
            new FoodLabel("호떡 믹스","HOTTEOK MIX"),new FoodLabel("식용유","COOKING OIL"),
            new FoodLabel("종이컵","PAPER CUPS"),new FoodLabel("대나무 꼬치","BAMBOO PICKS")
        };
        public readonly string[] Unit={"G","G","G","G","PCS","G","G","ML","PCS","PCS"};
        public readonly int[] Pack={1500,2000,800,1000,20,500,400,1800,50,50};
        public readonly int[] LocalPrice={4400,13800,6400,6100,7900,7000,3980,8480,2320,1160};
        // In-game nights, not real food storage guidance. Zero = nonperishable.
        public readonly int[] Life={4,10,4,3,5,20,12,30,0,0};
        public readonly string[] Source={"CORNER SHOP","SUPERMARKET","LOCAL SUPPLIER","WHOLESALER","FACTORY"};
        public readonly int[] Minimum={1,1,1,3,6},Rate={140,115,100,80,65};
        public readonly FoodLabel[] Dishes={
            new FoodLabel("떡볶이 TTEOKBOKKI","SPICY RICE CAKES"),
            new FoodLabel("오뎅 ODENG","FISH CAKE SKEWER"),
            new FoodLabel("호떡 HOTTEOK","SWEET PANCAKE")
        };
        public readonly int[] Fair={2000,1000,1500},Price={2000,1000,1500};
        public readonly int[,] Recipe={
            {100,40,16,6,0,0,0,0,1,1},
            {0,0,0,0,1,4,0,0,1,0},
            {0,0,0,0,0,0,50,5,1,0}
        };
        public readonly bool[] Automatic=new bool[3],Offered={true,true,true};
        public readonly int[] Ready=new int[3],Making=new int[3],Timer=new int[3],
                              Sales=new int[3],Income=new int[3],Miss=new int[5],Cost=new int[3];
        public readonly string[] Reasons={"OVERPRICED","OVER BUDGET","SOLD OUT","LONG WAIT","CLOSED"};
        public readonly string[] People={"STUDENT","COMMUTER","REGULAR","TOURIST","FOODIE","LOCAL"};
        public readonly string[] Thoughts={"TOO EXPENSIVE","SHORT ON WON","SOLD OUT","CAN'T WAIT","CLOSING TIME"};
        public int Night=1,Speed=1,Vendor=2,Steps,NextGuest,Count;
        public long Cash=100000,Opening=100000,Spent,Revenue,Consumed,Waste,Debt,Advance,Repaid;
        public bool Open,Closed,AutoStock,AutoCook,AutoServe;
        public long Profit{get{return Revenue-Consumed-Waste;}}
        public int Served{get{return Sales[0]+Sales[1]+Sales[2];}}
        public int Lost{get{return Miss[0]+Miss[1]+Miss[2]+Miss[3]+Miss[4];}}
        // Track fractions through prep. Cooking one at a time must cost the
        // same as cooking in batches. Round only when food is sold or lost.
        const long Scale=1000000;
        readonly long[] FoodValue=new long[3];
        long remainder;
        long Charge(long exact){
            exact+=remainder;
            long cost=(exact+Scale/2)/Scale;
            remainder=exact-cost*Scale;
            return cost;
        }
        public string Message="";
        public int MessageLife;
        public void Say(string msg){Message=msg;MessageLife=34;}
        public sealed class Lot
        {
            public int Qty,Until;
            public long Value;
        }
        readonly List<Lot>[] lots=new List<Lot>[10];
        public readonly int[] Stock=new int[10];
        public int NightsLeft(int i){return Stock[i]==0||Life[i]==0?0:lots[i][0].Until-Night;}
        public long StockValue{
            get{
                long n=FoodValue[0]+FoodValue[1]+FoodValue[2];
                foreach(var list in lots)foreach(var lot in list)n+=lot.Value;
                return (n+remainder+Scale/2)/Scale;
            }
        }
        public FoodCart(){
            Level=3;
            for(int i=0;i<10;i++)lots[i]=new List<Lot>();
            Reprice();
        }
        public int PackCost(int i){return (LocalPrice[i]*Rate[Vendor]+50)/100;}
        public int OrderSize(int i){
            if(Vendor<2)return (Pack[i]+(Vendor==0?3:1))/(Vendor==0?4:2);
            return Pack[i]*Minimum[Vendor];
        }
        public int Bundle(int i){return (PackCost(i)*OrderSize(i)+Pack[i]-1)/Pack[i];}
        public bool Low(int i){
            for(int d=0;d<3;d++)if(Stock[i]<Recipe[d,i])return true;
            return false;
        }
        public int Basket{
            get{int cost=0;for(int i=0;i<10;i++)if(Low(i))cost+=Bundle(i);return cost;}
        }
        public bool Fits(int i){return Stock[i]+OrderSize(i)<=Capacity*Pack[i];}
        public bool Buy(int i){
            if(Closed||i<0||i>=10)return false;
            if(!Fits(i)){Say("STORAGE FULL");return false;}
            if(Cash<Bundle(i)){Say("NOT ENOUGH CASH");return false;}
            AddLot(i);return true;
        }
        void AddLot(int i){
            int qty=OrderSize(i),price=Bundle(i);
            Cash-=price;Spent+=price;
            lots[i].Add(new Lot{Qty=qty,Value=price*Scale,Until=Expiry(i)});
            Stock[i]+=qty;
        }
        public bool BuyEmpty(){
            int due=Basket;
            if(Closed||due==0)return false;
            if(due>Cash){Say("NOT ENOUGH CASH");return false;}
            for(int i=0;i<10;i++)if(Low(i))AddLot(i);
            Say("SUPPLIES DELIVERED");return true;
        }
        // A way to resume trading after a cash shortage. Repayment is a cash
        // transfer at closing, never booked as a food expense or a sale.
        public bool CanBorrow{get{return !Closed&&Cash<18000&&Advance==0&&Debt<100000;}}
        public void Borrow(){
            if(!CanBorrow)return;
            Cash+=25000;Advance+=25000;Debt+=25000;
        }
        public void Reprice(){
            for(int d=0;d<3;d++){
                decimal n=0;
                for(int i=0;i<10;i++)n+=(decimal)Recipe[d,i]*PackCost(i)/Pack[i];
                Cost[d]=(int)Math.Round(n,MidpointRounding.AwayFromZero);
            }
        }
        public void SetPrice(int d,int change){
            if(Closed)return;
            Automatic[d]=false;
            Price[d]=Math.Max(100,Math.Min(50000,Price[d]+change));
        }
        public void MarketPrice(int d){
            if(Closed)return;
            Automatic[d]=!Automatic[d];UpdatePrices();
        }
        void UpdatePrices(){
            for(int d=0;d<3;d++)if(Automatic[d])Price[d]=Fair[d]+(Rush?100:0);
        }
        public bool Rush{get{return Steps>=600&&Steps<1000;}}
        public int Possible(int d){
            int n=int.MaxValue;
            for(int i=0;i<10;i++)if(Recipe[d,i]>0)n=Math.Min(n,Stock[i]/Recipe[d,i]);
            return n;
        }
        public int Need(int d,int qty){
            for(int i=0;i<10;i++)if(Stock[i]<Recipe[d,i]*qty)return i;
            return -1;
        }
        // Assign each lot's remaining value proportionally. Last use takes
        // the remainder, so fractional won cannot accumulate or disappear.
        long Take(int i,int qty){
            long paid=0;
            while(qty>0){
                var lot=lots[i][0];
                int n=Math.Min(qty,lot.Qty);
                long value=(n*lot.Value+lot.Qty/2)/lot.Qty;
                lot.Qty-=n;Stock[i]-=n;lot.Value-=value;paid+=value;qty-=n;
                if(lot.Qty==0)lots[i].RemoveAt(0);
            }
            return paid;
        }
        public int DurationFor(int d){return CookTicks(d,Making[d]-(ExtraDish==d?ExtraQty:0));}
        public bool Cook(int d,int qty){
            if(Closed||d<0||d>=DishCount||!CanAddPan(d)||qty<1||qty>BatchLimit)return false;
            if(Ready[d]+Making[d]+qty>30){Say("TRAY FULL");return false;}
            int missing=Need(d,qty);
            if(missing>=0){Say("NEED "+Goods[missing]);return false;}
            if(Stock[8]-qty<ReservedCups(d)){Say("CUPS HELD FOR QUEUE");return false;}
            for(int i=0;i<10;i++)FoodValue[d]+=Take(i,Recipe[d,i]*qty);
            if(Making[d]>0){
                ExtraDish=d;ExtraQty=qty;ExtraTime=CookTicks(d,qty);Making[d]+=qty;
            }else{Making[d]=qty;Timer[d]=DurationFor(d);}
            return true;
        }
        public bool CanStart(){
            for(int d=0;d<3;d++){
                if(!Offered[d])continue;
                if(Ready[d]+Making[d]+Possible(d)>0)return true;
                if(AutoStock&&RefillCost(d)<=Cash)return true;
            }
            return false;
        }
        public bool Start(){
            if(Open||Closed)return false;
            if(!CanStart()){Say("STOCK AN ACTIVE DISH FIRST");return false;}
            bookingSeed=Guid.NewGuid().GetHashCode()&int.MaxValue;
            Open=true;NextGuest=1;return true;
        }

        public struct Guest
        {
            public int Type,Food,Ticket,Budget,Wait,Limit,Walk;
        }
        public readonly Guest[] Queue=new Guest[MaxQueue];
        public int Depart=-1,DepartTime,Reason,Payment,DepartSlot,LastSale;
        int serviceDelay;
        uint seed=31337;
        int Roll(int bound){
            seed=unchecked(seed*1664525u+1013904223u);
            return (int)((seed>>8)%(uint)bound);
        }
        int WaitingFor(int d){
            int total=0;for(int i=0;i<Count;i++)if(Queue[i].Food==d)total++;
            return total;
        }
        // Cups are shared across recipes. A queued order needing preparation
        // gets first claim on one, even if the customer ordered another dish.
        int ReservedCups(int except){
            int n=0;
            for(int d=0;d<3;d++)if(d!=except)
                n+=Math.Max(0,WaitingFor(d)-Ready[d]-Making[d]);
            return n;
        }
        readonly int[] budgets={1000,2000,2000,3000,2500,1500},
                       patience={130,85,190,170,150,145},sensitivity={155,105,85,70,95,125};
        void Arrive(){
            int type=Roll(6),favorite=Roll(3),hunger=Roll(45),limit=patience[type]+Roll(50);
            int budget=budgets[type]+500*Roll(6);
            // Guarantee a fair-price opening tutorial visitor, without forcing a purchase.
            if(Night==1&&Served+Lost+Count==0){type=2;favorite=0;budget=3000;hunger=38;limit=225;}
            int choice=-1,best=0,why=2;
            bool stock=false,affordable=false;
            for(int d=0;d<3;d++){
                if(!Offered[d])continue;
                int available=Math.Min(Possible(d),Math.Max(0,Stock[8]-ReservedCups(d)));
                if(Ready[d]+Making[d]+available<=WaitingFor(d)+Held(d))continue;
                stock=true;
                if(Price[d]>budget)continue;
                affordable=true;
                int utility=12+hunger+(d==favorite?26:0)+(type==2?8:0)+Roll(15)
                    -(Price[d]-Fair[d])*sensitivity[type]/Fair[d]-Count*5;
                utility+=LocalDemand(d);
                if(utility>best){best=utility;choice=d;}
            }
            if(choice<0)why=affordable?0:stock?1:2;
            else if(Count==MaxQueue||Count*26>=limit)why=3;
            else{
                Queue[Count++]=new Guest{Type=type,Food=choice,Ticket=Price[choice],Budget=budget,
                    Limit=limit,Walk=18};
                return;
            }
            Reject(type,why,Count);
        }
        void Reject(int type,int why,int slot){
            Miss[why]++;Depart=type;Reason=why;Payment=0;DepartSlot=slot;DepartTime=22;
        }
        void Remove(int n){
            for(int i=n+1;i<Count;i++)Queue[i-1]=Queue[i];
            Count--;
        }
        long TakeServing(int d){
            int portions=Ready[d]+Making[d];
            long cost=(FoodValue[d]+portions/2)/portions;
            FoodValue[d]-=cost;Ready[d]--;
            if(carried[d]>0)carried[d]--;
            return Charge(cost);
        }
        public bool Serve(){
            if(!Open||Count==0||Queue[0].Walk>0||serviceDelay>0)return false;
            Guest customer=Queue[0];int d=customer.Food;
            if(Ready[d]==0){Say("COOK "+Dishes[d]);return false;}
            Consumed+=TakeServing(d);Revenue+=customer.Ticket;
            Cash+=customer.Ticket;Income[d]+=customer.Ticket;Sales[d]++;
            Payment=customer.Ticket;Depart=customer.Type;DepartSlot=0;DepartTime=20;Reason=-1;LastSale=d;
            serviceDelay=7;Remove(0);return true;
        }
        int RefillCost(int d){
            int due=0;
            for(int i=0;i<10;i++)if(Stock[i]<Recipe[d,i]*2)due+=Bundle(i);
            return due;
        }
        void Automate(){
            for(int d=0;d<3;d++){
                if(!Offered[d]&&WaitingFor(d)==0&&Held(d)==0)continue;
                if(AutoStock&&Possible(d)<=1){
                    if(RefillCost(d)<=Cash)for(int i=0;i<10;i++)if(Stock[i]<Recipe[d,i]*2)Buy(i);
                }
                if(AutoCook&&CanAddPan(d)){
                    int target=Held(d)+Math.Max(1,WaitingFor(d))+(Rush&&Offered[d]?1:0);
                    if(!Offered[d])target=Held(d)+WaitingFor(d);
                    int n=Math.Min(Math.Min(Possible(d),Stock[8]-ReservedCups(d)),target-Ready[d]);
                    if(n>0)Cook(d,Math.Min(n,BatchLimit));
                }
            }
        }
        public void Step(){
            if(Closed)return;
            if(MessageLife>0)MessageLife--;
            if(DepartTime>0)DepartTime--;
            if(serviceDelay>0)serviceDelay--;
            TickPans();
            if(!Open)return;
            Steps++;
            if(Steps>=Duration){Close();return;}
            if(Level>=2)GroupStep();
            if(Steps==600||Steps==1000){UpdatePrices();}
            if(Steps%5==1&&(AutoCook||AutoStock))Automate();
            for(int i=Count-1;i>=0;i--){
                if(Queue[i].Walk>0)Queue[i].Walk--;
                else if(++Queue[i].Wait>=Queue[i].Limit){Reject(Queue[i].Type,3,i);Remove(i);}
            }
            if(Steps>=NextGuest&&Steps<Duration-40){
                Arrive();NextGuest=Steps+GuestDelay(Roll(18));
            }
            if(AutoServe&&Count>0&&Queue[0].Wait>=9)Serve();
        }
        public void Close(){
            if(!Open)return;
            if(Pending)Deal=Booking.Short;
            if(Deal==Booking.Offer)Deal=Booking.Passed;
            Open=false;Closed=true;Miss[4]+=Count;Count=0;DepartTime=MessageLife=serviceDelay=0;
            ClearExtra();
            for(int d=0;d<3;d++)StoreLeftovers(d);
            for(int i=0;i<10;i++)while(Life[i]!=0&&Stock[i]>0&&NightsLeft(i)<=1){
                Waste+=Charge(Take(i,lots[i][0].Qty));
            }
            Repaid=Math.Min(Debt,Math.Max(0,Cash-40000));Debt-=Repaid;Cash-=Repaid;
        }
        public void Tomorrow(){
            if(!Closed)return;
            Grow();
            ResetGroup();
            Night++;Closed=false;Steps=NextGuest=0;Opening=Cash;Revenue=Spent=Consumed=Waste=Advance=Repaid=0;
            PlanEvening();
            Array.Clear(Sales,0,3);Array.Clear(Income,0,3);Array.Clear(Miss,0,5);UpdatePrices();
        }

        // Capture immutable bytes on the main thread before the async disk write.
        public string Encode(){
            using(var stream=new MemoryStream())
            using(var w=new BinaryWriter(stream)){
                w.Write(Night);w.Write(Speed);w.Write(Vendor);w.Write(Steps);w.Write(NextGuest);
                w.Write(seed);w.Write(serviceDelay);w.Write(Open);w.Write(Closed);w.Write(remainder);
                w.Write(AutoStock);w.Write(AutoCook);w.Write(AutoServe);
                w.Write(Cash);w.Write(Opening);w.Write(Spent);w.Write(Revenue);
                w.Write(Consumed);w.Write(Waste);w.Write(Debt);w.Write(Advance);w.Write(Repaid);
                for(int d=0;d<3;d++){
                    w.Write(Price[d]);w.Write(Automatic[d]);w.Write(Offered[d]);w.Write(Ready[d]);
                    w.Write(Making[d]);w.Write(Timer[d]);w.Write(FoodValue[d]);w.Write(Sales[d]);w.Write(Income[d]);
                }
                foreach(int n in Miss)w.Write(n);
                foreach(var list in lots){
                    w.Write(list.Count);
                    foreach(var item in list){w.Write(item.Qty);w.Write(item.Value);w.Write(item.Until);}
                }
                w.Write(Count);
                for(int i=0;i<Count;i++){
                    var g=Queue[i];w.Write(g.Type);w.Write(g.Food);w.Write(g.Ticket);w.Write(g.Budget);
                    w.Write(g.Wait);w.Write(g.Limit);w.Write(g.Walk);
                }
                if(Open||Closed||Level<3||HasExtras)WriteGroup(w);
                if(Level<3||HasExtras){
                    w.Write((byte)(HasExtras?2:1));w.Write(Level);w.Write(SoldBefore);
                    if(HasExtras)WriteExtras(w);
                }
                w.Flush();return Convert.ToBase64String(stream.ToArray());
            }
        }
        static int ReadInt(BinaryReader r,int max,int min=0){
            int x=r.ReadInt32();if(x<min||x>max)throw new InvalidDataException();return x;
        }
        static long Money(BinaryReader r){
            long n=r.ReadInt64();if(n<0||n>1000000000000L)throw new InvalidDataException();return n;
        }
        public static FoodCart Decode(string data){
            if(data==null)return new FoodCart();
            if(data.Length>20000)return null;
            try{
                using(var stream=new MemoryStream(Convert.FromBase64String(data)))
                using(var r=new BinaryReader(stream)){
                    var b=new FoodCart();
                    b.Night=ReadInt(r,1000000,1);b.Speed=ReadInt(r,3,1);b.Vendor=ReadInt(r,4);
                    b.Steps=ReadInt(r,Duration);b.NextGuest=ReadInt(r,Duration+100);b.seed=r.ReadUInt32();
                    b.serviceDelay=ReadInt(r,7);b.Open=r.ReadBoolean();b.Closed=r.ReadBoolean();
                    b.remainder=r.ReadInt64();
                    if(b.remainder< -Scale/2||b.remainder>=Scale/2)return null;
                    b.AutoStock=r.ReadBoolean();b.AutoCook=r.ReadBoolean();b.AutoServe=r.ReadBoolean();
                    b.Cash=Money(r);b.Opening=Money(r);b.Spent=Money(r);b.Revenue=Money(r);
                    b.Consumed=Money(r);b.Waste=Money(r);b.Debt=Money(r);b.Advance=Money(r);b.Repaid=Money(r);
                    if(b.Open&&b.Closed)return null;
                    for(int d=0;d<3;d++){
                        b.Price[d]=ReadInt(r,50000,100);b.Automatic[d]=r.ReadBoolean();b.Offered[d]=r.ReadBoolean();
                        b.Ready[d]=ReadInt(r,30);b.Making[d]=ReadInt(r,20);b.Timer[d]=ReadInt(r,62);
                        b.FoodValue[d]=Money(r);b.Sales[d]=ReadInt(r,1000);b.Income[d]=ReadInt(r,50000000);
                        if((b.Timer[d]>0)!=(b.Making[d]>0)||b.Making[d]+b.Ready[d]>30)return null;
                    }
                    if(b.Revenue!=b.Income[0]+b.Income[1]+b.Income[2])return null;
                    for(int i=0;i<b.Miss.Length;i++)b.Miss[i]=ReadInt(r,1000);
                    for(int i=0;i<10;i++){
                        int count=ReadInt(r,Capacity*4+1);
                        for(int k=0;k<count;k++){
                            var item=new Lot{Qty=ReadInt(r,Capacity*b.Pack[i],1),Value=Money(r),Until=ReadInt(r,b.Night+32)};
                            b.Stock[i]+=item.Qty;b.lots[i].Add(item);
                        }
                        if(b.Stock[i]>Capacity*b.Pack[i])return null;
                    }
                    b.Count=ReadInt(r,b.Open?MaxQueue:0);
                    for(int i=0;i<b.Count;i++)b.Queue[i]=new Guest{
                        Type=ReadInt(r,5),Food=ReadInt(r,2),Ticket=ReadInt(r,50000,100),Budget=ReadInt(r,10000),
                        Wait=ReadInt(r,250),Limit=ReadInt(r,250,1),Walk=ReadInt(r,18)};
                    // Saves up to 0.3.6 end immediately after the queue.
                    if(stream.Position<stream.Length){
                        if(!b.ReadGroup(r))return null;
                        if(stream.Position<stream.Length&&!b.ReadGrowth(r))return null;
                    }else if(b.Open)b.bookingSeed=(int)(b.seed&int.MaxValue);
                    if(b.Cash!=b.Opening+b.Revenue-b.Spent+b.Advance-b.Repaid-b.Investment)return null;
                    for(int d=0;d<3;d++)if(b.Making[d]-(b.ExtraDish==d?b.ExtraQty:0)>b.BatchLimit||
                        b.Timer[d]>b.DurationFor(d))return null;
                    b.Reprice();return stream.Position==stream.Length?b:null;
                }
            }catch(FormatException){return null;}
             catch(InvalidDataException){return null;}
             catch(IOException){return null;}
        }
    }
}
