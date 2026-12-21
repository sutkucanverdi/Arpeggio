using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Arpeggio
{
    // The M3 player owns the title scene only. Original scenes can still be tested separately.
    public sealed class CitySpiritsPlayer : MonoBehaviour, IStage
    {
        private Voices game;
        private readonly Texture2D[] art = new Texture2D[14];
        private readonly AudioClip[] clips = new AudioClip[16];
        private readonly AudioSource[] stems = new AudioSource[6];
        private AudioSource effects;
        private Texture2D circle;
        private double start;
        private bool first;
        private readonly Dictionary<string,Color> colors = new Dictionary<string,Color>();
        private readonly Dictionary<int,GUIStyle> styles = new Dictionary<int,GUIStyle>();
        private readonly Dictionary<string,Key> bindings = new Dictionary<string,Key>
        {
            {"A",Key.A},{"D",Key.D},{"W",Key.W},{"S",Key.S},{"Down",Key.DownArrow},{"Left",Key.LeftArrow},{"Right",Key.RightArrow},{"Up",Key.UpArrow},
            {"J",Key.J},{"K",Key.K},{"L",Key.L},{"Q",Key.Q},{"F",Key.F},{"V",Key.V},{"H",Key.H},{"M",Key.M},
            {"Enter",Key.Enter},{"E",Key.E},{"R",Key.R},{"Escape",Key.Escape},{"Space",Key.Space},
            {"1",Key.Digit1},{"2",Key.Digit2},{"3",Key.Digit3},{"4",Key.Digit4}
        };

        public static void Launch(GameObject origin)
        {
            var roots = origin.scene.GetRootGameObjects();
            foreach (var root in roots) root.SetActive(false);
            var stage = new GameObject("Arpeggio • City Spirits");
            var camera = stage.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.cullingMask = 0;
            stage.AddComponent<AudioListener>();
            stage.AddComponent<CitySpiritsPlayer>();
        }

        private void Awake()
        {
            Time.timeScale = 1;
            AudioListener.volume = 1;
            for(int i=0;i<art.Length;i++)
            {
                art[i]=new Texture2D(2,2,TextureFormat.RGBA32,false);
                art[i].LoadImage(Resources.Load<TextAsset>("Voices/p"+i).bytes,true);
            }
            for(int i=0;i<clips.Length;i++) clips[i]=Resources.Load<AudioClip>("Voices/s"+i);
            for(int i=0;i<stems.Length;i++)
            {
                var src=gameObject.AddComponent<AudioSource>();
                src.playOnAwake=false;
                src.clip=clips[i];
                src.loop=true;
                stems[i]=src;
            }
            effects=gameObject.AddComponent<AudioSource>();
            circle=new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int j=0;j<64;j++)
                for(int i=0;i<64;i++)
                    circle.SetPixel(i,j,new Color(1,1,1,Mathf.Clamp01(32f-Vector2.Distance(new Vector2(i,j),new Vector2(31.5f,31.5f)))));
            circle.Apply();
            game=new Voices(this);
        }
        private void Update()
        {
            float dt=Mathf.Min(.06f,Time.unscaledDeltaTime);
            int steps=Mathf.Max(1,Mathf.CeilToInt(dt*90));
            for(int i=0;i<steps;i++){ first=i==0; game.Step(dt/steps); }
            for(int i=0;i<6;i++)
                stems[i].volume=Mathf.MoveTowards(stems[i].volume,(float)game.Volume(i)*.84f,dt*.5f);
            effects.mute=game.Muted;
            stems[5].pitch=game.FastDrums?1.18f:1f;
        }
        public bool Press(string key)
        {
            if(!first)return false;
            var mouse=Mouse.current;
            if(mouse!=null && ((key=="J" && mouse.leftButton.wasPressedThisFrame)||(key=="K" && mouse.rightButton.wasPressedThisFrame)))return true;
            var kb=Keyboard.current;
            if(kb==null)return false;
            if(key=="L" && (kb.leftShiftKey.wasPressedThisFrame||kb.rightShiftKey.wasPressedThisFrame))return true;
            return kb[bindings[key]].wasPressedThisFrame;
        }
        public bool Held(string key){return Keyboard.current!=null && Keyboard.current[bindings[key]].isPressed;}
        public double BeatClock(){return AudioSettings.dspTime-start;}
        public void Sound(int i){effects.PlayOneShot(clips[i],.85f);}
        public void Music(int m)
        {
            start=AudioSettings.dspTime+.12;
            foreach(var s in stems){s.Stop();s.volume=0;s.PlayScheduled(start+(m==1?4.5:0));}
        }
        private Color Tint(string hex,double alpha)
        {
            if(!colors.TryGetValue(hex,out Color c)){ColorUtility.TryParseHtmlString(hex,out c);colors[hex]=c;}
            c.a=(float)alpha;
            return c;
        }
        public void Shape(double x,double y,double w,double h,string color,double alpha,bool ellipse)
        {
            GUI.color=Tint(color,alpha);
            GUI.DrawTexture(new Rect((float)x,(float)y,(float)w,(float)h),ellipse?circle:Texture2D.whiteTexture);
        }
        public void Picture(int i,double x,double y,double w,double h,bool flip)
        {
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(new Rect((float)x,(float)y,(float)w,(float)h),art[i],flip?new Rect(1,0,-1,1):new Rect(0,0,1,1));
        }
        public void Text(string value,double x,double y,int size,string color)
        {
            if(!styles.TryGetValue(size,out GUIStyle style))
            {
                style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=size,fontStyle=FontStyle.Bold,wordWrap=false};
                styles[size]=style;
            }
            GUI.color=Color.white;
            style.normal.textColor=Tint(color,1);
            GUI.Label(new Rect((float)x-750,(float)y-size,1500,size*2),value,style);
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint || game==null)return;
            float k=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            Matrix4x4 prev=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*k)/2,(Screen.height-720*k)/2,0),Quaternion.identity,new Vector3(k,k,1));
            game.Paint();
            GUI.matrix=prev;
            GUI.color=Color.white;
        }
        private void OnDestroy()
        {
            foreach(var tex in art)if(tex!=null)Destroy(tex);
            if(circle!=null)Destroy(circle);
        }
    }
}
