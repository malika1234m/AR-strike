using UnityEngine;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Strike.Mobile
{
    public sealed partial class Arena
    {
        Texture2D qr;
        Vector2 rosterScroll,inviteScroll;
        void Configure(bool editing)
        {
            if(Button("Team",145,24,112,mode=="TDM"?accent:panel))mode="TDM";
            if(Button("Medic",145,144,112,mode=="MEDIC"?accent:panel))mode="MEDIC";
            if(Button("Energy",145,264,112,mode=="ENERGY"?accent:panel))mode="ENERGY";
            Text(Objective(mode),24,205,352,13,mint);
            capacity=Mathf.RoundToInt(Slider("Players",capacity,265,editing?Mathf.Max(2,state["players"].Count()):2,16));
            seconds=60*Mathf.RoundToInt(Slider("Minutes",seconds/60,351,1,30));
            score=Mathf.RoundToInt(Slider("Points to win",score,437,1,50));
            if(Button(editing?"Apply and reset readiness":"Open private lobby",565,24,352,mint,!busy))
            {
                overlay="";
                Send(editing?"CONFIGURE":"LOBBY_CREATE",new{settings=new{capacity,seconds,limit=score,mode}});
            }
        }
        static string Objective(string value)=>value switch{
            "MEDIC"=>"Tag rivals or restore a teammate's HP",
            "ENERGY"=>"Collect team tokens every 10 seconds",
            _=>"Score a team point for each elimination"
        };
        void RoomUI()
        {
            string team=(string)self["team"],status=(string)self["state"];
            int clock=(int)state["remaining"];
            var rules=state["settings"];
            string kind=(string)rules["mode"];
            if(Phase=="COMPLETED"||Phase=="CLOSED")
            {
                var best=state["players"].FirstOrDefault(p=>(string)p["id"]==(string)state["mvp"]);
                string line=$"RED  {state["red"]}      /      {state["blue"]}  BLUE";
                Banner(112,Phase=="CLOSED"?"ROOM CLOSED":(string)state["winner"]==team?"VICTORY":state["winner"]+"   /   FINAL",line);
                Text("MVP    "+(string)best?["name"],24,274,352,20,accent);
                Text($"Your tags   {self["tags"]} / {self["attempts"]}     Out   {self["eliminations"]}",24,332);
                Text($"Support   {self["assists"]}      Tokens   {self["tokens"]}",24,380);
                Text("LAST POINT    "+timeline,24,440,352,14,secondary);
                if(Button("Share score",530))Share("AR STRIKE    "+kind+"    "+line);
                if(Button("Return home",606,24,352,accent))Send("LOBBY_LEAVE");
                return;
            }
            if(Phase=="COUNTDOWN"){
                Banner(186,kind+"    /    "+team,"Starts in "+clock);
                Text(Objective(kind),24,345,352,15);
                if(Button("Withdraw readiness",525))Send("PLAYER_READY",new{ready=false});
                return;
            }
            if(Phase=="IN_PROGRESS"){Play(team,status,clock,kind);return;}
            if(overlay!="")
            {
                if(overlay=="Invite")Invitation();
                if(overlay=="Settings")Configure(true);
                if(overlay=="Badge"){
                    Text("Participant badge",24,105,352,26);
                    Text("Tap to save this room's temporary badge.",24,165,352,14);
                    Badge((string)self["marker"]);
                    Text("Wear a print or use a second display.",24,516,352,15,amber);
                    Text("Show only your own badge in this room.",24,558,352,14,secondary);
                    Text("The camera scans badges on your phone.",24,604,352,14,secondary);
                }
                if(Button("Back to lobby",671))overlay="";
                return;
            }
            Text(session.Code,24,74,220,30);
            if(Button("Invite",71,258,118,accent)) {overlay="Invite";LoadQr();}
            Text($"{kind}    /    {(int)rules["seconds"]/60} min    /    {rules["limit"]} points    /    {rules["capacity"]} max",24,127,352,13,secondary);
            var players=state["players"];
            int nr=players.Count(p=>(string)p["team"]=="RED"),nb=players.Count()-nr;
            Box(24,163,171,204,panel,9);Box(205,163,171,204,panel,9);
            Text("R   RED   "+nr,34,167,155,14,red);Text("B   BLUE   "+nb,215,167,155,14,blue);
            rosterScroll=GUI.BeginScrollView(new Rect(24,197,352,166),rosterScroll,new Rect(0,0,330,Mathf.Max(nr,nb)*20));
            int r=0,b=0;
            foreach(var p in players)
            {
                bool isRed=(string)p["team"]=="RED";
                float x=isRed?8:189,y=(isRed?r++:b++)*20;
                string role=(string)p["id"]==(string)state["host"]?"H":"·";
                string mark=(string)p["state"]=="READY"?"+":(string)p["state"]=="DISCONNECTED"?"x":"–";
                Text(role+" "+mark+"  "+p["name"],x,y,149,12,mark=="+"?mint:paper);
            }
            GUI.EndScrollView();
            Text("H Host    + Ready    x Offline    /    "+team+"   "+(Host?"HOST":"PLAYER"),24,372,352,12,secondary);
            if(Button("Switch",404,24,112))Send("SWITCH_TEAM");
            if(Button(simulation?"Simulated":"Camera",404,144,112)){simulation=!simulation;denied=false;}
            if(Button("Badge",404,264,112))overlay="Badge";
            bool ready=status=="READY";
            if(Button((consent?"[x]":"[ ]")+"  I consent to play",462)){
                consent=!consent;if(!consent&&ready)Send("PLAYER_READY",new{ready=false});
            }
            if(Button((safe?"[x]":"[ ]")+"  Space approved and clear. Walk only.",518)){
                safe=!safe;if(!safe&&ready)Send("PLAYER_READY",new{ready=false});
            }
            Text(ClientRules.Gate(nr,nb,players.Count(p=>(string)p["state"]!="READY")),24,578,352,14,amber);
            if(Button(ready?"Unready":"Ready",613,24,170,accent,!busy&&(ready||consent&&safe)))
                Send("PLAYER_READY",new{ready=!ready,consent,arenaSafe=safe});
            if(Host&&Button("Start",613,206,170,mint,Phase=="READY"&&safe&&consent))Send("MATCH_START");
            if(Host&&Button("Rules",675,24,170)){
                capacity=(int)rules["capacity"];score=(int)rules["limit"];seconds=(int)rules["seconds"];mode=kind;overlay="Settings";
            }
            if(Button("Leave",675,206,170))Send("LOBBY_LEAVE");
        }
        void Play(string team,string status,int clock,string kind)
        {
            Box(18,74,364,92,panel,9);
            Text($"R   {state["red"]}",31,83,98,22,red);
            Text($"{clock/60:00} : {clock%60:00}",147,83,112,22);
            Text($"B   {state["blue"]}",292,83,81,22,blue);
            Text($"{team}   /   {status}",30,127,247,14);
            Text($"{ping:0} ms",284,127,92,14,ping>250?amber:mint);
            if(!Live)
            {
                Banner(238,"SAFETY   /   PAUSED","Take a break");
                Text("Return when the space is clear.",24,383);
                if(localPause&&Button("Return to play",445))localPause=false;
                if(Host&&Button((bool)state["paused"]?"Resume arena":"Pause all",512,24,352,mint))
                    Send((bool)state["paused"]?"RESUME":"PAUSE");
                return;
            }
            if(Button("Pause",181,24,112)){localPause=true;StopCamera();return;}
            if(Button(showBadge?"Back":"My badge",181,144,112)){showBadge=!showBadge;StopCamera();return;}
            if(Host&&Button("Pause all",181,264,112,red))Send("PAUSE");
            if(status!="ACTIVE")
            {
                Banner(310,"INACTIVE    /    TAG DISABLED",status=="SPECTATING"?"Spectating":$"Return in {self["respawn"]} s");
                Text("Move to safety if needed.",24,467);
                return;
            }
            if(showBadge)
            {
                Text("Camera off    /    Match still live",24,255,352,16,amber);
                GUI.BeginGroup(new Rect(0,85,400,585));
                Badge((string)self["marker"]);
                GUI.EndGroup();
                Text("Show your badge to the other player.",24,603,352,15);
                Text($"HP   {self["health"]}",24,655,352,24,Time.unscaledTime<impactUntil?red:mint);
                return;
            }
            if(!simulation&&denied){
                if(Button("Retry camera",474)){StopCamera();denied=false;return;}
            }
            var target=CurrentTarget();
            int energy=(int)self["energy"];
            bool cooling=Time.unscaledTime<nextAction;
            bool allowed=target!=null && energy>0 && !cooling && !pendingShot && !busy;
            bool ally=target!=null && (string)target["team"]==team;
            bool support=ally && kind=="MEDIC";
            var oldColor=GUI.color;
            GUI.color=new Color(1,1,1,hudAlpha);
            Box(24,244,352,63,panel,10);
            Text(Objective(kind),33,248,331,13,secondary);
            string statusLine=simulation?"SIMULATION":tracking??"Opening camera";
            if(target!=null)statusLine=(simulation?"SIM  /  ":"")+(support?"SUPPORT   ":ally?"FRIENDLY FIRE   ":"LOCKED   ")+target["name"];
            Text(statusLine,33,274,331,14,target==null?paper:mint);
            if(Time.unscaledTime<impactUntil || Time.unscaledTime<feedbackUntil)
            {
                bool hurt=Time.unscaledTime<impactUntil;
                Box(104,444,192,37,panel,10);
                Text(hurt?$"HIT    −{damage} HP":feedback,116,450,174,12,hurt?red:mint);
            }
            if(simulation||CameraReady)Prism(200,537,25*hudSize,Time.unscaledTime<pulse?mint:accent);
            if(kind=="ENERGY"&&Button("Collect",514,24,116,mint,(bool?)self["boost"]==true))Send("COLLECT");
            Box(18,588,364,78,panel,10);
            Meter(30,601,340,(int)self["health"]/100f,mint);
            Text($"HP  {self["health"]}      ENERGY  {energy}/10      SHIELD  {self["shield"]}s",30,620,346,14);
            GUI.color=oldColor;
            if(Button("Recharge",679,left?228:24,148,null,energy<10&&!busy&&!cooling&&!pendingShot))
            {
                nextAction=Time.unscaledTime+1.5f;
                Send("RECHARGE");
            }
            string action=energy==0?"Empty":pendingShot?"Sending…":cooling?"Charging":
                target==null?"Center badge":support?"RESTORE":simulation?"TEST TAG":"FIRE";
            if(Button(action,679,left?24:184,192,accent,allowed))Fire(target);
        }

        JToken CurrentTarget()
        {
            if(!Playing)return null;
            if(simulation)return Target;
            if(!CameraReady||Time.unscaledTime>deadlineImage)return null;
            return sight.Target(state,self,Time.unscaledTime);
        }

        void Fire(JToken displayed)
        {
            if(!simulation && !VerifyPreview()) return;
            var current=CurrentTarget();
            if(busy || current==null || pendingShot || Time.unscaledTime<nextAction ||
                (string)current["marker"]!=(string)displayed?["marker"] ||
                !ClientRules.CanTag(Playing,(string)current["marker"],(int)self["energy"]))return;
            firedAt=Time.unscaledTime;
            nextAction=firedAt+(float)Aim.Recovery;
            pendingShot=true;
            Send("TAG_REQUEST",new{marker=(string)current["marker"]});
        }

        void DrawReticle(float scale)
        {
            float now=Time.unscaledTime;
            float x=Screen.width*.5f,y=Screen.height*.5f;
            bool locked=CurrentTarget()!=null;
            var color=now<pulse?mint:locked?accent:paper;
            var pivot=new Vector2(x,y);
            var old=GUI.matrix;
            float unit=scale*hudSize;
            float radius=unit*(locked?17:24);
            if(!reduced && now-firedAt<.18f)
            {
                float progress=Mathf.Clamp01((now-firedAt)/.18f);
                float r=(8-5*progress)*scale;
                Box(x-r,y+128*scale*(1-progress)-r,2*r,2*r,accent,r);
            }
            for(int i=0;i<4;i++)
            {
                GUIUtility.RotateAroundPivot(90,pivot);
                Box(x-2.5f*unit,y-radius-unit,5*unit,13*unit,ink,unit);
                Box(x-1.25f*unit,y-radius,2.5f*unit,11*unit,color,unit);
            }
            GUI.matrix=old;
            Box(x-2*unit,y-2*unit,4*unit,4*unit,color,2*unit);
            if(now<impactUntil)
            {
                float edge=scale*(reduced?3:3+6*(impactUntil-now));
                Box(0,0,edge,Screen.height,red);
                Box(Screen.width-edge,0,edge,Screen.height,red);
            }
        }
    }
}
