using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Strike.Mobile
{
    public sealed partial class Arena : MonoBehaviour
    {
        [SerializeField] string server = "http://127.0.0.1:8088";
        Session session;
        JObject state;
        JToken self;
        string screen = "Sign in", username = "", password = "", code = "", notice = "", detail = "";
        bool consent, safe, busy, localPause, simulation = true, haptic = true;
        float ping, sent, pulse, started;
        int capacity = 8, seconds = 600, score = 30, practice;
        Color ink = new Color32(7,11,18,255), panel = new Color32(17,24,39,245),
              blue = new Color32(0,168,255,255), red = new Color32(255,59,78,255), mint = new Color32(32,227,162,255);
        Vector2 scroll;
        AudioSource fx;
        AudioClip chime;
        [SerializeField] AssetReferenceT<AudioClip> customChime;
        bool Host => session != null && (string)state?["host"] == session.Id;
        string Phase => (string)state?["phase"];
        bool Live => Phase == "IN_PROGRESS" && !localPause && !(bool)state["paused"];
        JToken Target => state?["players"]?.FirstOrDefault(p => (string)p["team"] != (string)self?["team"] && (string)p["state"] == "ACTIVE");

        void Awake()
        {
            StopCamera();
            started = Time.unscaledTime;
            Screen.orientation = ScreenOrientation.Portrait;
            fx = gameObject.AddComponent<AudioSource>();
            chime = AudioClip.Create("Signal", 4800, 1, 48000, false);
            var wave = new float[4800];
            for (int i = 0; i < wave.Length; i++)
            {
                float t = i / 48000f;
                wave[i] = .18f * Mathf.Sin(6.283f * (610*t + 2200*t*t)) * Mathf.Exp(-36*t);
            }
            chime.SetData(wave, 0);
            if (customChime != null && customChime.RuntimeKeyIsValid())
                customChime.LoadAssetAsync<AudioClip>();
            Application.deepLinkActivated += Invite;
            Invite(Application.absoluteURL);
        }

        void Invite(string url)
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "arstrike" && uri.Host == "join")
                code = uri.AbsolutePath.Trim('/').ToUpperInvariant();
        }
        void OnDestroy()
        {
            Application.deepLinkActivated -= Invite;
            session?.Dispose();
            Destroy(chime);
            if (customChime != null && customChime.IsValid()) customChime.ReleaseAsset();
        }
        async void Run(Func<Task> work)
        {
            if (busy) return;
            busy = true; notice = "";
            try { await work(); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { notice = ex.Message; }
            finally { busy = false; }
        }
        void Login(string mode) => Run(async () =>
        {
            session?.Dispose();
            session = new Session(server);
            session.Received += Receive;
            session.Lost += reason => { screen = "Offline"; notice = reason; StopCamera(); };
            await session.Login(mode, username, password);
            password = "";
        });
        void Receive(JObject evt)
        {
            var type = (string)evt["type"];
            if (type == "HEARTBEAT") ping = (Time.unscaledTime-sent)*1000;
            if (type == "AUTHENTICATE") screen = session.Code == null ? "Home" : "Restoring";
            if (type == "TAG_ACCEPTED") Confirm();
            if (!string.IsNullOrEmpty((string)evt["error"])) notice = (string)evt["error"];
            if (evt["snapshot"] is JObject snap)
            {
                state = snap;
                self = snap["players"].FirstOrDefault(p => (string)p["id"] == session.Id);
                if (self != null) screen = "Room";
            }
        }
        void Confirm()
        {
            fx.PlayOneShot(customChime?.Asset as AudioClip ?? chime);
            pulse = Time.unscaledTime + .25f;
            if (haptic && Application.isMobilePlatform) Handheld.Vibrate();
        }
        void Send(string type, object fields = null) => Run(() => session.Send(type, fields));
        void Exit()
        {
            StopCamera();
            session?.Dispose();
            session = null; state = null; self = null;
            localPause = safe = consent = busy = false;
            screen = "Sign in"; notice = password = code = "";
        }
        void Update()
        {
            if (session?.Online == true && Time.unscaledTime-sent > 8 && !busy)
            {
                sent = Time.unscaledTime;
                Send("HEARTBEAT");
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Exit();
            if (Live && !simulation && screen == "Room") Scan(); else StopCamera();
        }
        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            StopCamera();
            if (Live) localPause = true;
        }
        void Inspect(string title, string path) => Run(async () =>
        {
            var data = await session.Rest(path);
            detail = data.ToString();
            screen = title;
        });

        void Box(float x,float y,float w,float h,Color color)
        {
            GUI.color=color; GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture); GUI.color=Color.white;
        }
        void Text(string value,float x,float y,float width=352,int size=17,Color? tint=null)
        {
            var style=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=FontStyle.Bold,clipping=TextClipping.Clip};
            style.normal.textColor=tint??Color.white;
            GUI.Label(new Rect(x,y,width,48),value,style);
        }
        bool Button(string label,float y,float x=24,float w=352,Color? tint=null)
        {
            var color=tint??panel;
            Box(x,y,w,48,color); Box(x,y,3,48,tint.HasValue?Color.white:blue);
            var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=16,fontStyle=FontStyle.Bold};
            style.normal.textColor=tint.HasValue?ink:Color.white;
            return GUI.Button(new Rect(x,y,w,48),label,style);
        }
        string Field(string value,float y,string label,bool hidden=false)
        {
            Text(label,24,y,350,13,mint);
            var area=new Rect(24,y+23,352,40);
            GUI.skin.textField.fontSize=19;
            return hidden?GUI.PasswordField(area,value,'*',128):GUI.TextField(area,value,32);
        }
        void OnGUI()
        {
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/400,area.height/800);
            GUI.matrix=Matrix4x4.TRS(new Vector3(area.center.x-200*scale,Screen.height-area.center.y-400*scale,0),Quaternion.identity,Vector3.one*scale);
            if (!Live || simulation || !CameraReady) Box(-400,-400,1200,1600,ink);
            if (Time.unscaledTime-started<1) {Text("AR  /  STRIKE",60,340,320,38,blue);return;}
            Text("AR  /  STRIKE",22,14,195,23,blue);
            if (session != null && Button("EXIT",10,296,80,red)) { Exit(); return; }
            if (screen=="Room" && self!=null) RoomUI();
            else if (screen=="Sign in")
            {
                Text("Enter the arena",24,122,350,34);
                username=Field(username,216,"USERNAME");
                password=Field(password,300,"PASSWORD");
                if (Button("Sign in",398,24,168,blue)) Login("login");
                if (Button("Register",398,208,168)) Login("register");
                if (Button("Continue as guest",468)) Login("guest");
                if (Button("Practice offline",530)) screen="Practice";
            }
            else if (screen=="Home")
            {
                Text("Private arena",24,96,350,36);
                if(Button("Create match",191,24,352,blue)) screen="Configure";
                if(Button("Join match",252)) screen="Join";
                if(Button("Practice",313)) screen="Practice";
                if(Button("My stats",374,24,168)) Inspect("My stats","players/me");
                if(Button("Rankings",374,208,168)) Inspect("Rankings","leaderboards");
                if(Button("Achievements",435)) Inspect("Achievements","achievements");
                if(Button("Settings",496)) screen="Settings";
                if(Button("Log out",557)) Run(async()=>{await session.Rest("auth/logout",null,"POST");Exit();});
            }
            else if(screen=="Offline" || screen=="Restoring")
            {
                if(Button("Reconnect",320)) Run(session.Reconnect);
            }
            else
            {
                Text(screen,24,82,352,28);
                switch(screen)
                {
                    case "Configure":
                        Text($"Players   {capacity}",24,165);
                        capacity=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(24,210,352,35),capacity,2,16));
                        Text($"Minutes   {seconds/60}",24,260);
                        seconds=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(24,305,352,35),seconds/60,1,30))*60;
                        Text($"Points to win   {score}",24,355);
                        score=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(24,400,352,35),score,1,50));
                        if(Button("Open private lobby",490,24,352,mint)) Send("LOBBY_CREATE",new{settings=new{capacity,seconds,limit=score}});
                        break;
                    case "Join":
                        code=Field(code,200,"ROOM CODE").Trim().ToUpperInvariant();
                        if(Button("Join team",300,24,352,blue)) Send("LOBBY_JOIN",new{code});
                        break;
                    case "Practice":
                        Text($"VIRTUAL TARGETS    {practice}",24,165);
                        if(Button("TAG",270+practice*79%260,50+practice*113%200,90,mint)){practice++;Confirm();}
                        break;
                    case "Settings":
                        if(Button(simulation?"Simulation on":"Camera mode",190)) simulation=!simulation;
                        if(Button(haptic?"Vibration on":"Vibration off",255)) haptic=!haptic;
                        break;
                    default:
                        scroll=GUI.BeginScrollView(new Rect(24,155,352,480),scroll,new Rect(0,0,330,detail.Length*2+500));
                        GUI.skin.label.fontSize=16;
                        GUI.Label(new Rect(0,0,330,detail.Length*2+500),detail);
                        GUI.EndScrollView();break;
                }
                if(Button("Back",670)) screen=session==null?"Sign in":"Home";
            }
            Text(busy?"Connecting…":notice,24,747,352,14,red);
        }
    }
}
