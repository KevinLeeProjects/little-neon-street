using System;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        int VisibleTabs{get{return shop.Level==3?6:shop.Level==0?3:4;}}
        int TabAt(int slot){return slot==3&&shop.Level<3?4:slot;}
        bool HasTab(int id){return id<3||shop.Level==3||((id==4||id==6)&&shop.Level>0);}
        internal bool ViewingUnlocks{get;private set;}
        bool ReadingPanel{get{return readingOrder||ViewingUnlocks;}}
        bool UnlockClick(){
            if(ViewingUnlocks){
                if(In(509,60,27,21)||!In(95,50,450,255))ViewingUnlocks=false;
                return true;
            }
            if(shop.Level==3||Practicing||Delivering||place>=0||closePrompt||readingOrder)return false;
            ViewingUnlocks=shop.Closed?In(331,209,244,29):In(504,325,83,20);
            return ViewingUnlocks;
        }
        void UnlockPanel(){
            DimStreet();Card(95,50,450,255,Gold);
            Text("CART UNLOCKS",113,64,2,Gold);
            TradeButton(509,60,27,21,"X",Plum);
            Text("TOTAL SALES",113,91,1,Lilac);
            Amount(shop.SoldBefore+shop.Served,218,91,Mint,false);
            Text("ONE MILESTONE PER NIGHT",387,91,1,Lilac);
            for(int i=0;i<3;i++){
                int y=109+i*55;
                bool done=shop.Level>i,active=shop.Level==i;
                uint color=done?Mint:active?Gold:Lilac;
                Panel(109,y,422,50,active?Plum:Muted);
                Box(112,y+6,2,38,color);
                if(i<2)Dish(i+1,122,y+14);else GearIcon(FoodCart.Fridge,121,y+13);
                Text(i==0?"5 SALES":i==1?"15 SALES":"30 SALES",155,y+7,1,color);
                Text(done?"OPEN":active?(shop.Earned?"EARNED":"NEXT"):"LOCKED",476,y+7,1,color);
                Text(i==0?"ODENG / MENU PRICING / AUTO COOK AND SERVE":
                    i==1?"HOTTEOK / GROUP ORDERS":"SUPPLIERS / INVENTORY / FINANCE / AUTO STOCK",155,y+21,1,White);
                Text(i==0?"SHOP FOR A QUICK STOVE OR LARGE PAN":
                    i==1?"SHOP FOR A NEON SIGN OR FOOD WARMER":"SHOP FOR A FRIDGE OR SIDE COUNTER",155,y+35,1,Lilac);
            }
            Center("EARNED FEATURES OPEN WHEN YOU START THE NEXT NIGHT.",320,284,1,White);
        }
        void GrowthBar(){
            int x=10+97*VisibleTabs,w=592-x;
            Card(x,322,w,28,Line);
            Text(shop.Earned?"GOAL MET":shop.SoldBefore>=shop.Goal?"SELL ONE MORE":"SALES",x+9,332,1,Gold);
            if(!shop.Earned&&shop.SoldBefore<shop.Goal){
                Amount(shop.SoldBefore+shop.Served,x+62,332,Mint,false);
                Text("/",x+66,332,1,Lilac);Amount(shop.Goal,x+87,332,White,false);
            }
            TradeButton(504,325,83,20,"UNLOCKS >",Plum);
            Box(x+8,348,(w-16)*Math.Min(shop.Goal,shop.SoldBefore+shop.Served)/shop.Goal,2,Mint);
        }
        void FirstCounter(){
            Text("SELL PRICE",409,139,1,Lilac);Amount(shop.Price[0],605,139,Gold);
            Text("CAN COOK",409,155,1,Lilac);Amount(shop.Possible(0),605,155,Mint,false);
            Box(410,171,198,1,Line);
            Text(shop.Making[0]>0?"COOKING YOUR RICE CAKES":shop.Ready[0]>0?"READY TO SERVE":
                shop.Possible(0)>0?"PRESS +1 TO COOK A CUP":"BUY A PACK IN SUPPLIES",409,184,1,Mint);
        }
        void KitClick(){
            if(shop.CanBorrow&&In(44,275,161,26)){shop.Borrow();CommitProgress();return;}
            if(In(407,275,184,26)){SetTab(1);return;}
            for(int d=0;d<shop.DishCount;d++){
                if(!In(430,110+52*d,149,31))continue;
                if(shop.BuyKit(d)){
                    kitDish=d;deliveryCost=shop.KitPrice(d);
                    SetTab(1);deliveryLeft=DeliverySeconds;CommitProgress();
                }
                return;
            }
        }
        void KitStore(){
            Text("SUPPLIES",46,66,2,White);
            Text("ONE PACK MAKES 5 SERVINGS",430,69,1,Mint);
            for(int d=0;d<shop.DishCount;d++){
                int y=103+52*d;
                Panel(44,y,548,45,Muted);Dish(d,59,y+11);FoodName(shop.Dishes[d],97,y+10);
                Text("CAN COOK",263,y+12,1,Lilac);Amount(shop.Possible(d),306,y+26,Mint,false);
                Text("PACK COST",343,y+12,1,Lilac);Amount(shop.KitPrice(d),396,y+26,Gold);
                TradeButton(430,y+7,149,31,"BUY 1 PACK",shop.Cash>=shop.KitPrice(d)?Gold:Plum);
            }
            if(shop.Level==0){
                Text("RICE CAKE PACK",58,176,1,Gold);
                Text("INCLUDES RICE CAKES, SAUCE, FISH CAKES, ONIONS, CUPS AND PICKS.",58,195,1,White);
                Text("COOK ONLY WHAT YOU NEED. COOKED CUPS GO TO WASTE AT CLOSING.",58,216,1,Lilac);
            }
            if(shop.CanBorrow)TradeButton(44,275,161,26,"BORROW 25,000 WON",Plum);
            else if(shop.MessageLife>0)Text(shop.Message,49,284,1,Peach);
            else {Text("CASH",49,284,1,Lilac);Amount(shop.Cash,180,284,Gold);}
            TradeButton(407,275,184,26,"BACK TO COUNTER",Plum);
        }
        void KitDelivery(){
            Center("PACK DELIVERED",320,94,2,Mint);
            Dish(kitDish,228,142);FoodName(shop.Dishes[kitDish],264,141);
            Center("+5 SERVINGS TO COOK",320,185,1,White);
            Text("PAID",226,210,1,Lilac);Amount(deliveryCost,407,210,Gold);
            Text("CASH LEFT",226,227,1,Lilac);Amount(shop.Cash,407,227,White);
            Box(226,256,(int)(182*(1-deliveryLeft/DeliverySeconds)),3,Mint);
        }
        void GrowthReceipt(){
            Text("CLOSING RECEIPT",47,66,2,White);
            Text("SERVED",455,69,1,Lilac);Amount(shop.Served,553,69,Mint,false);
            Panel(43,95,260,164,Muted);Panel(315,95,279,164,Muted);
            Ledger("SALES",shop.Revenue,110,Mint);Ledger("FOOD SOLD",-shop.Consumed,132,White);
            Ledger("WASTE",-shop.Waste,154,Peach);
            Box(53,172,237,1,Line);
            Ledger("PROFIT",shop.Profit,182,shop.Profit>=0?Gold:Pink);
            Ledger("UPGRADES",-shop.Investment,202,White);
            Ledger("CASH NOW",shop.Cash,221,Mint);Ledger("CREDIT OWED",shop.Debt,240,Lilac);
            Text(shop.Earned?"GOAL MET":"SALES GOAL",331,111,2,Gold);
            Text("TOTAL SALES",331,147,1,Lilac);
            Amount(shop.SoldBefore+shop.Served,536,147,Mint,false);
            Text("/",545,147,1,Lilac);Amount(shop.Goal,575,147,White,false);
            Box(331,166,244,4,Line);Box(331,166,244*Math.Min(shop.SoldBefore+shop.Served,shop.Goal)/shop.Goal,4,Mint);
            if(!shop.Earned&&shop.SoldBefore>=shop.Goal)Text("SELL ONE MORE NEXT NIGHT.",331,184,1,Mint);
            TradeButton(331,209,244,29,"VIEW UNLOCKS  >",Plum);
            Text("UNUSED SUPPLIES KEEP UNTIL THEY EXPIRE.",48,283,1,Lilac);
            TradeButton(408,275,180,26,"NEXT NIGHT  >",Gold);
        }
    }
}
