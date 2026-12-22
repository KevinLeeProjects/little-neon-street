using UnityEngine;
using UnityEngine.InputSystem;

namespace LittleNeonStreet
{
    [DisallowMultipleComponent]
    public sealed class StreetTitle : MonoBehaviour
    {
        StartMenu menu;
        Texture2D street, ui, counter;
        int cartRevision=-1;
        AudioSource music;
        Keyboard keyboard;
        int lastFrame=-1;
        bool appliedFull;
        const string Prefix="title.";

        void Awake()
        {
            useGUILayout=false;
            var cam=gameObject.AddComponent<Camera>();
            // This camera only clears the bars behind the SDR pixel canvas.
            cam.allowHDR=false;cam.allowMSAA=false;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
            cam.orthographic=true;cam.cullingMask=0;
            gameObject.AddComponent<AudioListener>();
            street=Resources.Load<Texture2D>("Dusk");
            ui=new Texture2D(StartMenu.W,StartMenu.H,TextureFormat.BGRA32,false);
            ui.filterMode=FilterMode.Point;ui.wrapMode=TextureWrapMode.Clamp;
            menu=new StartMenu();
            var block=Resources.Load<TextAsset>("FirstBlock");
            menu.LoadBlock(block.bytes);
            menu.LoadOwner(PlayerPrefs.GetString(Prefix+"owner",""));
            Resources.UnloadAsset(block);
            menu.Seen=PlayerPrefs.GetInt(Prefix+"seen",0)&15;
            menu.Stall=PlayerPrefs.GetString(Prefix+"name","");
            menu.Awning=Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"style",0),0,3);
            menu.Motion=PlayerPrefs.GetInt(Prefix+"motion",1)!=0;
            menu.Music=PlayerPrefs.GetInt(Prefix+"music",1)!=0;
            appliedFull=Screen.fullScreen;
            menu.Fullscreen=PlayerPrefs.GetInt(Prefix+"fullscreen",appliedFull?1:0)!=0;
            music=gameObject.AddComponent<AudioSource>();
            music.clip=Resources.Load<AudioClip>("LastTrain");
            music.playOnAwake=false;music.loop=true;music.spatialBlend=0;
            menu.InitSaves(System.IO.Path.Combine(Application.persistentDataPath,"Saves"));
            menu.Changed=SaveSettings;
            Apply();
        }

        void SaveSettings()
        {
            PlayerPrefs.SetInt(Prefix+"motion",menu.Motion?1:0);
            PlayerPrefs.SetInt(Prefix+"music",menu.Music?1:0);
            PlayerPrefs.SetInt(Prefix+"fullscreen",menu.Fullscreen?1:0);
            PlayerPrefs.Save();
            Apply();
        }
        void Apply()
        {
            if(menu.Music&&!music.isPlaying)music.Play();
            if(!menu.Music&&music.isPlaying)music.Stop();
            if(appliedFull!=menu.Fullscreen){
                appliedFull=menu.Fullscreen;
                if(!Application.isEditor)Screen.fullScreen=appliedFull;
            }
        }
        void OnEnable() { AttachKeyboard(Keyboard.current); }
        void OnDisable() { AttachKeyboard(null); }

        void AttachKeyboard(Keyboard current)
        {
            if (keyboard == current) return;
            if (keyboard != null) keyboard.onTextInput -= OnText;
            keyboard = current;
            if (keyboard != null) keyboard.onTextInput += OnText;
        }

        void OnText(char character)
        {
            // Backspace, Enter and Tab are handled as commands, never typed twice.
            if (!char.IsControl(character)) menu.Type(character);
        }

        void OnApplicationPause(bool suspended){if(suspended&&menu!=null)menu.FlushSave();}
        void Update()
        {
            menu.SaveTick(Time.realtimeSinceStartupAsDouble);
            float s=Mathf.Min(Screen.width/(float)StartMenu.W,Screen.height/(float)StartMenu.H);
            if(s<=0)return;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 m = mouse.position.ReadValue();
                int x=Mathf.FloorToInt((m.x-Screen.width*.5f)/s+320);
                int y=Mathf.FloorToInt((Screen.height*.5f-m.y)/s+180);
                if(menu.Current==StartMenu.Page.World)
                    menu.WorldPointer(x,y,mouse.leftButton.wasPressedThisFrame,mouse.leftButton.isPressed,
                        System.Math.Sign(mouse.scroll.ReadValue().y));
                else menu.Pointer(x,y,mouse.leftButton.wasPressedThisFrame);
            }
            AttachKeyboard(Keyboard.current);
            if(keyboard!=null&&menu.Current==StartMenu.Page.World){
                var k=keyboard;
                int dx=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
                int dy=(k.sKey.isPressed||k.downArrowKey.isPressed?1:0)-(k.wKey.isPressed||k.upArrowKey.isPressed?1:0);
                menu.Pan(dx,dy,Time.unscaledDeltaTime);
                if(k.homeKey.wasPressedThisFrame||k.fKey.wasPressedThisFrame)menu.Recenter();
                if(k.equalsKey.wasPressedThisFrame||k.numpadPlusKey.wasPressedThisFrame)menu.Zoom(1);
                if(k.minusKey.wasPressedThisFrame||k.numpadMinusKey.wasPressedThisFrame)menu.Zoom(-1);
                if(k.spaceKey.wasPressedThisFrame)menu.TogglePause();
                if(k.hKey.wasPressedThisFrame)menu.HideInterface();
                if(k.escapeKey.wasPressedThisFrame)menu.Press(StartMenu.Key.Back);
                else if(k.eKey.wasPressedThisFrame)menu.EditCart();
                else if(k.cKey.wasPressedThisFrame)menu.DesignOwner();
                else if(k.enterKey.wasPressedThisFrame)menu.Press(StartMenu.Key.Accept);
            }
            else if (keyboard != null)
            {
                if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame)
                    menu.Press(StartMenu.Key.Down);
                if (keyboard.upArrowKey.wasPressedThisFrame) menu.Press(StartMenu.Key.Up);
                if (keyboard.leftArrowKey.wasPressedThisFrame) menu.Press(StartMenu.Key.Left);
                if (keyboard.rightArrowKey.wasPressedThisFrame) menu.Press(StartMenu.Key.Right);
                if (keyboard.backspaceKey.wasPressedThisFrame || keyboard.deleteKey.wasPressedThisFrame) menu.Press(StartMenu.Key.Delete);
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                    menu.Press(StartMenu.Key.Accept);
                if (keyboard.escapeKey.wasPressedThisFrame) menu.Press(StartMenu.Key.Back);
            }
            if(menu.Exit){
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
            }
        }

        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||menu==null)return;
            float s=Mathf.Min(Screen.width/(float)StartMenu.W,Screen.height/(float)StartMenu.H);
            Rect rect=new Rect((Screen.width-s*640)*.5f,(Screen.height-s*360)*.5f,s*640,s*360);
            if(Time.frameCount!=lastFrame){
                menu.Render(Time.unscaledTime,true);
                ui.SetPixelData(menu.Pixels,0);ui.Apply(false,false);
                lastFrame=Time.frameCount;
            }
            bool overlay=menu.Current!=StartMenu.Page.World;
            if(overlay)GUI.DrawTexture(rect,street,ScaleMode.StretchToFill,false);
            if(menu.ShowCartArt){
                if(counter==null){
                    counter=new Texture2D(StartMenu.CartArtSize,StartMenu.CartArtSize,TextureFormat.BGRA32,false);
                    counter.filterMode=FilterMode.Point;counter.wrapMode=TextureWrapMode.Clamp;
                }
                if(cartRevision!=menu.CartRevision){
                    counter.SetPixelData(menu.CartArt,0);counter.Apply(false,false);
                    cartRevision=menu.CartRevision;
                }
                var area=new Rect(rect.x+menu.CartX*s,rect.y+menu.CartY*s,StartMenu.CartSpan*s,StartMenu.CartSpan*s);
                GUI.DrawTextureWithTexCoords(area,counter,new Rect(0,1,1,-1),false);
            }
            GUI.DrawTextureWithTexCoords(rect,ui,new Rect(0,1,1,-1),overlay||menu.ShowCartArt);
        }
        void OnDestroy(){if(menu!=null)menu.FlushSave();if(ui!=null)Destroy(ui);if(counter!=null)Destroy(counter);}
    }
}
