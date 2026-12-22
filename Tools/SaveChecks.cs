using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using LittleNeonStreet;

partial class StreetPreview
{
    static void Require(bool value,string reason){if(!value)throw new Exception(reason);}
    static void WaitForStamp(string file,string before){
        var watch=Stopwatch.StartNew();
        while(watch.ElapsedMilliseconds<4000){
            try{if(File.Exists(file)&&File.ReadAllLines(file)[8]!=before)return;}
            catch(IOException){}
            Thread.Sleep(10);
        }
        throw new Exception("Expected autosave did not finish");
    }
    static void CleanTestFolder(string root){
        // Only private fixtures created inside this run's unique directory.
        for(int i=1;i<=6;i++)foreach(string ext in new[]{".sav",".sav.bak",".sav.tmp"})
            File.Delete(Path.Combine(root,"slot-"+i+ext));
        File.Delete(Path.Combine(root,"imported-v1"));Directory.Delete(root);
    }
    static void CheckSaves(){
        string root=Path.Combine(Path.GetTempPath(),"LittleNeonTest-"+Guid.NewGuid().ToString("N"));
        using(var player=new StreetPreview()){
            try{player.RunSlots(root);}
            finally{player.m.FlushSave();if(Directory.Exists(root))CleanTestFolder(root);}
        }
    }
    void RunSlots(string root){
        string one=Path.Combine(root,"slot-1.sav"),two=Path.Combine(root,"slot-2.sav");
        m.Stall="MOON BITES";m.Seen=5;m.Awning=0;m.LoadOwner("2100007500|JIN");
        m.InitSaves(root);m.SaveTick(0);m.Press(StartMenu.Key.Accept);
        Require(m.Current==StartMenu.Page.Files&&File.Exists(one),"Legacy migration");
        m.Pointer(120,93,true);
        Require(m.ActiveSlot==1&&m.Seen==5&&m.OwnerName=="JIN","First slot");
        m.Zoom(1);m.Pan(1,0,.1f);
        string before=File.ReadAllLines(one)[8];
        m.SaveTick(19.99);Require(File.ReadAllLines(one)[8]==before,"Early save");
        m.SaveTick(20);WaitForStamp(one,before);m.SaveTick(20.2);m.Render(2);
        Shot("Autosave");
        Require(File.ReadAllLines(one)[7]=="2","Camera snapshot");
        string stamp=File.ReadAllLines(one)[8];m.SaveTick(40);WaitForStamp(one,stamp);m.SaveTick(40.1);
        m.Press(StartMenu.Key.Back);Require(m.ActiveSlot==0,"No writer at title");
        string first=File.ReadAllText(one);
        m.Press(StartMenu.Key.Accept);m.Pointer(451,93,true);
        Require(m.Stall==""&&m.Seen==0&&m.OwnerName=="MIN","Clean second slot");
        m.Press(StartMenu.Key.Back);Require(!File.Exists(two),"Cancel empty slot");
        m.Pointer(435,95,true);foreach(char c in "JADE KITCHEN")m.Type(c);
        m.Press(StartMenu.Key.Down);m.Press(StartMenu.Key.Right);m.Press(StartMenu.Key.Down);
        m.Press(StartMenu.Key.Accept);foreach(char c in "ARI")m.Type(c);
        for(int j=0;j<4;j++)m.Pointer(569,117,true);
        m.Pointer(480,312,true);Require(m.ActiveSlot==2&&m.OwnerData()[2]=='B',"Create second slot with shadow perm");
        Tap(495,21);Tap(320,93);m.Press(StartMenu.Key.Back);m.Press(StartMenu.Key.Back);
        Require(File.Exists(two)&&File.ReadAllText(one)==first,"Slot isolation");
        m.Press(StartMenu.Key.Accept);Shot("Save_Files");
        m.Pointer(321+235,119,true);Require(m.Current==StartMenu.Page.Erase,"Confirm page");
        Shot("Delete_Save");
        m.Press(StartMenu.Key.Accept);Require(File.Exists(two),"Default to cancel");
        m.Pointer(430,95,true);
        Require(m.Stall=="JADE KITCHEN"&&m.Awning==1&&m.OwnerName=="ARI"&&m.Seen==2,"Second slot state");
        m.Press(StartMenu.Key.Back);m.Press(StartMenu.Key.Accept);
        m.Pointer(129,91,true);Require(m.ZoomLevel==2&&m.OwnerName=="JIN"&&m.Seen==5,"First slot state");
        m.Press(StartMenu.Key.Back);m.Press(StartMenu.Key.Accept);
        m.Press(StartMenu.Key.Delete);m.Press(StartMenu.Key.Right);m.Press(StartMenu.Key.Accept);
        Require(!File.Exists(one)&&!File.Exists(one+".bak")&&File.Exists(two),"Delete only selected slot");
        m.SaveTick(200);Require(!File.Exists(one),"No autosave resurrection");
        var again=new StartMenu{Stall="MOON BITES"};again.InitSaves(root);
        Require(!File.Exists(one),"No reimport after deletion");
        again.Press(StartMenu.Key.Accept);again.Press(StartMenu.Key.Accept);
        Require(again.ActiveSlot==2&&again.OwnerName=="ARI"&&again.OwnerData()[2]=='B',"Restart");
        again.Press(StartMenu.Key.Back);File.WriteAllText(two,"truncated");
        var recovered=new StartMenu();recovered.InitSaves(root);
        recovered.Press(StartMenu.Key.Accept);recovered.Press(StartMenu.Key.Accept);
        Require(recovered.ActiveSlot==2&&recovered.OwnerName=="ARI"&&recovered.OwnerData()[2]=='B',"Backup recovery");
        recovered.Press(StartMenu.Key.Back);
        Require(File.ReadAllLines(two)[0]=="LNS 3","Repaired save");
    }
    static void CheckTimer(){
        string root=Path.Combine(Path.GetTempPath(),"LittleNeonTime-"+Guid.NewGuid().ToString("N"));
        var game=new StartMenu{Stall="TIMER TEST"};
        try{
            game.InitSaves(root);
            string file=Path.Combine(root,"slot-1.sav");
            string before=File.ReadAllLines(file)[8];
            game.Press(StartMenu.Key.Accept);game.Press(StartMenu.Key.Accept);
            var elapsed=Stopwatch.StartNew();
            for(int pass=1;pass<=2;pass++){
                while(elapsed.Elapsed.TotalSeconds<pass*20){game.SaveTick(elapsed.Elapsed.TotalSeconds);Thread.Sleep(15);}
                Require(File.ReadAllLines(file)[8]==before,"Timer fired early");
                game.SaveTick(elapsed.Elapsed.TotalSeconds);WaitForStamp(file,before);
                before=File.ReadAllLines(file)[8];
                File.AppendAllText("timer-check.log","Autosave "+pass+" at "+elapsed.Elapsed.TotalSeconds+" s"+Environment.NewLine);
            }
        }finally{game.FlushSave();if(Directory.Exists(root))CleanTestFolder(root);}
    }
}
