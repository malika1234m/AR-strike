using UnityEngine;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Strike.Mobile
{
    public sealed partial class Arena
    {
        Texture2D qr;
        Vector2 rosterScroll,inviteScroll;
        void RoomUI()
        {
            string team=(string)self["team"],status=(string)self["state"];
            int clock=(int)state["remaining"];
            var rules=state["settings"];
            string kind=(string)rules["mode"];
            bool solo=Aim.Solo(kind);
            if(Phase=="COMPLETED"||Phase=="CLOSED")
            {
                var best=state["players"].FirstOrDefault(p=>(string)p["id"]==(string)state["mvp"]);
                string line=solo?$"{kind}   /   {self["eliminations"]} outs":$"RED  {state["red"]}      /      {state["blue"]}  BLUE";
                string result=Phase=="CLOSED"?"ROOM CLOSED":Won?"VICTORY":(string)state["winner"]=="DRAW"?"DRAW":solo?"FINAL":state["winner"]+"   /   FINAL";
                Banner(112,result,line);
                if(solo)SoloScores();
                else
                {
                    Text("MVP    "+(string)best?["name"],24,274,352,20,accent);
                    Text($"Your tags   {self["tags"]} / {self["attempts"]}     Out   {self["eliminations"]}",24,332);
                    Text($"Support   {self["assists"]}      Tokens   {self["tokens"]}",24,380);
                    Text("LAST POINT    "+timeline,24,440,352,14,secondary);
                }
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
            string downtime=kind=="SND"?"One life":$"{rules["respawnSeconds"]}s out";
            Text($"{Title(kind)}  /  {Clock((int)rules["seconds"])}  /  First to {rules["limit"]}  /  {downtime}",24,127,352,12,secondary);
            var players=state["players"];
            int nr=players.Count(p=>(string)p["team"]=="RED"),nb=players.Count()-nr;
            if(solo)SoloRoster(players);
            else
            {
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
            }
            if(Button(simulation?"Simulated":"Camera",404,solo?24:144,solo?170:112)){simulation=!simulation;denied=false;}
            if(Button("Badge",404,solo?206:264,solo?170:112))overlay="Badge";
            bool ready=status=="READY";
            if(Button((consent?"[x]":"[ ]")+"  I consent to play",462)){
                consent=!consent;if(!consent&&ready)Send("PLAYER_READY",new{ready=false});
            }
            if(Button((safe?"[x]":"[ ]")+"  Space approved and clear. Walk only.",518)){
                safe=!safe;if(!safe&&ready)Send("PLAYER_READY",new{ready=false});
            }
            int waiting=players.Count(p=>(string)p["state"]!="READY");
            string gate=solo?(players.Count()<2?"Invite at least one friend":waiting>0?$"Waiting for {waiting} player(s)":"Ready for host to start")
                :ClientRules.Gate(nr,nb,waiting);
            Text(gate,24,578,352,14,amber);
            if(Button(ready?"Unready":"Ready",613,24,170,accent,!busy&&(ready||consent&&safe)))
                Send("PLAYER_READY",new{ready=!ready,consent,arenaSafe=safe});
            if(Host&&Button("Start",613,206,170,mint,Phase=="READY"&&safe&&consent))Send("MATCH_START");
            if(Host&&Button("Rules",675,24,170)){
                respawn=kind=="SND"?120:(int?)rules["respawnSeconds"]??120;
                capacity=(int)rules["capacity"];score=(int)rules["limit"];seconds=(int)rules["seconds"];mode=kind;overlay="Settings";
            }
            if(Button("Leave",675,206,170))Send("LOBBY_LEAVE");
        }
        void Play(string team,string status,int clock,string kind)
        {
            Box(18,74,364,92,panel,9);
            bool solo=Aim.Solo(kind);
            Text(Clock(clock),155,83,105,22);
            if(solo)
            {
                int high=state["players"].Max(p=>(int)p["eliminations"]);
                Text($"YOU   {self["eliminations"]}",31,83,112,17,mint);
                Text($"TOP   {high}",285,83,94,17,amber);
            }
            else
            {
                Text($"R   {state["red"]}",31,83,98,22,red);
                Text($"B   {state["blue"]}",292,83,81,22,blue);
            }
            string role=kind=="SND"?$"Round {Round}    /    {team}":solo?Title(kind):team;
            Text($"{role}   /   {status}",30,127,247,13);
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
            if(Host&&Button("Pause all",181,264,112,red))Send("PAUSE");
            if((bool?)state["intermission"]==true)
            {
                Banner(272,$"{state["roundWinner"]} wins    /    {state["roundReason"]}",$"Next round in {clock}s");
                Text("Camera off. Teams switch sides.",24,418,352,16,amber);
                return;
            }
            if(!Active)
            {
                string wait=status=="SPECTATING"?"Spectating":kind=="SND"?"Out this round":"Return in "+Clock((int)self["respawn"]);
                Banner(292,"CAMERA OFF   /   NO TAGS",wait);
                Text(kind=="SND"?Goal(kind,team):"Move to safety if needed.",24,441,352,15,amber);
                if(kind!="SND" && status!="SPECTATING")
                {
                    int secondsLeft=(int)self["respawn"];
                    Meter(24,485,352,1-secondsLeft/(float)Mathf.Max(1,(int?)state["settings"]["respawnSeconds"]??10),accent);
                    if(secondsLeft>=clock)Text("Match ends before you return.",24,504,352,14,secondary);
                }
                return;
            }
            if(Button(showBadge?"Back":"My badge",181,144,112,null,!Operating)){showBadge=!showBadge;StopCamera();return;}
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
            bool ally=!solo && target!=null && (string)target["team"]==team;
            bool support=ally && kind=="MEDIC";
            var oldColor=GUI.color;
            GUI.color=new Color(1,1,1,hudAlpha);
            Box(24,244,352,63,panel,10);
            Text(Goal(kind,team),33,248,331,13,secondary);
            string statusLine=simulation?"SIMULATION":tracking??"Opening camera";
            if(target!=null)statusLine=(simulation?"SIM  /  ":"")+(support?"SUPPORT   ":ally?"FRIENDLY FIRE   ":"LOCKED   ")+target["name"];
            Text(statusLine,33,274,331,14,target==null?paper:mint);
            if(Time.unscaledTime<impactUntil || Time.unscaledTime<feedbackUntil)
            {
                bool hurt=Time.unscaledTime<impactUntil;
                Box(104,444,192,37,panel,10);
                Text(hurt?$"HIT    −{damage} HP":feedback,116,450,174,12,hurt?red:mint);
            }
            if(kind=="SND")SiteControls(team,!cooling&&!busy&&!pendingShot&&(simulation||CameraReady));
            else if(simulation||CameraReady)Prism(200,537,25*hudSize,Time.unscaledTime<pulse?mint:accent);
            if(kind=="ENERGY"&&Button("Collect",514,24,116,mint,(bool?)self["boost"]==true))Send("COLLECT");
            Box(18,588,364,78,panel,10);
            int hp=(int)self["health"];
            Meter(30,601,340,hp/100f,hp<=25?red:hp<=50?amber:mint);
            string regen=(int?)self["healIn"]>0?$"HEAL +10 IN {self["healIn"]}s":$"SHIELD  {self["shield"]}s";
            Text($"HP  {self["health"]}     ENERGY  {energy}/10     {regen}",30,620,346,13);
            GUI.color=oldColor;
            if(Button("Recharge",679,left?228:24,148,null,energy<10&&!busy&&!cooling&&!pendingShot&&!Operating))
            {
                nextAction=Time.unscaledTime+1.5f;
                Send("RECHARGE",new{round=Round});
            }
            string action=Operating?"Busy":energy==0?"Empty":pendingShot?"Sending…":cooling?"Charging":
                target==null?"Center badge":support?"RESTORE":simulation?"TEST TAG":"FIRE";
            if(Button(action,679,left?24:184,192,accent,allowed))Fire(target);
        }

        JToken CurrentTarget()
        {
            if(!Playing||Operating)return null;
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
            nextAction=firedAt+((float?)self["recoveryMs"]/1000f??(float)Aim.Recovery);
            pendingShot=true;
            Send("TAG_REQUEST",new{marker=(string)current["marker"],round=Round});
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
