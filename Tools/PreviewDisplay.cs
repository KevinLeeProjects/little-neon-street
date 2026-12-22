using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using LittleNeonStreet;

// The live preview sends only the 640x360 pixel layer to the driver. The
// title art stays in its own texture at its original resolution.
sealed class PreviewDisplay : IDisposable {
    const int W=StartMenu.W,H=StartMenu.H;
    const uint Texture=0x0DE1, Blend=0x0BE2, BGRA=0x80E1, ByteType=0x1401;
    const int Linear=0x2601,Nearest=0x2600;
    IntPtr hwnd,dc,context;
    readonly Bitmap backdrop;
    uint[] background,composite;
    public bool Accelerated {get{return context!=IntPtr.Zero;}}
    public string Renderer {get;private set;}

    public PreviewDisplay(IntPtr window,Bitmap scene){
        hwnd=window;backdrop=scene;
        dc=GetDC(hwnd);
        if(dc==IntPtr.Zero)throw new InvalidOperationException("Window has no drawing surface");
        Renderer="Windows software scaler";
        try{
            if(!Initialize())ReleaseContext();
        }catch(DllNotFoundException){ReleaseContext();}
        catch(EntryPointNotFoundException){ReleaseContext();}
    }

    bool Initialize(){
        // Request double-buffered RGBA, no depth/stencil. Avoid the old Windows
        // generic software ICD, which is slower than the DIB fallback below.
        var format=new PixelFormatDescriptor{Size=40,Version=1,Flags=0x25,ColorBits=24};
        int id=GetPixelFormat(dc);
        if(id==0){
            id=ChoosePixelFormat(dc,ref format);
            if(id==0||DescribePixelFormat(dc,id,40,out format)==0||(format.Flags&0x40)!=0)return false;
            if(!SetPixelFormat(dc,id,ref format))return false;
        }
        context=wglCreateContext(dc);
        if(context==IntPtr.Zero||!wglMakeCurrent(dc,context))return false;
        glEnable(Texture);
        glDisable(0x0BD0); // no dithering
        glBlendFunc(0x0302,0x0303); // straight alpha
        var bits=backdrop.LockBits(new Rectangle(0,0,backdrop.Width,backdrop.Height),
                                  ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try{MakeTexture(1,Linear,bits.Width,bits.Height,bits.Scan0);}
        finally{backdrop.UnlockBits(bits);}
        MakeTexture(2,Nearest,W,H,IntPtr.Zero);
        if(glGetError()!=0)return false;
        Renderer=Marshal.PtrToStringAnsi(glGetString(0x1F01));
        return true;
    }
    static void MakeTexture(uint id,int filter,int width,int height,IntPtr data){
        glBindTexture(Texture,id);
        glTexParameteri(Texture,0x2801,filter);glTexParameteri(Texture,0x2800,filter);
        glTexParameteri(Texture,0x2802,0x812F);glTexParameteri(Texture,0x2803,0x812F);
        glTexImage2D(Texture,0,0x1908,width,height,0,BGRA,ByteType,data);
    }
    int cartRevision=-1;
    readonly uint[] workArea=new uint[CookArt.Width*CookArt.Height];
    void Cart(StartMenu game){
        glBindTexture(Texture,3);
        if(cartRevision!=game.CartRevision){
            if(cartRevision<0)MakeTexture(3,Nearest,StartMenu.CartArtSize,StartMenu.CartArtSize,IntPtr.Zero);
            if(cartRevision<game.CartBaseRevision)
                glTexSubImage2D(Texture,0,0,0,StartMenu.CartArtSize,StartMenu.CartArtSize,BGRA,ByteType,game.CartArt);
            else{
                for(int row=0;row<CookArt.Height;row++)
                    Array.Copy(game.CartArt,(row+CookArt.Y)*StartMenu.CartArtSize+CookArt.X,workArea,row*CookArt.Width,CookArt.Width);
                glTexSubImage2D(Texture,0,CookArt.X,CookArt.Y,CookArt.Width,CookArt.Height,BGRA,ByteType,workArea);
            }
            cartRevision=game.CartRevision;
        }
        float x=game.CartX*2f/W-1,y=1-game.CartY*2f/H;
        Quad(x,y,x+StartMenu.CartSpan*2f/W,y-StartMenu.CartSpan*2f/H);
    }
    static void Quad(float left=-1,float top=1,float right=1,float bottom=-1){
        // Top-down BGRA rows. Keep the default identity projection.
        glBegin(7);
        glTexCoord2f(0,0);glVertex2f(left,top);
        glTexCoord2f(1,0);glVertex2f(right,top);
        glTexCoord2f(1,1);glVertex2f(right,bottom);
        glTexCoord2f(0,1);glVertex2f(left,bottom);
        glEnd();
    }
    public void Present(StartMenu game,Size size,Rectangle rect,bool verify=false){
        bool menu=game.Current!=StartMenu.Page.World;
        uint[] pixels=game.Pixels;
        if(rect.Width<1||rect.Height<1)return;
        if(Accelerated){
            if(wglGetCurrentContext()==context||wglMakeCurrent(dc,context)){
                glViewport(rect.X,size.Height-rect.Bottom,rect.Width,rect.Height);
                if(rect.Size!=size)glClear(0x4000);
                if(menu||game.ShowCartArt){
                    if(menu){glBindTexture(Texture,1);Quad();}
                    else Cart(game);
                    glEnable(Blend);
                }
                glBindTexture(Texture,2);
                glTexSubImage2D(Texture,0,0,0,W,H,BGRA,ByteType,pixels);
                Quad();
                if(menu||game.ShowCartArt)glDisable(Blend);
                if(verify)CheckPixels(pixels,menu,size,rect);
                if(verify&&game.ShowCartArt){
                    CheckCart(game,size,rect);
                    if(size.Width==2560&&size.Height==1440)CaptureCheck(size);
                }
                if(glGetError()==0&&SwapBuffers(dc))return;
            }
            ReleaseContext();
            Renderer="Windows software scaler (device unavailable)";
            if(game.ShowCartArt)game.Render(game.FrameTime);
        }
        Software(dc,pixels,menu,size,rect);
    }
    // Readback is used only in the hidden display test, never during gameplay.
    static void CheckCart(StartMenu game,Size size,Rectangle r){
        var rgb=new uint[1];int n=0;
        for(int y=15;y<160;y+=11)for(int x=14;x<160;x+=13){
            int sx=game.CartX+x,sy=game.CartY+y;
            if(game.Pixels[sy*W+sx]!=0)continue;
            int u=(2*sx+1)*r.Width/(2*W),v=(2*sy+1)*r.Height/(2*H);
            double tx=((u+.5)*W/r.Width-game.CartX)*StartMenu.CartArtSize/StartMenu.CartSpan;
            double ty=((v+.5)*H/r.Height-game.CartY)*StartMenu.CartArtSize/StartMenu.CartSpan;
            if(Math.Abs(tx-Math.Round(tx))<.005||Math.Abs(ty-Math.Round(ty))<.005)continue;
            glReadPixels(r.X+u,size.Height-1-r.Y-v,1,1,BGRA,ByteType,rgb);
            uint expected=game.CartArt[(int)ty*StartMenu.CartArtSize+(int)tx];
            if(((expected^rgb[0])&0xffffff)!=0)throw new Exception("Cart texture mismatch at "+sx+","+sy+" in "+size);
            n++;
        }
        if(n<25)throw new Exception("Missing original cart pixels");
    }
    static void CaptureCheck(Size size){
        using(var img=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppRgb)){
            var data=img.LockBits(new Rectangle(Point.Empty,size),ImageLockMode.WriteOnly,img.PixelFormat);
            try{ReadBuffer(0,0,size.Width,size.Height,BGRA,ByteType,data.Scan0);}
            finally{img.UnlockBits(data);}
            img.RotateFlip(RotateFlipType.RotateNoneFlipY);
            img.Save("CounterGPU.png",ImageFormat.Png);
        }
    }
    [DllImport(GL,EntryPoint="glReadPixels")] static extern void ReadBuffer(int x,int y,int w,int h,uint layout,uint type,IntPtr data);
    static void CheckPixels(uint[] pixels,bool menu,Size size,Rectangle rect){
        var rgb=new uint[1];
        int visibleBackdrop=0;
        for(int y=9;y<H;y+=53)for(int x=7;x<W;x+=59){
            uint expected=pixels[y*W+x];
            int u=rect.X+(2*x+1)*rect.Width/(2*W),v=rect.Y+(2*y+1)*rect.Height/(2*H);
            glReadPixels(u,size.Height-1-v,1,1,BGRA,ByteType,rgb);
            if((expected>>24)!=255){
                if((rgb[0]&0xffffff)!=0)visibleBackdrop++;
                continue;
            }
            if(((rgb[0]^expected)&0xffffff)!=0)throw new Exception("Display mismatch at "+u+","+v+" in "+size+" expected "+expected.ToString("X")+" got "+rgb[0].ToString("X")+" GL error "+glGetError());
        }
        if(menu&&visibleBackdrop==0)throw new Exception("Missing menu backdrop");
        if(rect.X>0||rect.Y>0){
            glReadPixels(0,size.Height-1,1,1,BGRA,ByteType,rgb);
            if((rgb[0]&0xffffff)!=0)throw new Exception("Non-black letterbox");
        }
    }
    // Fallback for remote sessions and old drivers. Composite at a bounded
    // resolution, then use a single opaque stretch directly into the window.
    void PrepareBackdrop(){
        const int width=W*2,height=H*2;
        composite=new uint[width*height];background=new uint[composite.Length];
        using(var scaled=new Bitmap(backdrop,width,height)){
            var data=scaled.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{
                var raw=new int[background.Length];
                Marshal.Copy(data.Scan0,raw,0,raw.Length);
                Buffer.BlockCopy(raw,0,background,0,raw.Length*4);
            }finally{scaled.UnlockBits(data);}
        }
    }
    static uint Over(uint fg,uint bg,uint a){
        uint b=256-a;
        uint rb=((fg&0xff00ff)*a+(bg&0xff00ff)*b)>>8;
        uint g=((fg&0x00ff00)*a+(bg&0x00ff00)*b)>>8;
        return (rb&0xff00ff)|(g&0x00ff00);
    }
    void Compose(uint[] pixels){
        if(background==null)PrepareBackdrop();
        const int stride=W*2;
        for(int y=0;y<H;y++){
            int p=y*stride*2;
            for(int x=0;x<W;x++,p+=2){
                uint c=pixels[y*W+x],a=c>>24;
                if(a==255)composite[p]=composite[p+1]=composite[p+stride]=composite[p+stride+1]=c;
                else if(a==0){
                    composite[p]=background[p];composite[p+1]=background[p+1];
                    composite[p+stride]=background[p+stride];composite[p+stride+1]=background[p+stride+1];
                }else{
                    composite[p]=Over(c,background[p],a);composite[p+1]=Over(c,background[p+1],a);
                    composite[p+stride]=Over(c,background[p+stride],a);
                    composite[p+stride+1]=Over(c,background[p+stride+1],a);
                }
            }
        }
    }
    public void Software(IntPtr target,uint[] pixels,bool menu,Size size,Rectangle r){
        if(menu)Compose(pixels);
        if(r.Width<size.Width){
            PatBlt(target,0,0,r.Left,size.Height,0x42);
            PatBlt(target,r.Right,0,size.Width-r.Right,size.Height,0x42);
        }
        if(r.Height<size.Height){
            PatBlt(target,0,0,size.Width,r.Top,0x42);
            PatBlt(target,0,r.Bottom,size.Width,size.Height-r.Bottom,0x42);
        }
        int w=menu?W*2:W,h=menu?H*2:H;
        var info=new BitmapHeader{Size=40,Width=w,Height=-h,Planes=1,Bits=32};
        SetStretchBltMode(target,3);
        StretchDIBits(target,r.X,r.Y,r.Width,r.Height,0,0,w,h,menu?composite:pixels,ref info,0,0xcc0020);
    }
    void ReleaseContext(){
        if(context==IntPtr.Zero)return;
        if(wglGetCurrentContext()==context)wglMakeCurrent(IntPtr.Zero,IntPtr.Zero);
        wglDeleteContext(context);context=IntPtr.Zero;
    }
    public void Dispose(){
        ReleaseContext();
        if(dc!=IntPtr.Zero){ReleaseDC(hwnd,dc);dc=IntPtr.Zero;}
    }

    [StructLayout(LayoutKind.Sequential,Size=40)]
    struct PixelFormatDescriptor {public ushort Size,Version;public uint Flags;public byte Type,ColorBits;}
    [StructLayout(LayoutKind.Sequential,Size=40)]
    struct BitmapHeader {public int Size,Width,Height;public ushort Planes,Bits;}
    const string GL="opengl32.dll",GDI="gdi32.dll";
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window,IntPtr surface);
    [DllImport(GDI)] static extern int GetPixelFormat(IntPtr dc);
    [DllImport(GDI)] static extern int ChoosePixelFormat(IntPtr dc,ref PixelFormatDescriptor desc);
    [DllImport(GDI)] static extern int DescribePixelFormat(IntPtr dc,int index,int bytes,out PixelFormatDescriptor desc);
    [DllImport(GDI)] static extern bool SetPixelFormat(IntPtr dc,int index,ref PixelFormatDescriptor desc);
    [DllImport(GDI)] static extern bool SwapBuffers(IntPtr dc);
    [DllImport(GDI)] static extern int SetStretchBltMode(IntPtr dc,int mode);
    [DllImport(GDI)] static extern bool PatBlt(IntPtr dc,int x,int y,int w,int h,int op);
    [DllImport(GDI)] static extern int StretchDIBits(IntPtr dc,int x,int y,int w,int h,int sx,int sy,int sw,int sh,[In] uint[] data,ref BitmapHeader info,int usage,int op);
    [DllImport(GL)] static extern IntPtr wglCreateContext(IntPtr dc);
    [DllImport(GL)] static extern bool wglMakeCurrent(IntPtr dc,IntPtr context);
    [DllImport(GL)] static extern IntPtr wglGetCurrentContext();
    [DllImport(GL)] static extern bool wglDeleteContext(IntPtr context);
    [DllImport(GL)] static extern void glViewport(int x,int y,int w,int h);
    [DllImport(GL)] static extern void glClear(uint mask);
    [DllImport(GL)] static extern void glEnable(uint state);
    [DllImport(GL)] static extern void glDisable(uint state);
    [DllImport(GL)] static extern void glBlendFunc(uint src,uint dest);
    [DllImport(GL)] static extern void glTexParameteri(uint target,uint key,int value);
    [DllImport(GL)] static extern void glBindTexture(uint target,uint texture);
    [DllImport(GL)] static extern void glTexImage2D(uint target,int level,int format,int w,int h,int border,uint layout,uint type,IntPtr data);
    [DllImport(GL)] static extern void glTexSubImage2D(uint target,int level,int x,int y,int w,int h,uint layout,uint type,[In] uint[] data);
    [DllImport(GL)] static extern void glBegin(uint mode);
    [DllImport(GL)] static extern void glEnd();
    [DllImport(GL)] static extern void glTexCoord2f(float x,float y);
    [DllImport(GL)] static extern void glVertex2f(float x,float y);
    [DllImport(GL)] static extern uint glGetError();
    [DllImport(GL)] static extern IntPtr glGetString(uint name);
    [DllImport(GL)] static extern void glReadPixels(int x,int y,int w,int h,uint layout,uint type,[Out] uint[] data);
    [DllImport(GL)] public static extern void glFinish();
}
