using System;
using System.IO;

namespace LittleNeonStreet
{
    internal sealed partial class FoodCart
    {
        // A booking is a promise to pack food at pickup. Existing tickets
        // retain priority. Unpacked portions are still available to the cart.
        internal enum Booking { None, Offer, Firm, Standby, Reduced, Paid, Short, Passed }
        internal Booking Deal;
        internal int Partner,Pickup,Booked,GroupSold,GroupWaste,GroupRevenue,LastGroupPaid,LastGroupSold;
        internal long LastGroupCost,GroupCost;
        internal readonly string[] Partners={"PIXEL CAT PC","EXIT 3","ROOFTOP FLATS","NIGHT MART"};
        internal readonly string[] Requests={
            "OUR TEAM IS IN THE FINALS. CAN YOU FEED THE FANS?",
            "THE TRAIN IS LATE. SOME RIDERS MAY TAKE A BUS.",
            "MOVIE NIGHT ON THE ROOF. WILL THE RAIN HOLD OFF?",
            "WE MIGHT HAVE AN EXTRA CREW FOR THE NIGHT SHIFT."
        };
        internal readonly string[] GoodNews={"WE WON THE FIRST ROUND","DELAY EXTENDED","SKIES CLEARING","EXTRA CREW CALLED"};
        internal readonly string[] BadNews={"OUR TEAM IS BEHIND","BUSES ARRIVING","RAIN ON THE ROOF","CREW MAY GO HOME"};
        // Independent of the stream for walk-ins. Persist the draw so a
        // reload cannot change a forecast or reroll the final turnout.
        int bookingSeed;
        int draw;
        internal int GroupDish{get{return Partner==3?0:Partner;}}
        internal bool Pending{get{return Deal==Booking.Firm||Deal==Booking.Standby||Deal==Booking.Reduced;}}
        internal bool Forecast{get{return Deal==Booking.Standby&&Pickup-Steps<=140;}}
        internal bool Positive{get{return draw<4;}}
        internal bool FullHouse{get{return draw<3||draw==4;}}
        internal int FirmRate{get{return Fair[GroupDish]-200;}}
        internal int CrowdRate{get{return Fair[GroupDish]+200;}}
        internal int GroupReady{get{return Math.Max(0,Ready[GroupDish]-WaitingFor(GroupDish));}}
        internal int GroupCapacity{get{return Math.Max(0,Ready[GroupDish]+Making[GroupDish]+
            Math.Min(Possible(GroupDish),Math.Max(0,Stock[8]-ReservedCups(GroupDish)))-WaitingFor(GroupDish));}}
        internal int Held(int d){return Pending&&d==GroupDish?Booked:0;}
        void ResetGroup(){
            Deal=Booking.None;
            bookingSeed=Partner=draw=0;
            Pickup=Booked=GroupSold=GroupWaste=GroupRevenue=LastGroupPaid=LastGroupSold=0;
            LastGroupCost=GroupCost=0;
        }
        void OfferGroup(){
            int bits=Steps==135?bookingSeed:bookingSeed>>10;
            int first=Night==1?0:(bookingSeed>>4)%4;
            Partner=Steps==135?first:(first+1+(bits>>4)%3)%4;
            if(Steps!=135&&GroupDish==(first==3?0:first))Partner=1+(bits>>6)%2;
            draw=bits&7;
            Deal=Booking.Offer;Pickup=Steps+260;
            LastGroupCost=LastGroupPaid=LastGroupSold=Booked=0;
        }
        internal bool Choose(Booking choice){
            if(!Open)return false;
            if(Deal==Booking.Offer){
                if(choice==Booking.Passed){Deal=choice;return true;}
                if(choice!=Booking.Firm&&choice!=Booking.Standby)return false;
                Pickup=Steps+310;
                Booked=choice==Booking.Firm?4:8;
            }else if(Forecast&&choice==Booking.Reduced)Booked=3;
            else return false;
            Deal=choice;return true;
        }
        void GroupStep(){
            if(Steps==135||Steps==895)OfferGroup();
            if(Steps<Pickup)return;
            if(Deal==Booking.Offer)Deal=Booking.Passed;
            if(!Pending)return;
            if(GroupReady<Booked){Deal=Booking.Short;return;}
            int d=GroupDish;
            LastGroupSold=Deal==Booking.Standby&&!FullHouse?2:Booked;
            LastGroupPaid=LastGroupSold*(Deal==Booking.Standby?CrowdRate:FirmRate);
            // All packed portions leave the cart, even when fans stay home.
            // Share the same moving average and rounding carry as walk-ins.
            long before=Consumed+Waste;
            for(int i=0;i<Booked;i++){
                long charge=TakeServing(d);
                if(i<LastGroupSold)Consumed+=charge;else Waste+=charge;
            }
            LastGroupCost=Consumed+Waste-before;
            GroupCost+=LastGroupCost;GroupWaste+=Booked-LastGroupSold;
            Cash+=LastGroupPaid;Income[d]+=LastGroupPaid;Revenue+=LastGroupPaid;
            Sales[d]+=LastGroupSold;GroupRevenue+=LastGroupPaid;GroupSold+=LastGroupSold;
            Deal=Booking.Paid;
        }
        void WriteGroup(BinaryWriter w){
            w.Write((byte)1);w.Write(bookingSeed);w.Write((int)Deal);w.Write(Partner);
            w.Write(draw);w.Write(Pickup);w.Write(Booked);w.Write(LastGroupSold);w.Write(LastGroupPaid);
            w.Write(LastGroupCost);w.Write(GroupSold);w.Write(GroupWaste);w.Write(GroupRevenue);w.Write(GroupCost);
        }
        bool ReadGroup(BinaryReader r){
            if(r.ReadByte()!=1)return false;
            bookingSeed=ReadInt(r,int.MaxValue);Deal=(Booking)ReadInt(r,(int)Booking.Passed);
            Partner=ReadInt(r,3);draw=ReadInt(r,7);Pickup=ReadInt(r,Duration);Booked=ReadInt(r,8);
            LastGroupSold=ReadInt(r,Booked);LastGroupPaid=ReadInt(r,17600);LastGroupCost=Money(r);
            GroupSold=ReadInt(r,16);GroupWaste=ReadInt(r,12);GroupRevenue=ReadInt(r,35200);GroupCost=Money(r);
            if((Pending||Deal==Booking.Offer)&&(!Open||Pickup<=Steps||Pickup-Steps>310))return false;
            if(Pending&&Booked!=(Deal==Booking.Reduced?3:Deal==Booking.Firm?4:8))return false;
            return GroupSold<=Served&&LastGroupSold<=GroupSold&&GroupRevenue<=Revenue&&
                LastGroupPaid<=GroupRevenue&&LastGroupCost<=GroupCost&&GroupCost<=Consumed+Waste;
        }
    }
}
