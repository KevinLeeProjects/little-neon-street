using System;
using System.Drawing;
using LittleNeonStreet;

partial class StreetPreview
{
    // Show real input and simulation frames. Only the recording camera zooms.
    Rectangle CookingFrame(int i,int frames){
        if(i==0){
            m.SaveTick(3);Tap(245,333);Tap(500,286);m.SaveTick(5);
        }
        m.SaveTick(5+i/30.0);
        if(i==24)Tap(595,100);
        if(i==138)Tap(595,143);
        if(i==252)Tap(595,187);
        if(i==frames-1)for(int d=0;d<3;d++)Require(m.shop.Ready[d]==5,"Recording missed dish "+d);
        double t=Math.Min(1,Math.Min(i,frames-1-i)/32.0);
        t=t*t*(3-2*t);
        int unit=80+(int)Math.Round(140*t);
        return new Rectangle(-(int)Math.Round(510*t),-(int)Math.Round(665*t),16*unit,9*unit);
    }

    static void CheckCooking(){
        using(var p=new StreetPreview()){
            var game=p.m;
            p.OpenEstablished();game.SaveTick(3);p.Tap(150,335);
            var cart=game.shop;
            Require(cart.BuyEmpty(),"Cooking stock");
            double now=3;
            Action step=delegate{
                now+=.05;game.SaveTick(now);game.Render((float)now,true);
            };
            string[] looks={"2100007500|MIN","2180033501|JIN","3100007500|KIM"};
            for(int d=0;d<3;d++){
                game.LoadOwner(looks[d]);step();
                var idle=(uint[])game.CartArt.Clone();
                int baseline=game.CartBaseRevision;
                p.Tap(558,100+42*d);step();
                Require(game.WorkingDish==d&&!Same(idle,game.CartArt),"Start cooking "+d);
                var first=(uint[])game.CartArt.Clone();
                for(int j=0;j<12;j++)step();
                Require(!Same(first,game.CartArt),"Cook moves "+d);
                int revision=game.CartRevision;
                int remaining=cart.Timer[d];
                game.TogglePause();step();step();step();
                Require(revision==game.CartRevision&&remaining==cart.Timer[d],"Pause cooking "+d);
                game.TogglePause();game.Motion=false;step();step();step();
                Require(Same(idle,game.CartArt)&&remaining>cart.Timer[d],"Motion off keeps cooking "+d);
                game.Motion=true;step();
                Require(!Same(idle,game.CartArt),"Resume cooking "+d);
                for(int j=0;j<58;j++)step();
                Require(cart.Ready[d]==1&&game.WorkingDish<0&&Same(idle,game.CartArt),"Restore original pose "+d);
                Require(game.CartBaseRevision==baseline,"Reused counter art "+d);
            }
            for(int d=0;d<3;d++)Require(cart.Cook(d,5),"Batch "+d);
            p.Tap(52,330);
            int seen=0;
            for(int j=0;j<90;j++){
                step();
                Require(!game.ShowCartArt,"Street view");
                if(game.WorkingDish>=0)seen|=1<<game.WorkingDish;
            }
            Require(seen==7,"Share work between dishes "+seen);
            for(int d=0;d<3;d++)Require(cart.Ready[d]==6,"Cooking time unchanged "+d);
        }
        using(var p=new StreetPreview()){
            p.OpenEstablished();p.Tap(150,335);
            var game=p.m;var cart=game.shop;
            game.SaveTick(3);
            cart.AutoCook=cart.AutoStock=true;
            Require(cart.Start(),"Automated cooking");
            game.SaveTick(3.3);game.Render(3.3f,true);
            Require(game.WorkingDish>=0&&game.CartRevision>game.CartBaseRevision,"Auto-cook animation");
        }
    }
}
