using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine.AddressableAssets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Strike.Mobile
{
    public sealed partial class Arena : MonoBehaviour
    {
        [SerializeField] string server = "http://127.0.0.1:8088";
        [SerializeField] AssetReferenceT<AudioClip> customChime;
        Session session;
        JObject state;
        JToken self;
        string screen="Sign in", username="", password="", code="", notice="", overlay="";
        bool consent, safe, busy, localPause, simulation, haptic=true;
        float ping, sent, pulse, started;
        float firedAt = -10, nextAction, impactUntil, feedbackUntil;
        int damage;
        bool showBadge, pendingShot;
        string feedback;
        bool Playing => Active && !showBadge && session?.Online==true;
        int capacity=8, seconds=600, score=30, respawn=120, practice, epoch;
        string mode="TDM";
        Vector2 scroll;
        AudioSource fx;
        bool Host => session!=null && (string)state?["host"]==session.Id;
        string Phase => (string)state?["phase"];
        bool Live => Phase=="IN_PROGRESS" && !localPause && !(bool)state["paused"];
        bool Active => !localPause && screen=="Room" && Aim.CanPlay(state,self);
        bool Operating => (string)state?["operatorId"]==session?.Id && session?.Id!=null;
        bool Won => (string)state["winner"]==(Aim.Solo((string)state["settings"]["mode"])?session.Id:(string)self["team"]);
        JToken Target => state?["players"]?.FirstOrDefault(p =>
            (Aim.Solo((string)state["settings"]["mode"]) || (string)p["team"]!=(string)self?["team"]) && Aim.Eligible(self,p,state["settings"]));

        void Awake()
        {
            StopCamera(); LoadOptions();
            simulation = !Application.isMobilePlatform;
            started=Time.unscaledTime;
            if(!PlayerPrefs.HasKey("intro"))screen="Welcome";
            Screen.orientation=ScreenOrientation.Portrait;
            fx=gameObject.AddComponent<AudioSource>();
            if(customChime!=null&&customChime.RuntimeKeyIsValid())customChime.LoadAssetAsync<AudioClip>();
            Application.deepLinkActivated+=Invite;
            Invite(Application.absoluteURL);
        }
        void Invite(string url)
        {
            if(Uri.TryCreate(url,UriKind.Absolute,out var uri)&&uri.Scheme=="arstrike"&&uri.Host=="join")
            {
                var value=uri.AbsolutePath.Trim('/').ToUpperInvariant();
                if(!ClientRules.ValidCode(value))return;
                code=value;
                if(screen=="Home")screen="Join";
            }
        }
        void OnDestroy()
        {
            Application.deepLinkActivated-=Invite;
            Exit();
            foreach(var clip in tones)if(clip)Destroy(clip);
            if(badge)Destroy(badge);
            if(customChime!=null&&customChime.IsValid())customChime.ReleaseAsset();
        }
        async void Run(Func<Task> work)
        {
            if(busy)return;
            var op=epoch;
            busy=true; notice="";
            try{await work();}
            catch(Exception e)
            {
                if(op!=epoch)return;
                if(screen=="Restoring"||session?.Id!=null&&!session.Online)screen="Offline";
                notice=e is OperationCanceledException?"Request timed out. Try again.":e.Message;
            }
            finally{if(op==epoch)busy=false;}
        }
        void Login(string action)=>Run(async()=>{
            session?.Dispose();
            var current=session=new Session(server);
            current.Received+=Receive;
            current.Lost+=reason=>{if(current==session){screen="Offline";notice=reason;StopCamera();}};
            await current.Login(action,username,password);
            if(current!=session)return;
            password="";
            await Preferences();
        });
        void Receive(JObject evt)
        {
            string type=(string)evt["type"];
            if(type=="HEARTBEAT")ping=(Time.unscaledTime-sent)*1000;
            if(type=="AUTHENTICATE")screen=session.Code==null?(code==""?"Home":"Join"):"Restoring";
            if(type=="TAG_ACCEPTED" || type=="TAG_REJECTED")
            {
                pendingShot=false;
                if(type=="TAG_ACCEPTED")
                {
                    Confirm();
                    feedback="CONTACT CONFIRMED";
                    feedbackUntil=Time.unscaledTime+.65f;
                    notice="";
                }
            }
            if(type=="LOBBY_LEAVE"){ReturnHome();return;}
            if(!string.IsNullOrEmpty((string)evt["error"]))
            {
                notice=((string)evt["error"]).Replace('_',' ');
                if(screen=="Restoring"||notice=="invalid session"||notice=="session in use")screen="Offline";
                return;
            }
            if(!(evt["snapshot"] is JObject snap))return;
            var previous=self;
            var phase=Phase;
            var oldClock=(int?)state?["remaining"];
            var oldHost=(string)state?["host"];
            var sum=(int?)state?["red"]+(int?)state?["blue"];
            if ((int?)state?["round"]!=(int?)snap["round"] || (bool?)snap["intermission"]==true)
            {
                StopCamera();
                pendingShot=false;
                nextAction=0;
            }
            state=snap;
            self=snap["players"].FirstOrDefault(p=>(string)p["id"]==session.Id);
            if(self==null){ReturnHome();return;}
            screen="Room";
            if(!Playing) StopCamera();
            else if(sight.Marker!=null && sight.Stable && sight.Target(state,self,Time.unscaledTime)==null)
                ClearSight();
            int lost=Aim.Damage(previous,self);
            if(lost>0 && phase=="IN_PROGRESS")
            {
                damage=lost;
                impactUntil=Time.unscaledTime+.7f;
                if((string)self["state"]!="ELIMINATED")Confirm(11);
            }
            if(phase=="IN_PROGRESS" && Phase=="IN_PROGRESS" && (string)snap["settings"]["mode"]=="GUN"
                && (string)previous?["blaster"]!=(string)self["blaster"])
            {
                feedback="NEW   /   "+(string)self["blaster"];
                feedbackUntil=Time.unscaledTime+1.4f;
                Cue(10);
            }
            if((string)previous?["team"]!=(string)self["team"])Cue(2);
            if(oldHost!=null&&Host&&oldHost!=session.Id)notice="You now host this room";
            if(Phase=="COUNTDOWN"&&oldClock!=(int)snap["remaining"])Cue(1);
            if(Phase=="IN_PROGRESS"||Phase=="COUNTDOWN")overlay="";
            if(sum.HasValue&&sum<(int)snap["red"]+(int)snap["blue"])
                timeline=$"{snap["remaining"]}s left     R {snap["red"]}  /  B {snap["blue"]}";
            if((string)previous?["state"]!=(string)self["state"])
            {
                if((string)self["state"]=="ELIMINATED")Confirm(6);
                if((string)self["state"]=="ACTIVE"&&phase=="IN_PROGRESS"){Confirm(7);notice="Back in play";}
            }
            if((int?)previous?["shield"]==0&&(int)self["shield"]>0)Cue(5);
            if((int?)previous?["energy"]<10&&(int)self["energy"]==10)Cue(4);
            if(Phase=="COMPLETED"&&phase!=Phase)Cue(Won?8:9);
        }
        void Confirm(int id=3)
        {
            if(id==3&&customChime?.Asset is AudioClip clip)fx.PlayOneShot(clip,effects);else Cue(id);
            if(id==3)pulse=Time.unscaledTime+.25f;
            if(haptic&&Application.isMobilePlatform)Handheld.Vibrate();
        }
        void Send(string type,object fields=null)=>Run(()=>session.Send(type,fields));
        void ClearRoom()
        {
            StopCamera();state=null;self=null;
            denied=showBadge=pendingShot=false;
            nextAction=impactUntil=feedbackUntil=pulse=0;
            firedAt=-10;
            if(badge)Destroy(badge);
            badge=null;badgeKey=null;
            localPause=safe=consent=false;overlay=timeline=code="";
            if(qr)Destroy(qr);qr=null;
        }
        void ReturnHome()
        {
            ClearRoom();screen="Home";
            if(!busy)Run(Preferences);
        }
        void Exit()
        {
            epoch++;ClearRoom();session?.Dispose();session=null;
            busy=false;page=profile=null;avatar="orbit";screen="Sign in";notice=password="";
        }
        void Update()
        {
            if(session?.Online==true&&Time.unscaledTime-sent>8&&!busy&&screen!="Offline")
            {
                sent=Time.unscaledTime;
                if(session.RenewalDue)Run(session.Renew);else Send("HEARTBEAT");
            }
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true)Exit();
            if(pendingShot&&Time.unscaledTime-firedAt>4){
                pendingShot=false;
                notice="No confirmation. Check your connection.";
            }
            if(Playing&&!simulation)Scan();else StopCamera();
        }
        void OnApplicationPause(bool paused)
        {
            suspended=paused;
            if(!paused || requesting)return;
            StopCamera();
            if(Live)localPause=true;
        }
        void Inspect(string title,string path)=>Run(async()=>{
            var current=session;
            var data=await current.Rest(path);
            if(current!=session||screen=="Offline")return;
            page=data;scroll=Vector2.zero;screen=title;
        });
        void OnGUI()
        {
            GUI.matrix=Matrix4x4.identity;
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/400,area.height/800);
            if(scale<=0)return;
            if(!Playing||simulation||!CameraReady)Box(0,0,Screen.width,Screen.height,ink);
            else DrawCamera();
            if(Playing)DrawReticle(scale);
            GUI.matrix=Matrix4x4.TRS(new Vector3(area.center.x-200*scale,Screen.height-area.center.y-400*scale,0),Quaternion.identity,Vector3.one*scale);
            float elapsed=Time.unscaledTime-started;
            if(elapsed<1&&!reduced){Prism(200,340,50,accent);Text("AR  /  STRIKE",92,445,295,30);Meter(95,510,210,elapsed,accent);return;}
            if(Playing)Box(17,7,184,50,panel,9);
            Text("AR  /  STRIKE",24,16,230,22,accent);
            if(session!=null&&Button("EXIT",9,293,83,red)){Exit();return;}
            if(screen=="Room"&&self!=null)RoomUI();
            else if(screen=="Welcome")
            {
                Banner(114,"01   /   PRIVATE PLAY","Your arena");
                Text("Invite people who agree to play.",24,280);
                Text("Pick a clear, approved space. Walk only.",24,326,352,14,secondary);
                Text("Use simulation or registered badges.",24,370,352,14,secondary);
                Text("Camera frames stay on this phone.",24,414,352,14,secondary);
                Text("Stop whenever you need to.",24,458,352,14,secondary);
                if(Button("Continue",550,24,352,accent)){PlayerPrefs.SetInt("intro",1);screen="Sign in";}
                if(Button("Try training offline",615))screen="Practice";
            }
            else if(screen=="Sign in")
            {
                Banner(94,"PRIVATE   /   MULTIPLAYER","Enter the arena");
                username=Field(username,248,"USERNAME");
                password=Field(password,336,"PASSWORD");
                Text("Register with 12–128 password characters.",24,415,352,13,secondary);
                if(Button("Sign in",470,24,168,accent))Login("login");
                if(Button("Register",470,208,168))Login("register");
                if(Button("Continue as guest",534))Login("guest");
                if(Button("Practice offline",598))screen="Practice";
                Text("Guest access ends when you exit.",24,660,352,13,amber);
            }
            else if(screen=="Home")Home();
            else if(screen=="Offline"||screen=="Restoring")
            {
                Banner(135,"CONNECTION",screen);
                Text("Rejoin within 45 seconds of disconnect.",24,310,352,14);
                if(Button("Retry connection",400,24,352,accent,!busy))Run(async()=>{screen="Restoring";await session.Reconnect();});
                if(Button("Leave session",460))Exit();
            }
            else
            {
                Text(screen,24,76,352,27);
                switch(screen)
                {
                    case "Configure":Configure(false);break;
                    case "Join":
                        code=Field(code,200,"PRIVATE ROOM CODE").Trim().ToUpperInvariant();
                        if(Button("Join friends",300,24,352,accent,ClientRules.ValidCode(code)))Send("LOBBY_JOIN",new{code});
                        break;
                    case "Practice":
                        Text($"TRAINING     /     {practice} TOKENS",24,140,352,16,accent);
                        Text("Tap the moving sequence. No camera needed.",24,185,352,13,secondary);
                        if(Button("TAG",260+practice*79%290,40+practice*113%225,90,mint)){practice++;Confirm();}
                        if(Button("Reset",602))practice=0;
                        break;
                    case "Settings":Settings();break;
                    default:PlayerPage();break;
                }
                if(Button("Back",678))screen=session?.Online==true?"Home":"Sign in";
            }
            Text(busy?"Connecting…":notice,24,747,352,13,amber);
        }
    }
}
