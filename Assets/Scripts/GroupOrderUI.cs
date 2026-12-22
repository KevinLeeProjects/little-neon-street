using System;
using Booking=LittleNeonStreet.FoodCart.Booking;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        bool readingOrder;
        bool GroupVisible{
            get{return !Practicing&&shop.Open&&tab<2&&place<0&&!Delivering&&!closePrompt&&
                (shop.Deal==Booking.Offer||shop.Pending||
                ((shop.Deal==Booking.Paid||shop.Deal==Booking.Short)&&shop.Steps<shop.Pickup+150));}
        }
        bool OrderClick(){
            if(!readingOrder){
                if(!GroupVisible||!In(14,83,156,72))return false;
                if(shop.Pending||shop.Deal==Booking.Offer)readingOrder=true;
                return true;
            }
            if(In(509,62,25,20)){readingOrder=false;return true;}
            if(!In(109,261,422,28))return true;
            Booking pick;
            if(shop.Deal==Booking.Offer){
                if(In(109,261,117,28))pick=Booking.Passed;
                else if(In(234,261,141,28))pick=Booking.Firm;
                else if(In(383,261,148,28))pick=Booking.Standby;
                else return true;
            }else if(shop.Forecast&&In(109,261,204,28))pick=Booking.Reduced;
            else {readingOrder=false;return true;}
            if(shop.Choose(pick)){
                readingOrder=false;
                CommitProgress();
            }
            return true;
        }
        // Use the same in-game clock as the shift, including at 2x and 3x.
        void PickupClock(int x,int y){
            int mins=1080+shop.Pickup/5;
            Digit((char)('0'+mins/600),x+5,y,1,Gold);
            Digit((char)('0'+mins/60%10),x+11,y,1,Gold);
            Text(":",x+12,y,1,Gold);
            Digit((char)('0'+mins/10%6),x+23,y,1,Gold);
            Digit((char)('0'+mins%10),x+29,y,1,Gold);
        }
        void DrawGroupPickup(){
            if(!shop.Open||Practicing)return;
            bool paid=shop.Deal==Booking.Paid;
            if(!shop.Pending&&!paid&&shop.Deal!=Booking.Short)return;
            int elapsed=shop.Steps-shop.Pickup;
            if(elapsed< -70||elapsed>80)return;
            int offset=Math.Max(0,Math.Abs(elapsed)-9);
            if(!Motion&&offset>0)return;
            int x=676-2*offset,depth=68-offset/2,y=FloorY(x)+depth;
            Walker(4+shop.Partner,x,depth,elapsed<=0?1:-1,offset>0?ambient:0);
            if(paid){
                // A separate pickup bag travels with the organizer.
                Tile(x-13,y-16,7,6,Ink);Tile(x-11,y-14,3,4,Gold);
                Tile(x-16,y-13,13,12,Ink);Tile(x-15,y-12,11,10,Gold);
                Tile(x-15,y-9,11,3,0xffd94949);Tile(x-12,y-10,4,5,White);
            }
            int a=SX(x),b=SY(y-37)-22;
            if(hidden||a<24||a>=W-24||b<46||b>=H-25)return;
            if(elapsed<0){
                Card(a-23,b,46,24,Gold);Dish(shop.GroupDish,a-20,b+1);
                Text("X",a+5,b+9,1,Lilac);Amount(shop.Booked,a+17,b+9,White,false);
            }else if(paid){
                Card(a-30,b,60,18,Mint);Text("+",a-23,b+6,1,Mint);
                Amount(shop.LastGroupPaid,a+22,b+6,Mint);
            }else{
                Card(a-32,b,64,18,Peach);Center("TOO FEW",a,b+6,1,Peach);
            }
        }
        void GroupCard(){
            bool offer=shop.Deal==Booking.Offer;
            bool live=offer||shop.Pending;
            uint tint=offer?Gold:shop.Forecast&&!shop.Positive?Peach:Mint;
            Card(14,83,156,72,live&&In(14,83,156,72)?White:tint);
            Dish(shop.GroupDish,22,90);
            Text(shop.Partners[shop.Partner],51,91,1,White);
            if(!live){
                if(shop.Deal==Booking.Short){
                    Text("MISSED PICKUP",51,104,1,Peach);
                    Text("TOO FEW PORTIONS",24,120,1,White);
                    Text("FOOD STAYS ON TRAY",24,135,1,Lilac);
                }else{
                    bool low=shop.LastGroupSold<shop.Booked;
                    Text(low?"SMALL TURNOUT":"ORDER FILLED",51,104,1,low?Peach:Mint);
                    Text("SOLD",24,120,1,White);Amount(shop.LastGroupSold,59,120,Mint,false);
                    Text("WASTED",77,120,1,Lilac);Amount(shop.Booked-shop.LastGroupSold,131,120,Peach,false);
                    long net=shop.LastGroupPaid-shop.LastGroupCost;
                    Text("PROFIT",24,135,1,Lilac);Amount(net,157,135,net>=0?Mint:Pink);
                }
                return;
            }
            Text(offer?"REPLY BY":"PICKUP",51,104,1,Lilac);PickupClock(116,104);
            if(offer)Text("GROUP ORDER",24,120,1,Gold);
            else{
                Text("READY",24,120,1,White);
                int available=Math.Min(shop.GroupReady,shop.Booked);
                Amount(available,103,120,available==shop.Booked?Mint:Peach,false);
                Text("/",110,120,1,Lilac);Amount(shop.Booked,132,120,White,false);
            }
            Text(offer?"VIEW OFFER  >":shop.Forecast?(shop.Positive?"GOOD NEWS  >":"CROWD AT RISK  >"):"VIEW BOOKING  >",24,135,1,tint);
            Box(22,147,140,2,Plum);
            Box(22,147,140*(shop.Pickup-shop.Steps)/(offer?260:310),2,tint);
            if(readingOrder)OrderPanel();
        }
        void OrderPanel(){
            bool offer=shop.Deal==Booking.Offer;
            int d=shop.GroupDish;
            DimStreet();Card(95,50,450,252,Gold);
            Dish(d,109,62);
            Text(shop.Partners[shop.Partner],142,65,2,Gold);
            Text("SERVICE PAUSED",410,69,1,Lilac);
            TradeButton(509,62,25,20,"X",Plum);
            Text(shop.Requests[shop.Partner],110,92,1,White);
            Panel(109,109,422,37,Muted);
            FoodName(shop.Dishes[d],118,114);
            Text("READY NOW",259,116,1,Lilac);Amount(shop.GroupReady,302,131,Mint,false);
            Text("WITH STOCK",336,116,1,Lilac);Amount(shop.GroupCapacity,393,131,shop.GroupCapacity<4?Pink:White,false);
            Text("EST. UNIT COST",435,116,1,Lilac);Amount(shop.Cost[d],516,131,White);
            if(offer){
                Panel(109,152,204,65,Plum);Panel(321,152,210,65,Plum);
                Text("FIRM ORDER",119,160,1,Mint);
                Text("PACK 4 / SELL ALL 4",119,175,1,White);
                Text("SALES",119,197,1,Lilac);Amount(4*shop.FirmRate,299,197,Mint);
                Text("FULL CROWD",331,160,1,Gold);
                Text("PACK 8 / 50% EACH OUTCOME",331,174,1,White);
                Text("SELL 8",331,187,1,Lilac);Amount(8*shop.CrowdRate,518,187,Mint);
                Text("SELL 2 / WASTE 6",331,200,1,Peach);Amount(2*shop.CrowdRate,518,200,Peach);
                Text("PICKUP IN 62 GAME MINUTES. QUEUED ORDERS COME FIRST.",110,226,1,White);
                Text("SHORT AT PICKUP? NO SALE. UNPACKED FOOD STAYS ON THE TRAY.",110,241,1,Lilac);
                TradeButton(109,261,117,28,"PASS",Plum);
                TradeButton(234,261,141,28,"BOOK 4",Mint);
                TradeButton(383,261,148,28,"RISK 8",Gold);
            }else{
                Text("PICKUP AT",111,158,1,Lilac);PickupClock(178,158);
                Text("NEEDED",243,158,1,Lilac);Amount(shop.Booked,297,158,Gold,false);
                Text("IN PAN",337,158,1,Lilac);Amount(shop.Making[d],392,158,White,false);
                if(shop.Forecast){
                    Text(shop.Positive?shop.GoodNews[shop.Partner]:shop.BadNews[shop.Partner],111,179,1,Gold);
                    Text(shop.Positive?"75% CHANCE OF A FULL CROWD":"25% CHANCE OF A FULL CROWD",111,193,1,White);
                    Text("SELL ALL 8",111,209,1,Mint);Amount(8*shop.CrowdRate,259,209,Mint);
                    Text("SELL 2 / WASTE 6",306,209,1,Peach);Amount(2*shop.CrowdRate,516,209,Peach);
                    Text("CUT TO 3 GUARANTEED SALES. THE REST STAY ON YOUR TRAY.",111,226,1,White);
                    Text("SALES FOR 3",111,240,1,Lilac);Amount(3*shop.FirmRate,259,240,Mint);
                    TradeButton(109,261,204,28,"CUT TO 3",Mint);
                    TradeButton(321,261,210,28,"KEEP 8",Gold);
                }else{
                    Text(shop.Booked==8?"EVEN ODDS. EXPECT A TURNOUT UPDATE BEFORE PICKUP.":"GUARANTEED IF ALL PORTIONS ARE READY.",111,179,1,Gold);
                    Text("FULL ORDER SALES",111,195,1,Lilac);
                    Amount(shop.Booked*(shop.Booked==8?shop.CrowdRate:shop.FirmRate),289,195,Mint);
                    Text("COOK EXTRA FOR WALK-INS. QUEUED TICKETS COME FIRST.",111,217,1,White);
                    Text("PICKUP IS AUTOMATIC. TOO FEW PORTIONS MEANS NO SALE.",111,232,1,Lilac);
                    TradeButton(109,261,422,28,"BACK TO SERVICE",Gold);
                }
            }
        }
    }
}
