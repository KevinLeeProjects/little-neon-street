using System;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        // Names are persisted in each slot. None includes games from before 0.3.1.
        internal enum Lesson
        {
            None, Suppliers, Restock, Inventory, Menu, Price, Counter, Cook,
            Open, Serve, Finance, Receipt, Completed, Skipped
        }
        internal Lesson lesson;
        bool lessonAction,skipFocus;
        static bool InLesson(Lesson stage){return stage>=Lesson.Suppliers&&stage<=Lesson.Receipt;}
        internal bool Practicing{get{return InLesson(lesson);}}
        bool LessonWaiting{
            get{return (lesson==Lesson.Open&&shop.Making[0]>0)||
                (lesson==Lesson.Serve&&(shop.Count==0||shop.Queue[0].Walk>0));}
        }

        // Highlight and activate the very same control used on a real shift.
        struct Guide
        {
            public int Tab,X,Y,W,H;
            public string Title,Tip;
            public Guide(int page,int x,int y,int w,int h,string title,string tip){
                Tab=page;X=x;Y=y;W=w;H=h;Title=title;Tip=tip;
            }
        }
        readonly Guide[] guides={
            new Guide(),
            new Guide(0,204,322,93,28,"YOUR FIRST SALE","OPEN SUPPLIERS TO STOCK YOUR PRACTICE CART."),
            new Guide(2,409,275,184,26,"RESTOCK LOW","CLICK RESTOCK LOW TO BUY ALL 10 ITEMS AT ONCE."),
            new Guide(1,301,322,93,28,"CHECK YOUR STOCK","OPEN INVENTORY TO SEE WHAT YOU BOUGHT."),
            new Guide(3,398,322,93,28,"WATCH THE EXPIRY","ONIONS LAST 3 NIGHTS. OPEN MENU TO SET PRICES."),
            new Guide(4,390,95,28,21,"SET YOUR PRICE","TAP + FOR 떡볶이 (SPICY RICE CAKES) AT \u20a92,100."),
            new Guide(4,410,275,180,26,"HEAD TO THE COUNTER","GUESTS WEIGH PRICE AND TASTE. GO TO COUNTER."),
            new Guide(1,540,88,37,31,"COOK ONE CUP","PRESS +1 BESIDE 떡볶이 (SPICY RICE CAKES)."),
            new Guide(1,412,272,207,28,"OPEN YOUR CART","ONE CUP READY. SELECT OPEN FOR BUSINESS."),
            new Guide(1,412,272,207,28,"SERVE THE ORDER","THE ICON SHOWS THE ORDER. PRESS SERVE ORDER."),
            new Guide(1,495,322,93,28,"FIRST SALE!","OPEN FINANCE TO SEE HOW MUCH YOU EARNED."),
            new Guide(5,408,275,180,26,"TUTORIAL COMPLETE","SALES MINUS FOOD COST AND WASTE GIVE PROFIT.")
        };

        // Keep the original guide for older slots already partway through it.
        Guide CurrentGuide(){
            if(shop.Level==0)switch(lesson){
                case Lesson.Suppliers:return new Guide(0,204,322,93,28,"YOUR FIRST SALE","OPEN SUPPLIES TO GET YOUR FIRST PACK.");
                case Lesson.Restock:return new Guide(2,430,110,149,31,"BUY ONE PACK","ONE PACK HAS EVERYTHING FOR 5 CUPS.");
                case Lesson.Receipt:return new Guide(1,412,272,207,28,"FIRST SALE!","SELL 5 CUPS TO UNLOCK ODENG AND PRICING.");
            }
            return guides[(int)lesson];
        }
        // Reject inconsistent checkpoints so normal backup recovery can run.
        static bool ValidPractice(Lesson stage,FoodCart cart){
            if(!InLesson(stage))return true;
            if(cart.Level==0&&(stage>=Lesson.Inventory&&stage<=Lesson.Counter||stage==Lesson.Finance))return false;
            if(cart.Night!=1||cart.Closed||cart.AutoServe||cart.AutoCook||cart.AutoStock)return false;
            if(cart.Open!=(stage>=Lesson.Serve)||cart.Served!=(stage>=Lesson.Finance?1:0))return false;
            if(stage>=Lesson.Inventory&&stage<=Lesson.Cook&&cart.Possible(0)<1)return false;
            if((stage==Lesson.Open||stage==Lesson.Serve)&&cart.Making[0]+cart.Ready[0]!=1)return false;
            if(stage==Lesson.Serve&&cart.Steps>0&&(cart.Count!=1||cart.Queue[0].Food!=0))return false;
            return true;
        }
        void ResumeLesson(Lesson stage){
            lesson=stage;skipFocus=false;
            if(Practicing)SetTab(CurrentGuide().Tab);
        }
        void StartRealNight(bool skipped){
            // Only dedicated practice slots reach here. Do not rebuild the
            // character, awning, stall or save slot when clearing the demo till.
            if(!Practicing)return;
            bool starter=shop.Level==0;
            RestoreShop(null);
            if(starter)shop.BeginSmall();
            ResumeLesson(skipped?Lesson.Skipped:Lesson.Completed);
            EnterWorld();px=py=-1;
            CommitProgress();Notify("NIGHT 1 / GOOD LUCK!");
        }
        void LessonKey(Key key){
            if(key==Key.Back){LeaveStreet();return;}
            if(key==Key.Up||key==Key.Down||key==Key.Left||key==Key.Right)skipFocus=!skipFocus;
            if(key==Key.Accept){
                if(skipFocus)StartRealNight(true);
                else DoLessonAction();
            }
        }
        void LessonClick(int x,int y){
            px=x;py=y;skipFocus=false;
            if(In(441,10,103,26)){StartRealNight(true);return;}
            if(In(550,10,79,26)){LeaveStreet();return;}
            var step=CurrentGuide();
            if(In(step.X,step.Y,step.W,step.H))DoLessonAction();
        }
        void DoLessonAction(){
            if(Delivering||LessonWaiting)return;
            if(lesson==Lesson.Receipt){StartRealNight(false);return;}
            Guide step=CurrentGuide();
            lessonAction=true;
            try{TradeClick(step.X+step.W/2,step.Y+step.H/2);}
            finally{lessonAction=false;}
            Lesson next=lesson+1;
            if(shop.Level==0&&lesson==Lesson.Restock)next=Lesson.Cook;
            if(shop.Level==0&&lesson==Lesson.Serve)next=Lesson.Receipt;
            if(!ValidPractice(next,shop))return;
            ResumeLesson(next);
            CommitProgress();
        }
        void GuideFrame(Guide g,bool wait){
            int x=g.X-3,y=g.Y-3,w=g.W+6,h=g.H+6;
            uint color=wait?Mint:Gold;
            Box(x,y,w,2,color);Box(x,y+h-2,w,2,color);
            Box(x,y,2,h,color);Box(x+w-2,y,2,h,color);
            int bob=Motion?(int)(2*Math.Sin(clock*5)):0;
            bool below=lesson==Lesson.Cook||wait||shop.Level==0&&lesson==Lesson.Receipt;
            int arrow=below?y+h+3+bob:y-4-bob;
            for(int i=0;i<7;i++){
                int row=arrow+(below?i:-i);
                Box(x+w/2-i-1,row,3+i*2,1,Ink);
                if(i<6)Box(x+w/2-i,row,1+i*2,1,Gold);
            }
        }
        void DrawLesson(){
            var guide=CurrentGuide();
            bool waiting=LessonWaiting;
            // Use the normal HUD's space to leave the hands-on controls visible.
            Box(0,0,W,48,Ink);Box(0,46,W,2,Line);
            Panel(8,6,109,35,Muted);
            Star(19,17,3,Gold);Text("TUTORIAL",28,14,1,Mint);
            bool starter=shop.Level==0;
            int number=(int)lesson;
            if(starter&&lesson>=Lesson.Cook)number-=lesson==Lesson.Receipt?5:4;
            Amount(number,106,14,Gold,false);
            for(int i=0;i<(starter?6:(int)Lesson.Receipt);i++)
                Box(14+i*9,29,7,4,i<number?Mint:Line);
            string title=guide.Title,tip=guide.Tip;
            if(Delivering){
                title="RESTOCK COMPLETE";
                tip=starter?"5 CUPS IN STOCK. NEXT, COOK ONE CUP.":"ADDED SHOWS WHAT ARRIVED. NEXT, CHECK INVENTORY.";
            }else if(waiting){
                title=lesson==Lesson.Open?"SIMMERING...":"FIRST CUSTOMER";
                tip=lesson==Lesson.Open?"THE GOLD BAR SHOWS YOUR COOKING TIME.":"WATCH FOR THE ORDER ABOVE THE GUEST.";
            }
            Text(title,129,8,2,White);
            Text(tip,129,30,1,Lilac);
            TradeButton(441,10,103,26,"SKIP TUTORIAL",skipFocus?Gold:Plum);
            TradeButton(550,10,79,26,"SAVE & EXIT",Muted);
            if(Delivering)return;

            if(lesson==Lesson.Suppliers){
                Card(349,84,274,157,Gold);
                for(int j=0;j<16;j++){
                    int x=358+16*j;
                    uint stripe=j%2==0?paint[Awning]:White;
                    Box(x,92,16,7,stripe);Box(x+2,99,12,3,stripe);
                }
                Dish(0,366,113);Text("PRACTICE NIGHT",401,117,2,Gold);
                Text("LEARN THE COUNTER AT",366,146,1,Lilac);
                Text(Stall,366,159,2,Mint);
                Text("TRY A SALE WITH PRACTICE MONEY.",366,187,1,White);
                Text("FINISH OR SKIP TO BEGIN NIGHT 1",366,200,1,White);
                Text("WITH YOUR FULL \u20a9100,000.",366,213,1,White);
                Card(10,277,220,37,Line);
                Text("CLICK THE GOLD FRAME OR PRESS ENTER",16,285,1,White);
                Text("TAB TO SELECT SKIP  /  ESC TO EXIT",16,298,1,Lilac);
            }else if(starter&&lesson==Lesson.Receipt){
                Panel(397,214,225,89,Muted);
                Text("PRACTICE SALE",411,226,1,White);Amount(shop.Revenue,605,226,Mint);
                Text("PROFIT",411,241,1,White);Amount(shop.Profit,605,241,Gold);
                Text("START FRESH WITH 100,000 WON.",411,257,1,Lilac);
                TradeButton(412,272,207,28,"START NIGHT 1  >",Gold);
            }else if(lesson==Lesson.Receipt){
                Box(41,269,556,36,0xff241b3e);
                Text("YOUR REAL CART STARTS FRESH.",48,278,1,White);
                Text("NIGHT 1   /   \u20a9100,000   /   EMPTY PANTRY",48,291,1,Mint);
                TradeButton(408,275,180,26,"START NIGHT 1  >",Gold);
            }
            if(waiting){
                if(lesson==Lesson.Open)GuideFrame(new Guide(1,535,88,78,31,null,null),true);
            }else GuideFrame(guide,false);
            if(saveFailed){Card(204,50,232,20,Pink);Center("SAVE FAILED / CHECK STORAGE",320,57,1,White);}
        }
    }
}
