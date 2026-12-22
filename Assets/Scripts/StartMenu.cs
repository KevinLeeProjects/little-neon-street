using System;

namespace LittleNeonStreet
{
    public sealed partial class StartMenu
    {
        public enum Page { Home, Cart, Options, Credits, Quit, World, Character, Files, Erase }
        public enum Key { Up, Down, Left, Right, Accept, Back, Delete }
        public Page Current {get; private set;}
        public int Selection {get; private set;}
        public bool Music=true, Motion=true, Fullscreen, Exit;
        public int Awning;
        public string Stall="";
        public Action Changed;
        string draft="";
        int style, lastX=-1, lastY=-1, home;
        float clock;
        internal float FrameTime{get{return clock;}}
        bool replace;
        readonly string[] options={"MUSIC","MOTION","FULLSCREEN"};
        readonly string[] homeItems={"PLAY","SETTINGS","CREDITS","QUIT"};
        readonly string[] styles={"CHERRY","JADE","HONEY","BERRY"};
        readonly uint[] paint={0xfff14566,0xff2ac0b4,0xffffa634,0xff9961fc};
        public StartMenu()
        {
            BuildFont();
            MakeTitle();
            Array.Copy(classicDefaults,outfit,10);RefreshOwner();
        }
        int Count {get{return Current==Page.Credits?1:Current==Page.Quit?2:4;}}
        int Y(int n)
        {
            switch(Current){
                case Page.Cart: return 149+34*n;
                case Page.Options:return 123+n*36;
                case Page.Credits:return 237;
                case Page.Quit:return 175+n*36;
                default:return 178+n*37;
            }
        }
        int At(int x,int y)
        {
            int cx=Current==Page.Home?126:320;
            if(Math.Abs(x-cx)>(Current==Page.Home?74:89))return -1;
            for(int i=0;i<Count;i++)if(y>=Y(i)&&y<Y(i)+29)return i;
            return -1;
        }
        public void Pointer(int x,int y,bool pressed)
        {
            if(Current==Page.World)return;
            if(!pressed && x==lastX && y==lastY)return;
            lastX=x;lastY=y;
            if(Current==Page.Files||Current==Page.Erase){FilePoint(x,y,pressed);return;}
            if(Current==Page.Character){if(pressed)DesignClick(x,y);return;}
            int hit=At(x,y);
            if(hit<0)return;
            if(Selection!=hit){Selection=hit;replace=false;}
            if(!pressed)return;
            if(Current==Page.Cart && hit==0){replace=true;return;}
            if(Current==Page.Cart && hit==1 && x<320){Press(Key.Left);return;}
            Press(Key.Accept);
        }
        public void Type(char c)
        {
            c=char.ToUpperInvariant(c);
            if(Current==Page.Character){TypeName(c);return;}
            if(Current!=Page.Cart||Selection!=0)return;
            if(!Font.ContainsKey(c)||c=='<'||c=='>')return;
            if(replace)draft="";
            replace=false;
            if(draft.Length<13&&(draft.Length!=0||c!=' '))draft+=c;
        }
        void Show(Page p)
        {
            Current=p;Selection=p==Page.Home?home:0;
            replace=(p==Page.Cart);
            if(replace){draft=Stall.Length>0?Stall:"MOON BITES";style=Awning;}
        }
        public void Press(Key key)
        {
            if(Current==Page.Files||Current==Page.Erase){FileKey(key);return;}
            if(Current==Page.Character){DesignKey(key);return;}
            if(Current==Page.World){
                if(Practicing){LessonKey(key);return;}
                if(TradeKey(key))return;
                if(key==Key.Back) { if(place>=0)place=-1; else LeaveStreet(); }
                if(key==Key.Accept && place==0) EditCart();
                return;
            }
            if(key==Key.Delete)
            {
                if(Current==Page.Cart&&Selection==0&&draft.Length>0)
                    draft=replace?"":draft.Substring(0,draft.Length-1);
                replace=false;return;
            }
            replace=false;
            if(key==Key.Up||key==Key.Down){Selection=(Selection+(key==Key.Up?-1:1)+Count)%Count;return;}
            if(key==Key.Back){if(Current==Page.Home){home=3;Show(Page.Quit);}else if(Current==Page.Cart){if(editing)EnterWorld();else OpenFiles();}else Show(Page.Home);return;}
            if(key!=Key.Accept && !(Current==Page.Options&&Selection<3) && !(Current==Page.Cart&&Selection==1))return;

            switch(Current)
            {
                case Page.Home:
                    home=Selection;
                    editing=false;
                    if(home==0)OpenFiles();
                    else Show((Page)(Selection+1));
                    break;
                case Page.Quit:
                    if(Selection==1)Exit=true;else Show(Page.Home);break;
                case Page.Credits:Show(Page.Home);break;
                case Page.Cart:
                    if(Selection==0)Selection=1;
                    else if(Selection==1) style=(style+(key==Key.Left?3:1))%4;
                    else if(Selection==2){
                        if(draft.Trim().Length==0){Selection=0;break;}
                        if(!editing){DesignOwner();break;}
                        Awning=style;Stall=draft.Trim();
                        CommitProgress();
                        EnterWorld();
                    }else if(editing)EnterWorld();else OpenFiles();
                    break;
                case Page.Options:
                    if(Selection==0) Music=!Music;
                    if(Selection==1) Motion=!Motion;
                    if(Selection==2) Fullscreen=!Fullscreen;
                    if(Selection==3) Show(Page.Home);
                    else if(Changed!=null)Changed();
                    break;
            }
        }
        void Button(int n,string label,string value=null)
        {
            bool active=n==Selection, main=Current==Page.Home;
            int w=main?148:178, x=(main?126:320)-w/2, y=Y(n);
            uint fg=active?Ink:White;
            Panel(x-2,y-2,w+4,35,Ink);
            Panel(x,y,w,31,active?0xffbe405c:0xff423660);
            Panel(x,y,w,29,active?0xffffefaf:0xff80689d);
            Panel(x+2,y+2,w-4,25,active?0xffffbe67:Slate);
            Box(x+4,y+2,w-8,1,active?0xffffdf88:0xff423356);
            if(main){
                Icon(n,x+12,y+5,active?0xff5a2541:(n==1?Mint:n==2?Gold:Pink));
                Text(label,x+44,y+8,2,fg);
            }else if(value!=null){
                Text(label,x+8,y+11,1,fg);
                Text(value,x+w-value.Length*12-8,y+8,2,active?Ink:Mint);
            }else Center(label,320,y+8,2,fg);
            if(!active)return;
            int a=x-18+(Motion?(int)Math.Round(2*Math.Sin(clock*4)):0);
            for(int i=0;i<5;i++)Box(a+i*2,y+6+i*2,2,18-i*4,Gold);
        }

        void Street(float t)
        {
            if(!Motion)return;
            // Neon shimmer, evening lights, steam from the hot pan and rain rings.
            int pulse=(int)(20*Math.Sin(t*2));
            Halo(591,81,34,40,0xff38fff4,48+pulse);
            Halo(621,102,20,21,0xffff3490,41-pulse);
            Halo(389,191,21,23,0xffff6932,52+pulse);
            Halo(582,177,22,25,0xffff6633,55-pulse);
            for(int j=0;j<5;j++) Halo(513-j*23,172+2*j,13,16,Gold,75+(int)(24*Math.Sin(j+t*3)));
            for(int j=0;j<21;j++){
                float f=(t*.34f+j*.37f)%1;
                int x=512+(j%4)*3+(int)(Math.Sin(6*f+j%4)*4-10*f);
                int y=224-(int)(f*32);
                Box(x,y,2+(int)(f*3),2, ((uint)(53*(1-f))<<24)|0xffdfcc);
            }
            for(int i=0;i<110;i++)
            {
                int x=(i*173+31)%635;
                int y=(int)((i*79+t*(70+i%31))%360);
                x+=(360-y)/14;
                if(x<230 || (x>385&&x<605&&y>120&&y<303))continue;
                Box(x,y,1,2+i%4,0x4194bfe8);
            }
            for(int j=0;j<34;j++){
                float f=(t*.84f+j*.137f)%1;
                int x=252+(j*71)%378,y=314+(j*53)%47;
                if(j%3==0){x=322+j*23%42;y=251+(j*17)%55;}
                int w=1+(int)(f*6);
                uint c=((uint)((1-f)*115)<<24)|0xffe2e5;
                Box(x-w,y,w*2,1,c); Box(x-w-1,y+1,1,1,c);Box(x+w,y+1,1,1,c);
                Box(x-w+1,y+2,2*w-2,1,c);
            }
            Star(366,61,1+(int)((Math.Sin(t*3)+1)*1.2),0xfffdaac8);
        }
        void Cart(int cx,int y)
        {
            Box(cx-24,y+30,48,3,Ink);
            Box(cx-18,y+27,7,6,Ink);Box(cx+11,y+27,7,6,Ink);
            Box(cx-20,y+6,40,22,0xffa24753);
            Box(cx-18,y+7,36,11,0xff482344);
            Box(cx-18,y+21,36,5,paint[style]);
            Box(cx-22,y+18,44,3,Gold);
            for(int n=0;n<7;n++){
                uint c=n%2==0?paint[style]:White;
                Box(cx-21+6*n,y,6,7,c);Box(cx-20+6*n,y+7,4,2,c);
                Box(cx-15+5*n,y+15,3,3,n%2==0?Pink:Gold);
            }
        }

        public void Render(float time,bool detail=false)
        {
            ShowCartArt=detail&&Current==Page.World&&AtCounter&&!closePrompt&&!ReadingPanel;
            clock=time;
            if(Current==Page.Character){DesignScreen(time);return;}
            if(Current==Page.Files||Current==Page.Erase){FileScreen();return;}
            if(Current==Page.World){
                DrawBlock(time);
                if(Practicing)DrawLesson();else SaveNotice();
                return;
            }
            if(Current==Page.Home){
                Array.Copy(title,Pixels,Pixels.Length);
                Street(time);
                if(Motion){
                    Star(211,57,2+(int)(2+2*Math.Sin(time*3)),White);
                    Star(45,152,2+(int)(1+Math.Sin(time*2)),Gold);
                }
                for(int n=0;n<4;n++)Button(n,homeItems[n]);
                return;
            }
            for(int p=0;p<Pixels.Length;p++)Pixels[p]=0x990a0820;
            Panel(204,62,232,244,Ink);Panel(206,64,228,238,0xff886598);
            Panel(208,66,224,234,0xff18142f);
            Star(225,88,3,Gold);Star(415,88,3,Gold);
            switch(Current)
            {
                case Page.Cart:
                    Center("YOUR STALL",320,82,2,Mint);
                    Cart(320,102);
                    Center("TYPE A STALL NAME",320,139,1,Lilac);
                    Button(0,draft);
                    if(Selection==0&&(!Motion||time%1<.6f))Box(322+draft.Length*6,155,2,17,Ink);
                    Button(1,"< "+styles[style]+" >");
                    Button(2,editing?"SAVE CHANGES":"NEXT  >");Button(3,"BACK");
                    Center("NIGHT MARKET  /  EXIT 3",320,286,1,Lilac);
                    break;
                case Page.Options:
                    Center("SETTINGS",320,82,2,Mint);
                    for(int j=0;j<3;j++)Button(j,options[j],(j==0?Music:j==1?Motion:Fullscreen)?"ON":"OFF");
                    Button(3,"BACK");Center("SAVED AUTOMATICALLY",320,277,1,Lilac);
                    break;
                case Page.Credits:
                    Center("CREDITS",320,82,2,Mint);
                    Center("LITTLE NEON STREET",320,123,1,Gold);
                    Center("BIPO GAME",320,143,2,White);
                    Center("TITLE THEME / LAST TRAIN",320,175,1,Lilac);
                    Center("ART / OPENAI IMAGE GENERATION",320,191,1,Lilac);
                    Center("CODE AND MUSIC / CODEX",320,207,1,Lilac);
                    Button(0,"BACK");break;
                case Page.Quit:
                    Center("QUIT GAME?",320,82,2,Mint);
                    Center("CLOSE UP FOR THE NIGHT?",320,135,1,White);
                    Button(0,"STAY");Button(1,"QUIT");break;
            }
        }
    }
}
