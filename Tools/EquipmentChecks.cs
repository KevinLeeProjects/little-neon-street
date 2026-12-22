using System;
using LittleNeonStreet;

partial class StreetPreview
{
    static FoodCart ReloadCart(FoodCart cart){
        string saved=cart.Encode();
        var loaded=FoodCart.Decode(saved);
        Require(loaded!=null&&loaded.Encode()==saved,"Equipment save round trip "+cart.Steps+" closed "+cart.Closed+" side "+cart.ExtraDish);
        return loaded;
    }
    static void CheckEquipment(){
        var early=new FoodCart();early.BeginSmall();
        Require(!early.Install(0)&&!early.Install(5),"No upgrades at launch");
        var c=new FoodCart();c.Opening=c.Cash=300000;
        Require(c.Install(2)&&c.GuestDelay(7)==32,"Sign traffic");
        Require(c.Install(4)&&c.BuyEmpty()&&c.NightsLeft(0)==6&&c.NightsLeft(3)==5,"Refrigeration");
        Require(!c.Install(4)&&!c.Cook(0,10),"No duplicate fridge or unearned batch");
        Require(c.Install(3)&&c.Install(0)&&c.Install(1)&&c.Install(5),"Install all");
        Require(c.Cook(0,10)&&c.Timer[0]==41&&c.Cook(0,5)&&!c.Cook(0,1),"Extra burner");
        for(int t=0;t<27;t++)c.Step();
        Require(c.Ready[0]==5&&c.Making[0]==10&&c.ExtraDish<0,"Side pan finished first");
        c=ReloadCart(c);
        for(int t=0;t<15;t++)c.Step();
        Require(c.Cook(1,1)&&c.Cook(1,10),"Second pan slower");
        c=ReloadCart(c);
        for(int t=0;t<15;t++)c.Step();
        Require(c.Ready[1]==1&&c.Making[1]==10&&c.ExtraDish<0,"Main pan finished first");
        Require(c.Start(),"Open fitted cart");c.Close();
        Require(c.Ready[0]==3&&c.Ready[1]==1&&c.Making[1]==0,"Keep only fresh, finished servings");
        Require(c.Spent==c.StockValue+c.Waste&&c.Cash==c.Opening-c.Spent-c.Investment,"Stock and cash after upgrades");
        c=ReloadCart(c);c.Tomorrow();
        Require(c.Investment==0&&c.Installed==63&&c.ForecastKind==1,"Permanent installation");
        Require(c.Start(),"Reopen");c.Close();
        Require(c.Ready[0]==0&&c.Ready[1]==0,"No repeat warming");
        using(var p=new StreetPreview()){
            p.OpenEstablished();p.m.SaveTick(4);p.Tap(150,335);
            c=p.m.shop;c.Opening=c.Cash=300000;
            p.Tap(191,292);
            for(int i=0;i<6;i++){
                p.Tap(83+279*(i%2),106+56*(i/2));
                if(i==2)p.Shot("Upgrades");
                p.Tap(510,289);Require(c.Has(i),"Upgrade UI "+i);
            }
            p.Tap(93,285);Require(c.BuyEmpty(),"Supplied");
            p.Tap(603,100);p.Tap(602,100);
            Require(c.Making[0]==15,"Batch controls");
            c.ForecastKind=1;c.EventKind=2;
            c.Start();p.Shot("FittedCart");
            for(int n=0;n<300;n++)c.Step();
            Require(c.Rain&&c.GuestDelay(7)==40,"Rain");
            p.Shot("RainyCart");
            for(int n=300;n<1200;n++)c.Step();
            Require(!c.Rain&&c.Crowd&&c.GuestDelay(7)==19,"Event crowds");
            p.Shot("StationCrowd");
            ReloadCart(c);
        }
    }
}
