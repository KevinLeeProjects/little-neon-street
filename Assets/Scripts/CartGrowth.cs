using System;
using System.IO;

namespace LittleNeonStreet
{
    internal sealed partial class FoodCart
    {
        // Older businesses have no growth record and keep all their tools.
        internal int Level{get;private set;}
        internal int SoldBefore{get;private set;}
        internal int DishCount{get{return Math.Min(3,Level+1);}}
        internal int Goal{get{return Level==0?5:Level==1?15:30;}}
        internal bool Earned{get{return Level<3&&Served>0&&SoldBefore+Served>=Goal;}}
        internal void BeginSmall(){
            Level=SoldBefore=0;
            Offered[1]=Offered[2]=false;
        }
        void Grow(){
            if(Level==3)return;
            if(Earned){
                Level++;
                if(Level<3)Offered[Level]=true;
            }
            SoldBefore=Math.Min(30,SoldBefore+Served);
        }
        bool ReadGrowth(BinaryReader r){
            int version=r.ReadByte();
            if(version!=1&&version!=2)return false;
            Level=ReadInt(r,version==2?3:2);SoldBefore=ReadInt(r,30);
            if(version==2&&!ReadExtras(r))return false;
            if(Level==3)return true;
            if(Level>0&&SoldBefore<(Level==1?5:15))return false;
            for(int d=DishCount;d<3;d++)
                if(Offered[d]||Making[d]>0||Ready[d]>0||Sales[d]>0)return false;
            for(int i=0;i<Count;i++)if(Queue[i].Food>=DishCount)return false;
            return !AutoStock&&Vendor==2&&(Level>0||(!AutoCook&&!AutoServe))&&
                (Level>=2||Deal==Booking.None);
        }
        int KitPart(int d,int i){return (5*Recipe[d,i]*LocalPrice[i]+Pack[i]-1)/Pack[i];}
        internal int KitPrice(int d){
            int total=0;
            for(int i=0;i<10;i++)total+=KitPart(d,i);
            return total;
        }
        internal bool BuyKit(int d){
            if(Closed||Level>=3||d<0||d>=DishCount)return false;
            if(Cash<KitPrice(d)){Say("NOT ENOUGH CASH");return false;}
            for(int i=0;i<10;i++)if(Stock[i]+5*Recipe[d,i]>Capacity*Pack[i]){
                Say("STORAGE FULL");return false;
            }
            for(int i=0;i<10;i++)if(Recipe[d,i]>0){
                int qty=5*Recipe[d,i],price=KitPart(d,i);
                var list=lots[i];
                var last=list.Count==0?null:list[list.Count-1];
                if(last==null||last.Until!=Expiry(i)){
                    last=new Lot{Until=Expiry(i)};list.Add(last);
                }
                last.Qty+=qty;last.Value+=price*Scale;
                Stock[i]+=qty;Cash-=price;Spent+=price;
            }
            Say("SUPPLIES FOR 5 ADDED");return true;
        }
    }
}
