using System;
using System.IO;
using LittleNeonStreet;
using Stage=LittleNeonStreet.StartMenu.Lesson;
using Key=LittleNeonStreet.StartMenu.Key;

partial class StreetPreview
{
    void SelectTutorialSlot(int index){
        Require(m.Current==StartMenu.Page.Home,"Expected title");
        m.Press(Key.Accept);
        m.Pointer(100+269*(index%2),90+76*(index/2),true);
        if(m.Current==StartMenu.Page.Cart){
            m.Press(Key.Down);m.Press(Key.Right);m.Press(Key.Down);m.Press(Key.Accept);
            m.Pointer(569,117,true);m.Pointer(480,310,true);
        }
        Require(m.ActiveSlot==index+1&&m.Current==StartMenu.Page.World,"Selected tutorial slot");
    }
    void ExpectLesson(Stage stage){
        Require(m.lesson==stage,"Expected tutorial "+stage+" got "+m.lesson);
    }
    void CheckFreshNight(){
        var fresh=new FoodCart();fresh.BeginSmall();
        Require(!m.Practicing&&m.shop.Encode()==fresh.Encode(),"Practice leaked into night one");
        Require(m.Awning==1&&m.OwnerData()[2]=='8'&&m.Stall=="MOON BITES","Practice changed character or cart");
    }
    static void CheckGrowth(){
        using(var p=new StreetPreview()){
            p.Open();p.Tap(495,21);
            var m=p.m;var c=m.shop;
            Require(c.Level==0&&!c.BuyKit(1)&&!c.Cook(1,1),"New cart restrictions");
            p.Tap(244,335);p.Tap(510,125);m.SaveTick(2);
            p.Tap(450,70);p.Tap(550,70);p.Tap(590,144);p.Tap(445,330);p.Tap(401,106);
            Require(!c.AutoCook&&!c.AutoServe&&c.Price[0]==2000&&c.Possible(0)==5,"Hidden controls");
            p.Tap(590,101);p.Tap(515,284);
            Require(c.Open&&c.Making[0]==5,"Starter batch");
            p.Tap(54,295);m.Render(2,true);Require(m.ShowCartArt,"Old supply shortcut removed");
            p.Tap(543,333);m.SaveTick(2.25);
            Require(m.ViewingUnlocks&&c.Steps==0,"Unlocks pause service");
            p.Shot("Unlocks");m.Press(Key.Back);
            Require(!m.ViewingUnlocks,"Unlocks dismissed");
            for(int n=0;n<1200&&c.Served<5;n++){c.Step();c.Serve();}
            Require(c.Earned&&c.Served==5&&c.Deal==FoodCart.Booking.None,"First sales");
            p.Tap(306,295);p.Tap(385,210);m.SaveTick(4);p.Shot("First_Unlock");
            p.Tap(450,220);Require(m.ViewingUnlocks,"Receipt unlocks");
            p.Tap(521,70);Require(!m.ViewingUnlocks&&c.Closed,"Receipt restored");
            c=m.shop=FoodCart.Decode(c.Encode());
            Require(c.Closed&&c.Earned&&c.StockValue==0&&c.Spent==c.Consumed,"Saved unlock");
            p.Tap(500,289);p.Shot("Second_Night");
            p.Tap(190,295);p.Tap(70,104);p.Tap(497,285);p.Tap(75,285);
            Require(c.Has(0)&&!c.Install(2)&&c.Investment==9000,"First equipment tier");
            c=m.shop=ReloadCart(c);
            for(int level=1;level<=2;level++){
                Require(c.Level==level&&c.DishCount==level+1&&c.Offered[level],"New dish");
                p.Tap(345,333);p.Tap(405,105);
                Require(c.Price[0]==2000+100*level,"Menu unlocked");p.Tap(150,335);
                for(int i=0;i<4;i++)Require(c.BuyKit(level),"Restock kits");
                c.AutoCook=c.AutoServe=true;Require(c.Start(),"Next night");
                for(int n=0;n<1800;n++){
                    c.Step();
                    if(n==135)Require((c.Deal==FoodCart.Booking.Offer)==(level==2),"Booking gate");
                }
                Require(c.Earned&&c.StockValue==c.Spent-c.Consumed-c.Waste,"Sales and kit costs");
                c=m.shop=FoodCart.Decode(c.Encode());p.Tap(500,289);
            }
            Require(c.Level==3&&FoodCart.Decode(c.Encode()).Level==3,"Full access persists");
            p.Tap(245,330);p.Tap(265,117);Require(c.Stock[0]>0,"Individual supplies");
        }
        var empty=new FoodCart();empty.BeginSmall();
        Require(empty.BuyKit(0)&&empty.Start(),"Empty night");
        empty.Close();empty.Tomorrow();
        Require(empty.Level==0,"No unlock from closing without sales");
    }
    static void CheckTutorial(){
        CheckGrowth();
        string root=Path.Combine(Path.GetTempPath(),"CartLesson-"+Guid.NewGuid().ToString("N"));
        try{
            using(var a=new StreetPreview()){
                var m=a.m;m.InitSaves(root);
                a.SelectTutorialSlot(0);a.ExpectLesson(Stage.Suppliers);a.Shot("Tutorial");
                m.TogglePause();m.HideInterface();m.DesignOwner();m.EditCart();m.Zoom(1);
                a.Tap(468,330);a.Tap(200,20);
                Require(m.Current==StartMenu.Page.World&&m.ZoomLevel==1,"Tutorial shortcut guard");
                a.ExpectLesson(Stage.Suppliers);
                a.Tap(245,331);a.ExpectLesson(Stage.Restock);a.Shot("Tutorial_Supplies");
                a.Tap(268,120);Require(m.shop.Cash==100000,"Off-target purchase");
                a.Tap(510,124);a.ExpectLesson(Stage.Cook);
                long cash=100000-m.shop.KitPrice(0);
                Require(m.shop.Cash==cash&&m.shop.Possible(0)==5,"One kit");
                m.SaveTick(.9);a.Shot("Tutorial_Delivery");
                a.Tap(343,337);m.Press(Key.Accept);a.ExpectLesson(Stage.Cook);
                Require(m.Delivering&&m.shop.Cash==cash,"Read delivery");
                m.Press(Key.Back);a.SelectTutorialSlot(0);a.ExpectLesson(Stage.Cook);
                Require(!m.Delivering&&m.shop.Stock[0]==500&&m.shop.Cash==cash,"Resume with delivery paid once");
                a.Tap(597,101);Require(m.shop.Making[0]==0,"Unprompted cooking");
                a.Tap(343,337);a.Tap(433,337);a.ExpectLesson(Stage.Cook);
                a.Tap(580,21);
                a.SelectTutorialSlot(1);a.ExpectLesson(Stage.Suppliers);a.Tap(490,20);
                a.ExpectLesson(Stage.Skipped);a.CheckFreshNight();m.Press(Key.Back);
                m.Press(Key.Accept);a.Shot("Tutorial_Files");m.Press(Key.Back);
            }
            using(var a=new StreetPreview()){
                var m=a.m;m.InitSaves(root);
                a.SelectTutorialSlot(1);a.ExpectLesson(Stage.Skipped);a.CheckFreshNight();m.Press(Key.Back);
                a.SelectTutorialSlot(0);a.ExpectLesson(Stage.Cook);a.Shot("Tutorial_Cook");
                a.Tap(555,100);a.ExpectLesson(Stage.Open);a.Tap(493,288);
                Require(!m.shop.Open&&m.shop.Making[0]==1,"Cannot open prematurely");
                m.SaveTick(.5);m.Press(Key.Back);
                a.SelectTutorialSlot(0);a.ExpectLesson(Stage.Open);
                for(int i=6;i<33;i++)m.SaveTick(i*.1);
                Require(m.shop.Ready[0]==1,"Resume pan");
                a.Tap(483,284);a.ExpectLesson(Stage.Serve);
                const int lastWaitTick=349;
                for(int i=33;i<=lastWaitTick;i++)m.SaveTick(i*.1);
                Require(m.shop.Count==1&&m.shop.Queue[0].Wait==0&&m.shop.Lost==0,"Guest must wait");
                a.Shot("Tutorial_Serve");m.Press(Key.Back);
                a.SelectTutorialSlot(0);a.ExpectLesson(Stage.Serve);a.Tap(477,280);
                Require(m.shop.Served==1&&m.shop.Revenue==2000,"Sale");
                a.ExpectLesson(Stage.Receipt);
                int shift=m.shop.Steps;
                double start=lastWaitTick*.1;
                for(int frame=0;frame<=90;frame++){
                    m.SaveTick(start+frame/30.0);
                    m.Render(frame/30f,true);
                    if(frame==12)Require(m.shop.DepartTime==16,"Tutorial handoff advances");
                }
                Require(m.shop.DepartTime==0&&m.shop.Steps==shift&&m.shop.Served==1,"One tutorial sale and departure");
                int revision=m.CartRevision;
                m.SaveTick(start+3.05);m.Render(3.05f,true);
                Require(m.CartRevision==revision,"Cook rests at receipt");
                a.Shot("Tutorial_Receipt");m.Press(Key.Back);
                a.SelectTutorialSlot(0);a.ExpectLesson(Stage.Receipt);a.Tap(500,288);
                a.ExpectLesson(Stage.Completed);a.CheckFreshNight();m.Press(Key.Back);
                a.SelectTutorialSlot(0);a.ExpectLesson(Stage.Completed);a.CheckFreshNight();
                m.Press(Key.Back);m.Press(Key.Accept);m.Pointer(280,120,true);
                Require(m.Current==StartMenu.Page.Erase,"Delete completed tutorial");
                m.Press(Key.Right);m.Press(Key.Accept);m.Press(Key.Back);
                a.SelectTutorialSlot(0);a.ExpectLesson(Stage.Suppliers);
                m.Press(Key.Accept);m.Press(Key.Accept);m.Press(Key.Down);m.Press(Key.Accept);
                a.ExpectLesson(Stage.Skipped);a.CheckFreshNight();m.Press(Key.Back);
                for(int i=2;i<6;i++){
                    a.SelectTutorialSlot(i);a.ExpectLesson(Stage.Suppliers);m.Press(Key.Back);
                }
                // A pre-tutorial slot is an existing business, even with zero sales.
                string file=Path.Combine(root,"slot-2.sav");var lines=File.ReadAllLines(file);
                lines[0]="LNS 2";lines[9]=new FoodCart().Encode();lines[10]="END";Array.Resize(ref lines,11);File.WriteAllLines(file,lines);
            }
            using(var a=new StreetPreview()){
                a.m.InitSaves(root);a.SelectTutorialSlot(1);a.ExpectLesson(Stage.None);
                Require(a.m.shop.Level==3,"Established cart retained");a.m.Press(Key.Back);
            }
        }finally{if(Directory.Exists(root))CleanTestFolder(root);}
    }
}
