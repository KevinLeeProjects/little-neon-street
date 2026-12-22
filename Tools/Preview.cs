// Windows street preview. Uses the same pixel layer and input state machine as the Unity build.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using LittleNeonStreet;
partial class StreetPreview : Form {
    readonly StartMenu m=new StartMenu();
    readonly Stopwatch timer=Stopwatch.StartNew();
    readonly Timer tick=new Timer();
    readonly Bitmap layer=new Bitmap(640,360,PixelFormat.Format32bppArgb);
    Bitmap detail;
    int detailRevision=-1;
    readonly Bitmap scene=new Bitmap(typeof(StreetPreview).Assembly.GetManifestResourceStream("Dusk.png"));
    readonly string pref=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Bipo Game","Little Neon Street","preview.txt");
    readonly SoundPlayer music=new SoundPlayer(typeof(StreetPreview).Assembly.GetManifestResourceStream("LastTrain.wav"));
    bool playing, full;
    PreviewDisplay display;
    protected override CreateParams CreateParams {
        get{var p=base.CreateParams;p.ClassStyle|=0x20;return p;} // CS_OWNDC
    }
    Rectangle normal;
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern short GetKeyState(int key);
    bool Held(Keys key){return (GetKeyState((int)key)&0x8000)!=0;}
    StreetPreview(){
        using(var input=typeof(StreetPreview).Assembly.GetManifestResourceStream("FirstBlock.bytes"))
        using(var r=new BinaryReader(input))m.LoadBlock(r.ReadBytes((int)input.Length));
    }
    [STAThread] static void Main(string[] args){
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        using(var app=new StreetPreview()){
            if(args.Length>0&&args[0]=="--displaycheck"){
                try{app.CheckDisplay();}catch(Exception ex){File.AppendAllText("display-test.txt",ex.ToString());Environment.ExitCode=1;}return;
            }
            if(args.Length>0&&args[0]=="--timecheck"){try{CheckTimer();}catch(Exception ex){File.WriteAllText("timer-error.log",ex.ToString());Environment.ExitCode=1;}return;}if(args.Length>0&&args[0]=="--check") {try{app.Check();}catch(Exception ex){File.WriteAllText("check-error.log",ex.ToString());Environment.ExitCode=1;}return;}
            if(args.Length>0&&(args[0]=="--capture"||args[0]=="--trade"||args[0]=="--tutorial"||args[0]=="--cooking")){
                app.CaptureStreet(args[0]=="--trade",args[0]=="--tutorial",args[0]=="--cooking");return;
            }
            app.Init();
            Application.Run(app);
        }
    }
    void Init(){
        Text="Little Neon Street  /  Cart Upgrades   v0.3.9";
        SetStyle(ControlStyles.Opaque|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
        BackColor=Color.Black; StartPosition=FormStartPosition.CenterScreen;
        var area=Screen.PrimaryScreen.WorkingArea;
        int unit=Math.Min(90,Math.Min((area.Width-64)/16,(area.Height-96)/9));
        ClientSize=new Size(unit*16,unit*9); MinimumSize=new Size(656,399);
        try{if(File.Exists(pref)){
            string[] v=File.ReadAllLines(pref);
            if(v.Length>6)m.LoadOwner(v[6]);
            if(v.Length>5)m.Seen=int.Parse(v[5])&15;
            if(v.Length>=5){
                m.Music=v[0]=="1";m.Motion=v[1]=="1";m.Fullscreen=v[2]=="1";
                m.Stall=v[3].Length<=13?v[3]:"";m.Awning=Math.Max(0,Math.Min(3,int.Parse(v[4])));
            }
        }}catch(IOException){}catch(FormatException){}
        string root=Path.GetDirectoryName(pref);
        m.InitSaves(Path.Combine(root,"Saves"));
        string settings=Path.Combine(root,"settings.txt");
        try{
            if(File.Exists(settings)){
                string[] state=File.ReadAllLines(settings);
                if(state.Length==3){m.Music=state[0]=="1";m.Motion=state[1]=="1";m.Fullscreen=state[2]=="1";}
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        m.Changed=delegate{
            try{
                Directory.CreateDirectory(root);
                File.WriteAllLines(settings,new[]{m.Music?"1":"0",m.Motion?"1":"0",m.Fullscreen?"1":"0"});
            }catch(IOException){}catch(UnauthorizedAccessException){}
            Apply();
        };
        Shown+=delegate{Apply();};
        float last=0;
        tick.Interval=15; tick.Tick+=delegate{
            m.SaveTick(timer.Elapsed.TotalSeconds);
            float now=(float)timer.Elapsed.TotalSeconds;
            if(ContainsFocus&&m.Current==StartMenu.Page.World){
                int dx=(Held(Keys.D)||Held(Keys.Right)?1:0)-(Held(Keys.A)||Held(Keys.Left)?1:0);
                int dy=(Held(Keys.S)||Held(Keys.Down)?1:0)-(Held(Keys.W)||Held(Keys.Up)?1:0);
                m.Pan(dx,dy,now-last);
            }
            last=now;
            if(m.Exit)Close();else if(WindowState!=FormWindowState.Minimized)Invalidate();
        };
        tick.Start();
        FormClosed+=delegate{tick.Stop();m.FlushSave();music.Stop();};
    }
    void Apply(){
        if(m.Fullscreen!=full){
            full=m.Fullscreen;
            if(full){
                WindowState=FormWindowState.Normal;
                normal=Bounds;FormBorderStyle=FormBorderStyle.None;Bounds=Screen.FromControl(this).Bounds;
            }else{FormBorderStyle=FormBorderStyle.Sizable;Bounds=normal;}
        }
        if(m.Music==playing)return;
        playing=m.Music;if(playing)music.PlayLooping();else music.Stop();
    }
    static Rectangle View(int w,int h){
        int x=Math.Min(w,h*16/9),y=Math.Min(h,w*9/16);
        return new Rectangle((w-x)/2,(h-y)/2,x,y);
    }
    // GDI+ is used only for screenshots, recordings and reference tests.
    void Draw(Graphics g,Rectangle r,float t){
        g.Clear(Color.Black);if(r.Width==0||r.Height==0)return;
        m.Render(t,true);
        var data=layer.LockBits(new Rectangle(0,0,640,360),ImageLockMode.WriteOnly,layer.PixelFormat);
        var pin=GCHandle.Alloc(m.Pixels,GCHandleType.Pinned);
        try{Copy(data.Scan0,pin.AddrOfPinnedObject(),(UIntPtr)(640*360*4));}
        finally{pin.Free();layer.UnlockBits(data);}
        g.PixelOffsetMode=PixelOffsetMode.Half;g.InterpolationMode=InterpolationMode.Bilinear;
        if(m.Current!=StartMenu.Page.World)g.DrawImage(scene,r,0,0,scene.Width,scene.Height,GraphicsUnit.Pixel);
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        if(m.ShowCartArt){
            const int s=StartMenu.CartArtSize;
            if(detail==null)detail=new Bitmap(s,s,PixelFormat.Format32bppArgb);
            if(detailRevision!=m.CartRevision){
                var bits=detail.LockBits(new Rectangle(0,0,s,s),ImageLockMode.WriteOnly,detail.PixelFormat);
                var handle=GCHandle.Alloc(m.CartArt,GCHandleType.Pinned);
                try{Copy(bits.Scan0,handle.AddrOfPinnedObject(),(UIntPtr)(s*s*4));}
                finally{handle.Free();detail.UnlockBits(bits);}
                detailRevision=m.CartRevision;
            }
            var area=new RectangleF(r.X+m.CartX*r.Width/640f,r.Y+m.CartY*r.Height/360f,
                StartMenu.CartSpan*r.Width/640f,StartMenu.CartSpan*r.Height/360f);
            g.DrawImage(detail,area,new RectangleF(0,0,s,s),GraphicsUnit.Pixel);
        }
        g.DrawImage(layer,r,0,0,640,360,GraphicsUnit.Pixel);
    }
    [DllImport("kernel32.dll", EntryPoint="RtlMoveMemory")]
    static extern void Copy(IntPtr dest,IntPtr source,UIntPtr bytes);
    protected override void OnPaint(PaintEventArgs e){
        var size=ClientSize;
        if(size.Width<2||size.Height<2||WindowState==FormWindowState.Minimized)return;
        if(display==null)display=new PreviewDisplay(Handle,scene);
        m.Render((float)timer.Elapsed.TotalSeconds,display.Accelerated);
        display.Present(m,size,View(size.Width,size.Height));
    }
    protected override void OnHandleDestroyed(EventArgs e){
        if(display!=null){display.Dispose();display=null;}
        base.OnHandleDestroyed(e);
    }
    protected override void Dispose(bool disposing){
        if(disposing){tick.Dispose();music.Dispose();layer.Dispose();scene.Dispose();if(detail!=null)detail.Dispose();}
        base.Dispose(disposing);
    }
    static int CanvasCoordinate(int p,int origin,int span,int logical){
        return p<origin?-1:((p-origin)*2+1)*logical/(span*2);
    }
    void MouseInput(MouseEventArgs e,bool clicked){
        var r=View(ClientSize.Width,ClientSize.Height);
        if(r.Width<1||r.Height<1)return;
        int x=CanvasCoordinate(e.X,r.X,r.Width,640),y=CanvasCoordinate(e.Y,r.Y,r.Height,360);
        if(m.Current==StartMenu.Page.World)m.WorldPointer(x,y,clicked,(MouseButtons&MouseButtons.Left)!=0,e.Delta);
        else if(r.Contains(e.Location))m.Pointer(x,y,clicked);
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(m.Current==StartMenu.Page.World&&e.Button==MouseButtons.Left)MouseInput(e,false);
    }
    protected override void OnMouseWheel(MouseEventArgs e){if(m.Current==StartMenu.Page.World)MouseInput(e,false);}
    protected override void OnMouseMove(MouseEventArgs e){MouseInput(e,false);}
    protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left)MouseInput(e,true);}
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(m.Current==StartMenu.Page.World){
            switch(key){
                case Keys.Home:case Keys.F:m.Recenter();return true;
                case Keys.E:m.EditCart();return true;
                case Keys.C:m.DesignOwner();return true;
                case Keys.Space:m.TogglePause();return true;
                case Keys.H:m.HideInterface();return true;
                case Keys.Add:case Keys.Oemplus:case Keys.Shift|Keys.Oemplus:m.Zoom(1);return true;
                case Keys.Subtract:case Keys.OemMinus:m.Zoom(-1);return true;
            }
        }
        switch(key){
            case Keys.Up:m.Press(StartMenu.Key.Up);break;
            case Keys.Down:case Keys.Tab:m.Press(StartMenu.Key.Down);break;
            case Keys.Left:m.Press(StartMenu.Key.Left);break;
            case Keys.Right:m.Press(StartMenu.Key.Right);break;
            case Keys.Enter:m.Press(StartMenu.Key.Accept);break;
            case Keys.Escape:m.Press(StartMenu.Key.Back);break;
            case Keys.Delete:case Keys.Back:m.Press(StartMenu.Key.Delete);break;
            default:return base.ProcessCmdKey(ref msg,key);
        }return true;
    }
    protected override void OnKeyPress(KeyPressEventArgs e){m.Type(e.KeyChar);}
    void Shot(string file){
        using(Bitmap b=new Bitmap(1280,720)){
            using(var g=Graphics.FromImage(b))Draw(g,View(1280,720),1.5f);
            b.Save(file+".png",ImageFormat.Png);
        }
    }
    void Tap(int x,int y){m.WorldPointer(x,y,true,true,0);m.WorldPointer(x,y,false,false,0);}
    void Open(){
        m.Press(StartMenu.Key.Accept);
        if(m.Current==StartMenu.Page.Files)m.Press(StartMenu.Key.Accept);
        if(m.Current==StartMenu.Page.Cart){m.Press(StartMenu.Key.Down);m.Press(StartMenu.Key.Down);m.Press(StartMenu.Key.Accept);}
        if(m.Current==StartMenu.Page.Character)m.Pointer(480,310,true);
        if(m.Current!=StartMenu.Page.World)throw new Exception("Street did not open");
    }
    void OpenEstablished(){
        Open();Tap(495,21);
        m.shop=new FoodCart(); // Fixture for an existing, fully equipped cart.
    }
    void CaptureStreet(bool trade,bool tutorial,bool cooking){
        if(trade||cooking)OpenEstablished();else Open();
        if(!tutorial){m.Awning=cooking?1:3;if(!trade&&!cooking){Tap(495,21);m.DesignOwner();}}
        int frames=cooking?405:tutorial?630:trade?1560:384;
        string duration=(frames/30.0).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture);
        string fade=(frames/30.0-1.6).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture);
        string name=cooking?"Cooking":tutorial?"Tutorial":trade?"First_Sale":"Character_Studio";
        var settings=new ProcessStartInfo("ffmpeg","-y -loglevel error -f rawvideo -pixel_format bgra -video_size 1280x720 -framerate 30 -i pipe:0 -stream_loop -1 -i Assets/Resources/LastTrain.wav -frames:v "+frames+" -t "+duration+" -c:v libx264 -pix_fmt yuv420p -crf 16 -preset veryfast -c:a aac -af afade=t=out:st="+fade+":d=1.6 -movflags +faststart Preview/"+name+".mp4");
        settings.UseShellExecute=false;settings.CreateNoWindow=true;settings.RedirectStandardInput=true;
        using(var child=Process.Start(settings))
        using(var b=new Bitmap(1280,720,PixelFormat.Format32bppArgb)){
            var r=View(1280,720);
            byte[] bytes=new byte[1280*720*4];
            using(var pipe=child.StandardInput.BaseStream){
                for(int i=0;i<frames;i++){
                    var shot=r;
                    if(cooking)shot=CookingFrame(i,frames);
                    else if(tutorial)TutorialFrame(i);
                    else if(trade)TradeFrame(i);
                    else{
                    if(i==20||i==90||i==130||i==180)m.Pointer(569,186,true);
                    if(i==24)m.Pointer(456,209,true);
                    if(i==39||i==63)m.Pointer(334,232,true);
                    if(i==68||i==104||i==195)m.Pointer(569,278,true);
                    if(i==92)m.Pointer(478,209,true);
                    if(i==133)m.Pointer(390,209,true);
                    if(i==157)m.Pointer(365,278,true);
                    if(i==182)m.Pointer(522,209,true);
                    if(i==202)m.Pointer(569,278,true);
                    if(i==244)m.Pointer(456,209,true);
                    if(i==270)m.Pointer(480,310,true);
                    if(i==282||i==295||i==308)m.Zoom(1,272,202);
                    }
                    using(var g=Graphics.FromImage(b)) Draw(g,shot,i/30f);
                    var data=b.LockBits(r,ImageLockMode.ReadOnly,b.PixelFormat);
                    Marshal.Copy(data.Scan0,bytes,0,bytes.Length);b.UnlockBits(data);
                    pipe.Write(bytes,0,bytes.Length);
                }
            }
            child.WaitForExit(); if(child.ExitCode!=0) throw new Exception("Capture failed");
        }
    }
    void TutorialFrame(int i){
        m.SaveTick(i/30.0);
        switch(i){
            case 87:Tap(245,331);break;
            case 177:Tap(509,125);break;
            case 278:Tap(555,100);break;
            case 367:Tap(493,285);break;
            case 462:Tap(493,285);break;
            case 561:Tap(480,288);ExpectLesson(StartMenu.Lesson.Completed);break;
        }
    }
    void TradeFrame(int i){
        m.SaveTick(i/30.0);
        switch(i){
            case 41:Tap(245,335);break;
            case 49:m.WorldPointer(509,286,false,false,0);break;
            case 95:Tap(515,285);break;
            case 162:Tap(356,333);break;
            case 184:Tap(461,334);break;
            case 206:Tap(406,105);break;
            case 229:Tap(292,105);break;
            case 249:Tap(487,288);break;
            case 264:Tap(595,97);break;
            case 279:Tap(595,144);break;
            case 293:Tap(595,184);break;
            case 332:Tap(489,287);break;
            case 462:case 561:Tap(482,288);break;
            case 583:Tap(461,68);break;
            case 595:Tap(553,68);break;
            case 605:case 620:Tap(542,18);break;
            case 682:Tap(78,118);break;
            case 845:Tap(458,275);break;
            case 1042:Tap(78,118);break;
            case 1177:Tap(m.shop.Positive?431:191,275);break;
            case 1404:Require(m.shop.GroupSold>0,"Recorded pickup");Tap(338,295);break;
            case 1446:Tap(391,204);break;
        }
        if(i>1446&&i%6==0)m.WorldPointer(-1,-1,false,false,0);
    }
    void StyleSheet(){
        var s=new StartMenu();
        using(var stream=typeof(StreetPreview).Assembly.GetManifestResourceStream("FirstBlock.bytes"))
        using(var r=new BinaryReader(stream))s.LoadBlock(r.ReadBytes((int)stream.Length));
        var field=typeof(StartMenu).GetField("carts",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        var carts=(uint[][])field.GetValue(s);
        var baseArt=(uint[][])typeof(StartMenu).GetField("cleanCarts",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(s);
        for(int j=0;j<4;j++)for(int k=0;k<carts[j].Length;k++)
            if(carts[j][k]!=baseArt[j][k])throw new Exception("Original cart changed");
        s.LoadOwner("1100003100|MIN");
        if(s.OwnerData()!="2100007500|MIN")throw new Exception("Legacy default");
        s.LoadOwner("1100003300|JIN");
        if(s.OwnerData()!="3100003300|JIN")throw new Exception("Legacy custom");
        s.Press(StartMenu.Key.Accept);s.Press(StartMenu.Key.Accept);
        using(var b=new Bitmap(8*144,3*188))
        using(var g=Graphics.FromImage(b)){
            for(int j=0;j<3;j++)for(int k=0;k<8;k++){
                s.LoadOwner("2"+k+k+((k+j*3)%8)+((k+j)%4)+((k+j)%5)+((k+j)%8)+((k+2)%8)+((k+j)%7)+(j==0?0:1+(j+k)%4)+"|TEST");
                if(s.OwnerName!="TEST")throw new Exception("Option index");
                s.DesignOwner();s.Render(0);s.Press(StartMenu.Key.Back);
                for(int y=0;y<188;y++)for(int x=0;x<144;x++)b.SetPixel(k*144+x,j*188+y,Color.FromArgb((int)s.Pixels[(y+65)*640+x+87]));
            }
            b.Save("Styles.png",ImageFormat.Png);
            s.DesignOwner();s.Pointer(423,34,true);s.Pointer(468,314,true);
            s.WorldPointer(495,21,true,true,0);s.WorldPointer(495,21,false,false,0);
            if(s.OwnerData()!="2100007500|TEST")throw new Exception("Restore original");
            for(int j=0;j<4;j++)for(int k=0;k<carts[j].Length;k++)
                if(carts[j][k]!=baseArt[j][k])throw new Exception("Original restoration");
        }
        HairCheck(s,carts);
        WardrobeCheck(s,carts,baseArt);
    }
    static void WardrobeCheck(StartMenu s,uint[][] carts,uint[][] clean){
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var cook=(ClassicOwner)typeof(StartMenu).GetField("illustration",flags).GetValue(s);
        var artwork=(uint[])typeof(ClassicOwner).GetField("original",flags).GetValue(cook);
        var master=(uint[])artwork.Clone();
        var layer=(uint[])typeof(ClassicOwner).GetField("art",flags).GetValue(cook);
        s.Awning=3;
        // Compare both the editor and the actual purple cart, with the same
        // hair throughout so the fit of every hat can be checked side by side.
        using(var sheet=new Bitmap(5*188,188+188+188)){
            for(int k=0;k<5;k++){
                int hat="01243"[k]-'0';
                string data="21000"+k+"73406"[k]+"50"+hat+"|MIN";
                s.LoadOwner(data);
                Require(s.OwnerData()==data,"Outfit code");
                var street=(uint[])carts[3].Clone();
                s.DesignOwner();
                for(int row=0;row<2;row++){
                    if(row==1)s.Pointer(331,232,true);
                    for(int y=0;y<188;y++)for(int x=0;x<188;x++){
                        sheet.SetPixel(k*188+x,y+row*188,Color.FromArgb((int)cook.Portrait[y*188+x]));
                        if(row==0)sheet.SetPixel(k*188+x,y+376,Color.FromArgb((int)street[(y/2+7)*116+x/2+11]));
                    }
                }
                s.Pointer(480,310,true);
                string toggled=data.Substring(0,7)+"D"+data.Substring(8);
                Require(s.OwnerData()==toggled,"Apron override");
                var dressed=(uint[])carts[3].Clone();
                Require(!Same(street,dressed),"Toggle changes street");
                s.LoadOwner(data);s.LoadOwner(toggled);
                Require(Same(dressed,carts[3]),"Apron override reload");
                s.DesignOwner();s.Pointer(337,232,true);s.Press(StartMenu.Key.Back);
                Require(s.OwnerData()==toggled,"Cancel apron change");
                s.DesignOwner();s.Pointer(337,232,true);s.Press(StartMenu.Key.Accept);
                s.Pointer(480,310,true);
                Require(s.OwnerData()==toggled,"Keyboard apron");
                s.LoadOwner(k==0?toggled:data);
                var expected=(uint[])cook.Portrait.Clone();
                // Poison the button placket, straps and bib in the baked sprite.
                for(int y=322;y<361;y++)for(int x=311;x<356;x++)
                    artwork[(y-120)*320+x-166]=0xffff00ff;
                s.LoadOwner(k==0?toggled:data);
                Require(Same(expected,cook.Portrait),"Baked apron or collar leaked "+k);
                Array.Copy(master,artwork,master.Length);
            }
            sheet.Save("Wardrobe.png",ImageFormat.Png);
        }
        for(int style=2;style<=3;style++)for(int hat=0;hat<5;hat++)foreach(char id in "0123456789ABCDEF"){
            s.LoadOwner(style+"1"+id+"003350"+hat+"|MIN");
            for(int color=0;color<4;color++)for(int x=46;x<=77;x++)for(int y=28;y<40;y++){
                if(cook.UnderTrim(x,y))Require(carts[color][y*116+x]==clean[color][y*116+x],"Cart trim changed");
            }
            if(style==2)for(int x=285;x<=385;x++)for(int y=162;y<=(x<307?200:x<355?188:178);y++){
                int p=(y-120)*320+x-166;
                Require(layer[p]==master[p],"Portrait canopy overlap");
            }
        }
        s.LoadOwner("2100007500|MIN");
        s.DesignOwner();s.Pointer(569,186,true);s.Pointer(390,232,true);s.Pointer(480,310,true);
        Require(s.OwnerData()=="2100017800|MIN","Swatch enables apron");
        s.DesignOwner();s.Pointer(569,186,true);s.Pointer(480,310,true);
        Require(s.OwnerData()=="2100027000|MIN","New outfit removes apron");
    }
    static void HairCheck(StartMenu s,uint[][] carts){
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var cook=(ClassicOwner)typeof(StartMenu).GetField("illustration",flags).GetValue(s);
        var artwork=(uint[])typeof(ClassicOwner).GetField("original",flags).GetValue(cook);
        var mask=(byte[])typeof(ClassicOwner).GetField("hairMask",flags).GetValue(cook);
        var master=(uint[])artwork.Clone();
        const string ids="0123456789ABCDEF",order="089ABCDEF1234567";
        uint[][] preview=new uint[16][],street=new uint[16][],badge=new uint[16][];
        using(var sheet=new Bitmap(4*188,4*188))
        using(var salon=new Bitmap(4*188,2*209)){
            // Exercise the actual editor arrows, including the wrap back to Original.
            s.DesignOwner();s.Pointer(425,35,true);
            for(int i=0;i<=16;i++){
                if(i>0)s.Pointer(569,117,true);
                s.Render(1);
                if(i==16){
                    for(int j=0;j<cook.Portrait.Length;j++)Require(preview[0][j]==cook.Portrait[j],"Wrap to original");
                    break;
                }
                int cut=ids.IndexOf(order[i]);
                preview[cut]=(uint[])cook.Portrait.Clone();
                for(int y=0;y<188;y++)for(int x=0;x<188;x++){
                    Color pixel=Color.FromArgb((int)s.Pixels[(y+67)*640+x+65]);
                    sheet.SetPixel(cut%4*188+x,cut/4*188+y,pixel);
                }
                if(cut>=8){
                    int dye="01420103"[cut-8]-'0';
                    s.Pointer(390+22*dye,140,true);s.Render(1);
                    for(int y=0;y<209;y++)for(int x=0;x<188;x++){
                        int pos=y<188?(y+67)*640+x+65:(y-188+107)*640+x+374;
                        salon.SetPixel(cut%4*188+x,(cut-8)/4*209+y,Color.FromArgb((int)s.Pixels[pos]));
                    }
                    s.Pointer(390,140,true);
                }
            }
            sheet.Save("Hair_Styles.png",ImageFormat.Png);
            using(var fringe=sheet.Clone(new Rectangle(188,0,188,188),PixelFormat.Format32bppArgb))
                fringe.Save("Fringe.png",ImageFormat.Png);
            salon.Save("Seoul_Cuts.png",ImageFormat.Png);
            s.Press(StartMenu.Key.Back);
        }
        for(int i=0;i<16;i++){
            string look="21"+ids[i]+"0007500|TEST";
            s.LoadOwner(look);
            Require(s.OwnerData()==look,"Hair save code "+i);
            street[i]=(uint[])carts[0].Clone();badge[i]=(uint[])cook.Badge.Clone();
            for(int j=0;j<i;j++){
                Require(!Same(street[i],street[j])&&!Same(badge[i],badge[j]),"Duplicate street or badge hair");
            }
            if(i==0)continue;
            // A contrasting sentinel in the source hair must have no effect on
            // the composited sprite, even with the lightest dye selected.
            var light="21"+ids[i]+"4007500|TEST";
            s.LoadOwner(light);
            var expected=(uint[])cook.Portrait.Clone();
            for(int k=0;k<mask.Length;k++)if(mask[k]!=0)artwork[k]=0xffff00ff;
            s.LoadOwner(light);
            Require(Same(expected,cook.Portrait),"Source hair leaked into style "+i);
            Array.Copy(master,artwork,master.Length);
        }
        for(int i=15;i>=0;i--){
            s.LoadOwner("21"+ids[i]+"0007500|TEST");
            Require(Same(preview[i],cook.Portrait)&&Same(street[i],carts[0])&&Same(badge[i],cook.Badge),"Style depends on previous choice");
        }
        var composite=(uint[])typeof(ClassicOwner).GetField("art",flags).GetValue(cook);
        for(int tone=0;tone<8;tone++){
            s.LoadOwner("2"+tone+"10007500|TEST");
            for(int x=315;x<=321;x++){
                int p=(282-120)*320+x-166;
                Require(composite[p]==composite[p+3*320],"Ear seam at "+x+" skin "+tone+" got "+composite[p].ToString("X8")+" ref "+composite[p+3*320].ToString("X8")+" mask "+mask[p]+" "+s.OwnerData());
            }
        }
        using(var pixelSheet=new Bitmap(4*188,2*188)){
            for(int i=8;i<16;i++){
                string key="31"+ids[i]+"0007500|TEST";s.LoadOwner(key);
                Require(s.OwnerData()==key,"Pixel code");
                s.DesignOwner();s.Render(0);s.Press(StartMenu.Key.Back);
                for(int y=0;y<188;y++)for(int x=0;x<188;x++)
                    pixelSheet.SetPixel(i%4*188+x,(i-8)/4*188+y,Color.FromArgb((int)s.Pixels[(y+67)*640+x+65]));
            }
            pixelSheet.Save("Pixel_Cuts.png",ImageFormat.Png);
        }
    }
    static bool Same(uint[] a,uint[] b){
        for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
        return true;
    }
    void Check(){
        StyleSheet();
        CheckSaves();CheckTrade();CheckTutorial();CheckCooking();CheckGroups();CheckEquipment();
        music.Load();
        Shot("Little_Neon_Street");m.Pointer(90,184,true);m.Pointer(120,103,true);Shot("Cart");m.Type('H');m.Type('I');
        m.Press(StartMenu.Key.Down);m.Press(StartMenu.Key.Right);m.Press(StartMenu.Key.Down);m.Press(StartMenu.Key.Accept);
        if(m.Current!=StartMenu.Page.Character)throw new Exception("Character creation");
        m.Press(StartMenu.Key.Back);
        if(m.Stall.Length!=0||m.Current!=StartMenu.Page.Cart)throw new Exception("Early save");
        m.Press(StartMenu.Key.Accept);
        Shot("Original_Owner");
        foreach(char c in "JIN")m.Type(c);
        m.Pointer(570,117,true);
        m.Pointer(570,186,true);
        m.Pointer(570,254,true);
        Shot("Character_Editor");
        m.Pointer(483,311,true);
        Tap(495,21);
        if(m.Stall!="HI"||m.Awning!=1||m.OwnerName!="JIN")throw new Exception("Cart save");
        string original=m.OwnerData();
        var restored=new StartMenu();restored.LoadOwner(original);
        if(restored.OwnerData()!=original)throw new Exception("Owner load");
        restored.LoadOwner("1999999999|BAD");
        if(restored.OwnerData()!=original)throw new Exception("Corrupt owner");
        Tap(192,29);
        if(m.Current!=StartMenu.Page.Character)throw new Exception("Edit owner");
        m.Pointer(119,310,true);m.Press(StartMenu.Key.Back);
        if(m.OwnerData()!=original)throw new Exception("Cancel");
        m.DesignOwner();m.Pointer(115,310,true);m.Pointer(217,310,true);m.Pointer(450,310,true);
        if(m.OwnerData()!=original)throw new Exception("Reset");
        m.DesignOwner();m.Pointer(387,70,true);m.Press(StartMenu.Key.Delete);
        m.Pointer(451,310,true);if(m.Current!=StartMenu.Page.Character)throw new Exception("Empty name");
        m.Pointer(392,70,true);foreach(char c in "JIN")m.Type(c);
        m.Press(StartMenu.Key.Down);m.Press(StartMenu.Key.Right);
        m.Pointer(435,310,true);
        if(m.OwnerData()==original||m.OwnerName!="JIN")throw new Exception("Save edit");
        if(m.Current!=StartMenu.Page.World)throw new Exception("Street");
        Shot("Jade");
        m.EditCart();foreach(char c in "MOON BITES")m.Type(c);
        m.Press(StartMenu.Key.Down);m.Press(StartMenu.Key.Left);m.Press(StartMenu.Key.Down);m.Press(StartMenu.Key.Accept);
        Shot("First_Street");
        Tap(270,223);if(m.Place!=0)throw new Exception("Cart hit");
        Tap(437,310);if(m.Current!=StartMenu.Page.Cart)throw new Exception("Edit");
        m.Press(StartMenu.Key.Back);
        Tap(119,128);Tap(320,93);Tap(514,74);Tap(520,329);
        Shot("Visit");
        if(m.Seen!=15)throw new Exception("Visits "+m.Seen);
        m.Press(StartMenu.Key.Back);
        Tap(616,270);if(m.ZoomLevel!=2)throw new Exception("Zoom");
        m.WorldPointer(333,142,true,true,0);m.WorldPointer(165,150,false,false,0);
        if(m.Place>=0)throw new Exception("Drag");
        Shot("Zoom");
        for(int z=0;z<5;z++){
            m.Recenter();m.Zoom(-1);for(int j=0;j<z;j++)m.Zoom(1);
            for(int dx=-1;dx<=1;dx+=2)for(int dy=-1;dy<=1;dy+=2){
                for(int j=0;j<80;j++)m.Pan(dx,dy,.1f);
                m.Render(2f); if(z==0) Shot("Wide"+dx+"-"+dy);
            }
        }
        m.Recenter();m.WorldPointer(0,0,false,false,0);m.TogglePause();m.Render(4);
        uint[] still=(uint[])m.Pixels.Clone();m.Render(5);
        for(int i=0;i<still.Length;i++)if(still[i]!=m.Pixels[i])throw new Exception("Pause");
        m.TogglePause();m.HideInterface();m.Render(5.1f);m.HideInterface();
        m.Zoom(-1);var watch=Stopwatch.StartNew();
        for(int j=0;j<600;j++){if(j!=0&&j%120==0)m.Zoom(1);m.Render(6+j/60f);}
        watch.Stop();File.WriteAllText("render-test.txt","600 frames across zoom levels, CPU pixel renderer only, ms = "+watch.ElapsedMilliseconds);
        m.Recenter();m.Press(StartMenu.Key.Back);Open();
        if(m.Stall!="MOON BITES"||m.Awning!=0)throw new Exception("Continue");
        m.Press(StartMenu.Key.Back);
        m.Pointer(110,225,true);Shot("Settings");m.Press(StartMenu.Key.Accept);if(m.Music)throw new Exception("Settings");
        m.Press(StartMenu.Key.Back);m.Pointer(115,256,true);Shot("Credits");m.Press(StartMenu.Key.Back);
        m.Pointer(80,295,true);Shot("Quit");m.Press(StartMenu.Key.Down);m.Press(StartMenu.Key.Accept);
        if(!m.Exit)throw new Exception("Quit");
    }
}
