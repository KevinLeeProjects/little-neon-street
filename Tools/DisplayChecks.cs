using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using LittleNeonStreet;

partial class StreetPreview {
    static void CheckViewport(Size size,Rectangle r){
        Require(r.Left>=0&&r.Top>=0&&r.Right<=size.Width&&r.Bottom<=size.Height,"Viewport bounds");
        Require(Math.Abs(r.Left*2+r.Width-size.Width)<=1&&Math.Abs(r.Top*2+r.Height-size.Height)<=1,"Centered");
        Require(Math.Abs(r.Width*9-r.Height*16)<16,"Aspect ratio");
        Require(CanvasCoordinate(r.Left-1,r.Left,r.Width,640)<0&&CanvasCoordinate(r.Bottom,r.Top,r.Height,360)>=360,"Bars outside canvas");
        for(int x=0;x<640;x++)Require(CanvasCoordinate(r.X+(2*x+1)*r.Width/1280,r.X,r.Width,640)==x,"Click X");
        for(int y=0;y<360;y++)Require(CanvasCoordinate(r.Y+(2*y+1)*r.Height/720,r.Y,r.Height,360)==y,"Click Y");
    }

    // Keep the form hidden. Verify accelerated output by reading the back
    // buffer before swap. Exercise software scaling against an actual bitmap.
    void CheckDisplay(){
        const string log="display-test.txt";
        File.WriteAllText(log,"Hidden display checks. Mean ms incl. game rendering. No monitor timing.\r\n");
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        StartPosition=FormStartPosition.Manual;
        var monitor=Screen.PrimaryScreen.Bounds;
        Location=monitor.Location;
        File.AppendAllText(log,"Test monitor "+monitor.Size+"\r\n");
        ClientSize=new Size(1280,720);
        using(var driver=new PreviewDisplay(Handle,scene)){
            File.AppendAllText(log,"Renderer: "+driver.Renderer+"\r\n");
            bool hardware=driver.Accelerated;
            foreach(string view in new[]{"Home","World","Counter"}){
                bool menu=view=="Home",counter=view=="Counter";
                if(view=="World"){OpenEstablished();}
                if(counter){m.Awning=1;Tap(150,335);}
                foreach(var size in new[]{new Size(1280,720),new Size(1920,1080),new Size(2560,1440),
                        new Size(1921,1200),new Size(2560,1080),new Size(3840,2160),monitor.Size}){
                    // A hidden window larger than the monitor may have a clipped
                    // drawable. Still test the full-size in-memory DIB in that case.
                    bool fits=size.Width<=monitor.Width&&size.Height<=monitor.Height;
                    if(fits)ClientSize=size;
                    var r=View(size.Width,size.Height);CheckViewport(size,r);
                    m.Render(1.5f);
                    if(!menu)foreach(uint pixel in m.Pixels)Require((pixel>>24)==255,"Street transparency");
                    string desc=view+" "+size.Width+"x"+size.Height;
                    const int samples=30;
                    var watch=new Stopwatch();
                    if(hardware&&fits&&ClientSize==size){
                        m.Render(1.5f,true);
                        Require(m.ShowCartArt==counter,"Counter detail selection");
                        int revision=m.CartRevision;
                        driver.Present(m,size,r);
                        Application.DoEvents();
                        driver.Present(m,size,r,true);
                        PreviewDisplay.glFinish();
                        watch.Start();
                        for(int j=0;j<samples;j++){
                            m.Render(2+j/60f,true);
                            driver.Present(m,size,r);
                        }
                        PreviewDisplay.glFinish();
                        watch.Stop();
                        Require(driver.Accelerated,"Device lost");
                        Require(revision==m.CartRevision,"Rebuilt cart during service");
                        desc+=" GPU submit + swap "+(watch.Elapsed.TotalMilliseconds/samples).ToString("F2");
                    }else desc+=" GPU not tested";
                    m.Render(1.5f);
                    using(var target=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppRgb)){
                        using(var g=Graphics.FromImage(target)){
                            g.Clear(Color.Fuchsia);
                            var dc=g.GetHdc();
                            try{
                                driver.Software(dc,m.Pixels,menu,size,r);
                                watch.Restart();
                                for(int j=0;j<samples;j++){
                                    m.Render(2+j/60f);
                                    driver.Software(dc,m.Pixels,menu,size,r);
                                }
                                watch.Stop();
                            }finally{g.ReleaseHdc(dc);}
                        }
                        for(int y=2;y<360;y+=21)for(int x=3;x<640;x+=25){
                            uint c=m.Pixels[y*640+x];
                            if((c>>24)!=255)continue;
                            int u=r.X+(2*x+1)*r.Width/1280,v=r.Y+(2*y+1)*r.Height/720;
                            Require((((uint)target.GetPixel(u,v).ToArgb()^c)&0xffffff)==0,"Software pixels "+desc);
                        }
                        if(r.Top>0||r.Left>0)Require(target.GetPixel(0,0).ToArgb()==Color.Black.ToArgb(),"Letterbox");
                        if(size.Width==1921)target.Save("Display"+view+".png",ImageFormat.Png);
                    }
                    File.AppendAllText(log,desc+" software "+(watch.Elapsed.TotalMilliseconds/samples).ToString("F2")+"\r\n");
                }
            }
            if(hardware){
                var size=ClientSize;
                var r=View(size.Width,size.Height);
                m.SaveTick(3);
                Require(m.shop.BuyEmpty()&&m.shop.Cook(0,1),"Start animated counter test");
                int baseline=m.CartBaseRevision;
                var timer=Stopwatch.StartNew();
                for(int i=0;i<60;i++){
                    m.SaveTick(3+i/30.0);m.Render(3+i/30f,true);
                    driver.Present(m,size,r,i==10||i==32||i==59);
                }
                PreviewDisplay.glFinish();
                timer.Stop();
                Require(m.CartBaseRevision==baseline&&m.CartRevision>baseline+40,"Partial cart updates");
                Require(driver.Accelerated&&m.shop.Ready[0]==1,"Animated presentation");
                File.AppendAllText(log,"Cooking "+size+" GPU incl. 3 readbacks "+(timer.Elapsed.TotalMilliseconds/60).ToString("F2")+" ms/frame\r\n");
            }
        }
        FormBorderStyle=FormBorderStyle.Sizable;
        ClientSize=new Size(960,540);
        var initial=Bounds;
        m.Music=false;
        for(int i=0;i<6;i++){
            m.Fullscreen=!m.Fullscreen;
            Apply();
            Application.DoEvents();
            Require(Bounds==(m.Fullscreen?monitor:initial),"Fullscreen restore");
            using(var g=CreateGraphics())
            using(var paint=new PaintEventArgs(g,ClientRectangle))OnPaint(paint);
            display.Present(m,ClientSize,View(ClientSize.Width,ClientSize.Height),true);
        }
        File.AppendAllText(log,"Six fullscreen changes passed. Display checks passed.\r\n");
    }
}
