using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        const int SlotCount=6;
        const double SaveInterval=20.0;
        sealed class Record
        {
            public string Stall,Owner,Stamp,Name,Trading;
            public int Awning,Seen,X,Y,Zoom;
            public Lesson Tutorial;
            public long Utc;
            public bool Damaged,Recovered;
            public string[] Lines(){
                return new[]{"LNS 3",Stall,Owner,Awning.ToString(),Seen.ToString(),
                    X.ToString(),Y.ToString(),Zoom.ToString(),Utc.ToString(CultureInfo.InvariantCulture),Trading,
                    Tutorial.ToString(),"END"};
            }
            public void SetTime(long ticks){
                Name=Owner.Substring(11);Utc=ticks;
                Stamp=new DateTime(ticks,DateTimeKind.Utc).ToLocalTime().ToString("yyyy/MM/dd  HH:mm",CultureInfo.InvariantCulture);
            }
        }
        readonly Record[] files=new Record[SlotCount];
        string folder;
        int active=-1,creating=-1;
        double now,nextSave,noticeUntil;
        bool saveFailed,storageOffline,queued;
        Task<bool> writing;
        Record inFlight;
        string notice;
        public int ActiveSlot{get{return active+1;}}
        public bool SaveFailed{get{return saveFailed||storageOffline;}}

        bool ValidStall(string name){
            if(string.IsNullOrWhiteSpace(name)||name.Length>13)return false;
            foreach(char c in name)if(!Font.ContainsKey(c)||c=='<'||c=='>')return false;
            return true;
        }
        string SlotPath(int n){return Path.Combine(folder,"slot-"+(n+1)+".sav");}
        Record ReadRecord(string path){
            if(!File.Exists(path))return null;
            string[] v=File.ReadAllLines(path);
            int a,s,x,y,z;long ticks;
            bool old=v.Length==10&&v[0]=="LNS 1";
            bool previousVersion=v.Length==11&&v[0]=="LNS 2";
            bool guided=v.Length==12&&v[0]=="LNS 3";
            if((!old&&!previousVersion&&!guided)||v[v.Length-1]!="END"||!ValidStall(v[1])||!ValidOwner(v[2])||
               !int.TryParse(v[3],out a)||a<0||a>3||!int.TryParse(v[4],out s)||s<0||s>15||
               !int.TryParse(v[5],out x)||x<0||x>=MapW||!int.TryParse(v[6],out y)||y<0||y>=MapH||
               !int.TryParse(v[7],out z)||z<0||z>=steps.Length||
               !long.TryParse(v[8],out ticks)||ticks<=0||ticks>DateTime.MaxValue.Ticks)return null;
            var r=new Record{Stall=v[1],Owner=v[2],Awning=a,Seen=s,X=x,Y=y,Zoom=z};
            // Legacy slots are established businesses, even if never opened.
            if(guided&&(!Enum.TryParse(v[10],out r.Tutorial)||r.Tutorial.ToString()!=v[10]||
                !Enum.IsDefined(typeof(Lesson),r.Tutorial)))return null;
            if(!old){
                var cart=FoodCart.Decode(v[9]);
                if(cart==null||!ValidPractice(r.Tutorial,cart))return null;
                r.Trading=v[9];
            }
            r.SetTime(ticks);return r;
        }
        void ReadSlot(int index){
            string path=SlotPath(index);
            var r=ReadRecord(path);
            if(r==null){
                r=ReadRecord(path+".bak");
                if(r!=null)r.Recovered=true;
                else if(File.Exists(path)||File.Exists(path+".bak"))r=new Record{Damaged=true};
            }
            files[index]=r;
        }
        static bool WriteRecord(string path,Record snapshot,bool keepBackup){
            if(path==null)return true; // In-memory preview capture, never touch a player's saves.
            try{
                string temp=path+".tmp";
                File.WriteAllLines(temp,snapshot.Lines());
                if(File.Exists(path))File.Replace(temp,path,keepBackup?path+".bak":null);
                else File.Move(temp,path);
                return true;
            }catch(IOException){return false;}
             catch(UnauthorizedAccessException){return false;}
        }
        // Older builds stored one cart in preview.txt or PlayerPrefs. Import once,
        // then ignore that legacy copy even if the player deletes every slot.
        public void InitSaves(string directory){
            folder=directory;
            try{
                Directory.CreateDirectory(folder);
                for(int n=0;n<SlotCount;n++)ReadSlot(n);
                string marker=Path.Combine(folder,"imported-v1");
                if(!File.Exists(marker)){
                    if(ValidStall(Stall)&&files[0]==null){
                        Recenter();
                        var record=Snapshot();
                        if(!WriteRecord(SlotPath(0),record,false))throw new IOException();
                        files[0]=record;
                    }
                    File.WriteAllText(marker,"1");
                }
                storageOffline=false;
            }catch(IOException){storageOffline=true;}
             catch(UnauthorizedAccessException){storageOffline=true;}
        }
        Record Snapshot(){
            var r=new Record{Tutorial=lesson,Trading=shop.Encode(),Stall=Stall,Owner=OwnerData(),Awning=Awning,Seen=Seen,
                X=(int)Math.Round(camX),Y=(int)Math.Round(camY),Zoom=zoom};
            r.SetTime(DateTime.UtcNow.Ticks);return r;
        }
        void OpenFiles(){
            if(storageOffline)InitSaves(folder);
            Show(Page.Files);creating=-1;
            long newest=0;
            for(int i=0;i<SlotCount;i++){
                var r=files[i];if(r==null||r.Damaged||r.Utc<=newest)continue;
                newest=r.Utc;Selection=i;
            }
        }
        void ChooseFile(int index){
            if(storageOffline){OpenFiles();return;}
            var r=files[index];
            if(r!=null&&r.Damaged)return;
            RestoreShop(r==null?null:r.Trading);
            ResumeLesson(r==null?Lesson.None:r.Tutorial);
            editing=false;ambient=0;place=-1;px=py=-1;notice=null;saveFailed=false;
            if(r==null){
                creating=index;Stall="";Awning=Seen=0;
                LoadOwner("2100007500|MIN");Show(Page.Cart);return;
            }
            Stall=r.Stall;Awning=r.Awning;Seen=r.Seen;LoadOwner(r.Owner);
            active=index;nextSave=now+SaveInterval;EnterWorld();
            camX=r.X;camY=r.Y;zoom=r.Zoom;ClampView();
            if(r.Recovered)Notify("BACKUP LOADED");
        }
        void Notify(string message){notice=message;noticeUntil=now+2.5;}
        void CommitProgress(){
            if(lessonAction)return; // Commit the action and its next instruction together.
            if(active<0){
                if(creating<0)return;
                active=creating;creating=-1;nextSave=now+SaveInterval;
                shop.BeginSmall();
                ResumeLesson(Lesson.Suppliers);
                Recenter();
            }
            QueueSave(false);
        }
        void QueueSave(bool automatic){
            if(active<0)return;
            if(writing!=null){queued=true;return;}
            var snapshot=Snapshot();
            bool backup=files[active]!=null&&!files[active].Recovered;
            string path=folder==null?null:SlotPath(active);
            inFlight=snapshot;
            savedByTimer=automatic;
            // No Unity API or mutable live game state is accessed by this worker.
            writing=Task.Run(()=>WriteRecord(path,snapshot,backup));
        }
        bool savedByTimer;
        void FinishWrite(){
            if(writing==null)return;
            saveFailed=!writing.Result;
            if(!saveFailed){
                files[active]=inFlight;
                if(savedByTimer)Notify("AUTOSAVED");
            }
            writing=null;inFlight=null;
        }
        public void SaveTick(double seconds){
            AdvanceShop(seconds-now);
            now=seconds;
            if(active<0)return;
            if(writing!=null&&writing.IsCompleted)FinishWrite();
            if(now>=nextSave){
                nextSave+=SaveInterval*(1+Math.Floor((now-nextSave)/SaveInterval));
                queued=false;QueueSave(true);
            }else if(queued&&writing==null){queued=false;QueueSave(false);}
        }
        public bool FlushSave(){
            if(active<0)return true;
            FinishWrite();queued=false;
            var record=Snapshot();
            saveFailed=!WriteRecord(folder==null?null:SlotPath(active),record,
                files[active]!=null&&!files[active].Recovered);
            if(!saveFailed)files[active]=record;
            return !saveFailed;
        }
        void LeaveStreet(){
            if(!FlushSave())return;
            active=-1;notice=null;Show(Page.Home);
        }
        void DeleteFile(int index){
            // Only reachable from the confirmation page with no active writer.
            if(active>=0||storageOffline||files[index]==null)return;
            try{
                if(folder!=null){
                    string path=SlotPath(index);
                    File.Delete(path+".tmp");File.Delete(path+".bak");File.Delete(path);
                }
                files[index]=null;Notify("SAVE DELETED");
            }catch(IOException){Notify("DELETE FAILED");}
             catch(UnauthorizedAccessException){Notify("DELETE FAILED");}
        }
    }
}
