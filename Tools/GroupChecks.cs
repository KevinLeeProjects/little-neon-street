using System;
using LittleNeonStreet;
using Booking=LittleNeonStreet.FoodCart.Booking;

partial class StreetPreview
{
    static void CheckGroups(){
        // Force every possible turnout in a test copy. Walk-in buyers are
        // suppressed here to verify the group ledger to the last won.
        int full=0;
        for(int j=0;j<11;j++){
            var c=new FoodCart();c.BuyEmpty();c.Start();
            var field=typeof(FoodCart).GetField("bookingSeed",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            field.SetValue(c,j);
            c.NextGuest=1700;
            while(c.Steps<135)c.Step();
            Require(c.Deal==Booking.Offer&&c.GroupDish==0,"First booking");
            Require(c.Choose(j==8?Booking.Firm:Booking.Standby)&&!c.Choose(Booking.Firm),"One choice");
            c.AutoCook=j!=10;
            while(!c.Forecast&&c.Steps<c.Pickup-140)c.Step();
            if(j==9)Require(c.Choose(Booking.Reduced),"Reduce after update");
            var copy=FoodCart.Decode(c.Encode());
            Require(copy!=null&&copy.Encode()==c.Encode(),"Save during booking");
            while(c.Steps<c.Pickup){c.Step();copy.Step();}
            Require(copy.Encode()==c.Encode(),"No reroll on reload");
            int sold=j==10?0:j==9?3:j==8?4:j<3||j==4?8:2;
            if(sold==8)full++;
            Require(c.GroupSold==sold&&c.Served==sold&&c.GroupWaste==(sold==2?6:0),"Turnout "+j);
            Require(c.GroupRevenue==sold*(j==8||j==9?1800:2200)&&c.Revenue==c.GroupRevenue,"Quoted rate");
            Require(c.Cash==c.Opening-c.Spent+c.GroupRevenue&&c.Consumed+c.Waste+c.StockValue==c.Spent,"Group conservation");
            Require(c.GroupCost==c.Consumed+c.Waste&&c.Deal==(j==10?Booking.Short:Booking.Paid),"Group cost");
            while(c.Steps<895)c.Step();
            Require(c.GroupDish!=0&&c.Deal==Booking.Offer,"Different dinner order");
            c.Choose(Booking.Firm);c.Close();
            Require(c.Deal==Booking.Short&&FoodCart.Decode(c.Encode())!=null,"Early close");
            c.Tomorrow();
            Require(c.GroupRevenue==0&&c.Deal==Booking.None,"Booking cleared");
        }
        Require(full==4,"Crowd odds");
        var legacy=new FoodCart();legacy.BuyEmpty();legacy.Start();
        byte[] raw=Convert.FromBase64String(legacy.Encode());
        var migrated=FoodCart.Decode(Convert.ToBase64String(raw,0,raw.Length-61));
        Require(migrated!=null&&migrated.Open&&migrated.Cash==legacy.Cash,"Old open business");
        Require(FoodCart.Decode(Convert.ToBase64String(raw,0,raw.Length-1))==null,"Truncated booking");
        using(var p=new StreetPreview()){
            p.OpenEstablished();p.Tap(150,335);
            var game=p.m;var c=game.shop;
            c.AutoStock=c.AutoCook=c.AutoServe=true;
            game.SaveTick(3);p.Tap(520,288);
            double seconds=3;
            Action advance=delegate{seconds+=.5;game.SaveTick(seconds);};
            for(int j=0;j<30;j++)advance();
            p.Shot("Group_Notice");
            p.Tap(78,117);
            int before=c.Steps;
            advance();game.Press(StartMenu.Key.Accept);advance();
            Require(before==c.Steps&&c.Deal==Booking.Offer,"Service paused for decision");
            p.Shot("Group_Offer");
            p.Tap(458,276);
            Require(c.Deal==Booking.Standby,"Booking input");
            for(int j=0;j<35;j++)advance();
            Require(c.Forecast,"Turnout update");
            p.Shot("Group_Forecast");
            p.Tap(78,117);p.Shot("Group_Update");p.Tap(150,273);
            Require(c.Deal==Booking.Reduced,"Downsize input");
            for(int j=0;j<21;j++)advance();
            p.Shot("Group_Pickup");
            for(int j=0;j<7;j++)advance();
            Require(c.GroupSold==3&&c.GroupRevenue==5400,"Automatic fulfillment");
            p.Shot("Group_Result");
            p.Tap(524,330);p.Shot("Group_Finance");
        }
    }
}
