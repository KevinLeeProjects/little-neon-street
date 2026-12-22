using System;
using System.IO;
using LittleNeonStreet;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        // Validate against the narrowest view for each label (counter or supplier).
        void CheckLabelLine(string line,int limit){
            int width=0;
            foreach(char ch in line){
                if(Hangul.ContainsKey(ch))width+=12;
                else if(Font.ContainsKey(ch))width+=6;
                else throw new Exception("Missing glyph in "+line);
            }
            if(width>limit)throw new Exception("Label overflow in "+line);
        }
        internal void CheckFoodLabels(){
            foreach(var dish in shop.Dishes){
                CheckLabelLine(dish.Name,110);CheckLabelLine(dish.English,110);
                CheckLabelLine("COOK "+dish,250);
            }
            foreach(var item in shop.Goods){
                CheckLabelLine(item.Name,86);CheckLabelLine(item.English,86);
                CheckLabelLine("DELIVERED "+item,222);
            }
            foreach(var guide in guides)if(guide.Tip!=null)CheckLabelLine(guide.Tip,310);
        }
    }
}

partial class StreetPreview
{
    static void CheckTrade(){
        using(var p=new StreetPreview()){
            p.OpenEstablished();p.m.SaveTick(3);p.Tap(245,333);
            var cart=p.m.shop;
            p.Tap(265,117);
            Require(cart.Stock[0]==1500&&cart.Basket==57140,"Stocked rice excluded from restock");
            p.m.WorldPointer(500,289,false,false,0);p.Shot("Restock_Partial");
            p.Tap(500,289);
            Require(cart.Stock[0]==1500&&cart.Cash==38460&&!cart.AutoStock,"Once-only order");
            Require(p.m.Delivering,"Show delivery before counter");
            p.m.SaveTick(3.9);p.Shot("Restock_Delivery");p.Tap(500,289);
            Require(!cart.Open&&cart.Cash==38460&&p.m.Delivering,"No accidental open or duplicate payment");
            p.m.SaveTick(5);Require(!p.m.Delivering,"Delivery finishes automatically");
            p.m.Render(5,true);
            Require(p.m.ShowCartArt&&p.m.CartRevision>0,"High resolution counter");
            var original=(uint[])p.m.CartArt.Clone();
            string key=p.m.OwnerData();
            p.m.LoadOwner("2120007500|MIN");p.m.Render(5,true);
            Require(!Same(original,p.m.CartArt),"Illustrated owner changes in close-up");
            p.m.LoadOwner("3100007500|MIN");p.m.Render(5,true);
            Require(!Same(original,p.m.CartArt),"Pixel owner changes in close-up");
            p.m.LoadOwner(key);p.m.Render(5,true);
            Require(Same(original,p.m.CartArt),"Clean counter after switching owners");
            p.m.Awning=2;p.m.Render(5,true);
            Require(!Same(original,p.m.CartArt),"Counter awning refreshed");
            p.Tap(245,333);p.Shot("Restock_Full");
            p.Tap(500,289);Require(cart.Cash==38460,"No charge when fully stocked");
            for(int i=0;i<3;i++){
                Require(cart.Cook(0,5),"Use up rice");
                for(int j=0;j<45;j++)cart.Step();
            }
            Require(cart.Basket==4400,"Only rice is low");
            p.Tap(585,70);Require(cart.Basket==10560,"Wholesale cost updates");
            cart.Cash=10000;p.Tap(500,289);p.Shot("Restock_Short");
            Require(cart.Cash==10000&&cart.Stock[0]==0&&!p.m.Delivering,"Blocked order keeps cash and stock");
        }
        var threshold=new FoodCart();
        threshold.Stock[0]=100;
        Require(!threshold.Low(0),"One cup of rice is sufficient");
        threshold.Stock[0]=80;
        Require(threshold.Low(0),"Tutorial example needs a restock at 80g");
        var b=new FoodCart();
        Require(!b.Cook(1,1)&&!b.Start(),"Cannot cook or open empty");
        Require(b.Basket==61540&&b.BuyEmpty()&&b.Cash==38460,"Opening purchase");
        Require(b.Possible(0)==15&&b.Possible(1)==20&&b.Possible(2)==8,"Portion limits");
        Require(b.Cost[0]==804&&b.Cost[1]==497&&b.Cost[2]==567,"Pricing basis");
        Require(!b.BuyEmpty()&&b.Cash==38460,"No duplicate basket");
        for(int d=0;d<3;d++){
            int n=b.Possible(d);
            while(n>0){
                int batch=Math.Min(5,n);
                Require(b.Cook(d,batch)&&!b.Cook(d,1),"Cooking station busy");
                for(int j=0;j<45;j++)b.Step();n-=batch;
            }
        }
        Require(b.StockValue==61540&&b.Stock[8]==7&&b.Stock[9]==35,"Stock and packaging");
        b.AutoServe=true;b.Start();
        while(!b.Closed)b.Step();
        Require(b.Served==43&&b.Revenue==62000&&b.Cash==100460,"Sell out all 43 portions "+b.Served+" got "+b.Revenue+" rejected "+b.Lost);
        Require(b.StockValue+b.Consumed+b.Waste==61540&&b.Profit==35459,"No double charging");
        var singles=new FoodCart();singles.BuyEmpty();
        for(int d=0;d<3;d++)while(singles.Possible(d)>0){
            Require(singles.Cook(d,1),"Single portion");
            for(int j=0;j<30;j++)singles.Step();
        }
        singles.AutoServe=true;singles.Start();while(!singles.Closed)singles.Step();
        Require(singles.Profit==b.Profit&&singles.StockValue==b.StockValue,"Batch-independent costing");
        var cheap=new FoodCart();cheap.AutoStock=true;cheap.AutoCook=true;cheap.AutoServe=true;
        Require(cheap.Start(),"Automatic start");cheap.Step();Require(cheap.Spent==61540,"Initial automatic order");
        var expired=new FoodCart();expired.BuyEmpty();
        for(int i=0;i<3;i++){expired.Start();expired.Close();expired.Tomorrow();}
        Require(expired.Stock[3]==0&&expired.Stock[0]==1500&&expired.StockValue==55440,"Perishable lots expire");
        File.WriteAllText("trade-test.txt","Sellout revenue "+b.Revenue+" gross "+b.Profit+" stock "+b.StockValue+Environment.NewLine);
        b.Tomorrow();Require(b.Opening==100460&&b.Night==2&&b.Served==0,"Tomorrow");
        var low=new FoodCart{Vendor=0};
        low.Reprice();Require(low.OrderSize(0)==375&&low.PackCost(0)==6160,"Quarter packs");
        low.Vendor=3;low.Reprice();Require(low.OrderSize(0)==4500&&low.Bundle(0)==10560,"Wholesale");
        low.Vendor=4;low.Reprice();Require(low.Buy(0)&&low.Buy(0)&&!low.Buy(0),"Capacity");
        low.Cash=1;Require(!low.BuyEmpty()&&low.Stock[3]==0,"All or nothing purchase");
        low.Borrow();Require(low.Cash==25001&&!low.CanBorrow,"Recovery credit");
        var pricey=new FoodCart();pricey.BuyEmpty();pricey.Start();
        for(int d=0;d<3;d++)pricey.SetPrice(d,45000);
        while(!pricey.Closed)pricey.Step();
        Require(pricey.Served==0&&pricey.Miss[1]>30,"Customers respect budgets");
        var idle=new FoodCart();idle.BuyEmpty();idle.Start();
        while(!idle.Closed)idle.Step();
        Require(idle.Miss[3]>0&&idle.Revenue==0,"Patience");
        var auto=new FoodCart();auto.BuyEmpty();auto.AutoStock=auto.AutoCook=auto.AutoServe=true;
        auto.MarketPrice(0);
        for(int night=0;night<15;night++){
            long before=auto.StockValue-auto.Spent;
            Require(auto.Start(),"Automated opening");
            for(int i=0;i<1800;i++){
                auto.Step();
                if(i==666)Require(auto.Price[0]==2100,"Peak price");
                if(i%97==0){
                    var copy=FoodCart.Decode(auto.Encode());
                    Require(copy!=null&&copy.Encode()==auto.Encode(),"Simulation round trip");auto=copy;
                }
            }
            Require(auto.Served>20&&auto.Cash==auto.Opening-auto.Spent+auto.Revenue,"Auto cash flow");
            Require(auto.StockValue==before+auto.Spent-auto.Consumed-auto.Waste,"Conservation");
            auto.Tomorrow();
        }
        Require(FoodCart.Decode("AAAA")==null,"Truncated economic save");
        string root=Path.Combine(Path.GetTempPath(),"NightMarket-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try{
            File.WriteAllLines(Path.Combine(root,"slot-1.sav"),new[]{"LNS 1","MOON BITES","2100007500|MIN","3","5","768","423","1",DateTime.UtcNow.Ticks.ToString(),"END"});
            string snapshot;
            using(var p=new StreetPreview()){
                p.m.InitSaves(root);p.Open();var shop=p.m.shop;
                p.m.CheckFoodLabels();
                Require(shop.Dishes[1].ToString()=="오뎅 ODENG (FISH CAKE SKEWER)","Odeng label");
                Require(shop.Cash==100000&&p.m.Seen==5&&p.m.Awning==3,"Legacy slot upgrade");
                p.Tap(245,335);p.m.WorldPointer(505,286,false,false,0);p.Shot("Suppliers");
                p.Tap(504,286);Require(shop.Cash==38460,"Fill empty via UI");
                p.m.SaveTick(2);
                p.Tap(334,335);p.Shot("Inventory");
                p.Tap(450,335);p.Tap(405,106);p.Shot("Menu");
                Require(shop.Price[0]==2100,"UI manual price");p.Tap(290,106);
                p.Tap(500,288);
                p.Tap(598,100);p.Tap(598,144);p.Tap(598,188);
                p.Tap(467,283);
                Require(shop.Open&&shop.Making[0]==5,"Start and prep");
                for(int j=1;j<=45;j++)p.m.SaveTick(2+j*.1);
                Require(shop.Count>0&&shop.Queue[0].Ticket==2000&&shop.Ready[0]==5,"First order");
                p.Tap(450,335);p.Tap(405,104);p.m.SaveTick(7);
                Require(shop.Steps==45&&shop.Price[0]==2100,"Menu pauses shift");
                p.Tap(145,335);p.Shot("Counter");p.Tap(462,285);
                Require(shop.Cash==40460&&shop.Ready[0]==4,"Locked price payment");
                p.Tap(557,101);
                Require(shop.Making[0]==1,"New food in pan");
                p.m.TogglePause();p.m.SaveTick(7.4);Require(shop.Steps==45,"Simulation pause");
                p.m.TogglePause();p.Tap(542,21);p.m.SaveTick(7.9);
                Require(shop.Steps==55&&shop.Count>=1,"Speed and queue");
                p.Tap(449,71);p.Tap(550,71);
                snapshot=shop.Encode();Require(p.m.FlushSave(),"Disk save");
            }
            using(var p=new StreetPreview()){
                p.m.InitSaves(root);p.Open();
                Require(p.m.shop.Encode()==snapshot,"Resume live orders and pans");
                for(int i=0;i<340;i++)p.m.SaveTick(i*.1);
                p.Shot("Rush");
                Require(p.m.shop.Rush,"Rush hour");
                for(int i=340;i<915;i++)p.m.SaveTick(i*.1);
                Require(p.m.shop.Closed,"Automatic close");
                p.Shot("Receipt");p.Tap(493,285);Require(p.m.shop.Night==2,"Receipt action");
                p.Tap(245,335);p.Tap(500,286);p.m.SaveTick(94);p.Tap(493,285);p.Tap(308,296);p.Tap(380,210);
                Require(p.m.shop.Closed,"Close early");
                p.m.Press(StartMenu.Key.Back);p.m.Press(StartMenu.Key.Accept);p.m.Pointer(421,102,true);
                Require(p.m.shop.Night==1&&p.m.shop.Cash==100000&&p.m.shop.StockValue==0,"Slot isolation");
            }
        }finally{CleanTestFolder(root);}
    }
}
