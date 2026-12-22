using System;
using System.IO;

namespace LittleNeonStreet
{
    internal sealed partial class FoodCart
    {
        internal const int Stove=0,Pan=1,Sign=2,Warmer=3,Fridge=4,Extension=5;
        internal readonly int[] Prices={9000,14000,21000,26000,34000,56000};
        internal int Installed{get;private set;}
        internal int Investment{get;private set;}
        internal int ExtraDish=-1,ExtraQty,ExtraTime;
        readonly int[] carried=new int[3];
        internal bool Has(int i){return (Installed&(1<<i))!=0;}
        internal int BatchLimit{get{return Has(Pan)?10:5;}}
        internal bool CanInstall(int i){
            return !Open&&!Closed&&i>=0&&i<6&&Level>i/2&&!Has(i)
                &&Cash>=Prices[i]&&Making[0]+Making[1]+Making[2]==0;
        }
        internal bool Install(int i){
            if(!CanInstall(i))return false;
            Cash-=Prices[i];Investment+=Prices[i];Installed|=1<<i;
            return true;
        }
        int Expiry(int i){return Night+Life[i]+(Life[i]>0&&Has(Fridge)?2:0);}
        internal int CookTicks(int d,int qty){
            int ticks=15+qty*4+(d==2?7:0);
            return Has(Stove)?(ticks*3+2)/4:ticks;
        }
        internal bool CanAddPan(int d){return Making[d]==0||Has(Extension)&&ExtraDish<0;}
        void ClearExtra(){ExtraDish=-1;ExtraQty=ExtraTime=0;}
        // Making includes both pans, so reservations and unit costs count every portion once.
        void TickPans(){
            for(int d=0;d<3;d++){
                if(Timer[d]==0)continue;
                if(ExtraDish==d&&--ExtraTime==0){
                    Ready[d]+=ExtraQty;Making[d]-=ExtraQty;ClearExtra();
                }
                if(--Timer[d]!=0)continue;
                if(ExtraDish==d){
                    Ready[d]+=Making[d]-ExtraQty;Making[d]=ExtraQty;Timer[d]=ExtraTime;ClearExtra();
                }else{Ready[d]+=Making[d];Making[d]=0;}
            }
        }
        void StoreLeftovers(int d){
            // Older servings leave first. Never carry the same cup twice.
            int keep=Has(Warmer)?Math.Min(3,Ready[d]-carried[d]):0;
            int total=Ready[d]+Making[d];
            long value=keep==0?0:FoodValue[d]*keep/total;
            Waste+=Charge(FoodValue[d]-value);
            FoodValue[d]=value;carried[d]=Ready[d]=keep;Making[d]=Timer[d]=0;
        }

        // A nightly forecast and one unannounced crowd. Kept independent of customer RNG.
        internal int ForecastKind,EventKind;
        internal bool Rain{get{return ForecastKind==1&&Open&&Steps>=300&&Steps<900;}}
        internal bool Cold{get{return ForecastKind==2&&Open;}}
        internal bool Crowd{get{return EventKind>0&&Open&&Steps>=1200&&Steps<1400;}}
        void PlanEvening(){
            Investment=0;
            if(Level==0)return;
            int roll=Guid.NewGuid().GetHashCode()&int.MaxValue;
            ForecastKind=Night==2?1:roll%3;
            EventKind=1+(roll/3)%DishCount;
        }
        internal int GuestDelay(int variation){
            int ticks=(Rush?19:33)+variation;
            if(Rain)ticks+=10;
            if(Crowd)ticks=ticks*3/5;
            return Has(Sign)?ticks*4/5:ticks;
        }
        int LocalDemand(int dish){
            int bonus=Rain&&dish==1?30:Cold&&dish==2?30:Cold&&DishCount==2&&dish==0?20:0;
            return bonus+(Crowd&&EventKind==dish+1?40:0);
        }
        bool HasExtras{get{return Installed!=0||ForecastKind!=0||EventKind!=0;}}
        void WriteExtras(BinaryWriter w){
            w.Write(Installed);w.Write(Investment);w.Write(ExtraDish);w.Write(ExtraQty);w.Write(ExtraTime);
            foreach(int n in carried)w.Write(n);
            w.Write(ForecastKind);w.Write(EventKind);
        }
        bool ReadExtras(BinaryReader r){
            Installed=ReadInt(r,(1<<(Level*2))-1);
            int value=0;
            for(int i=0;i<6;i++)if(Has(i))value+=Prices[i];
            Investment=ReadInt(r,value);
            ExtraDish=ReadInt(r,DishCount-1,-1);ExtraQty=ReadInt(r,BatchLimit);ExtraTime=ReadInt(r,62);
            if(ExtraDish<0){
                if(ExtraQty!=0||ExtraTime!=0)return false;
            }else if(!Has(Extension)||ExtraQty==0||ExtraQty>=Making[ExtraDish]||
                ExtraTime==0||ExtraTime>CookTicks(ExtraDish,ExtraQty))return false;
            for(int i=0;i<3;i++)carried[i]=ReadInt(r,Has(Warmer)?Math.Min(Ready[i],3):0);
            ForecastKind=ReadInt(r,2);EventKind=ReadInt(r,DishCount);
            return Level>0;
        }
    }
}
