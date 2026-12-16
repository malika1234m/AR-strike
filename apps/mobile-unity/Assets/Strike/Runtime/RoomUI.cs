using UnityEngine;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Strike.Mobile
{
    public sealed partial class Arena
    {
        void RoomUI()
        {
            var team=(string)self["team"];
            var status=(string)self["state"];
            var accent=team=="RED"?red:blue;
            int remaining=(int)state["remaining"];
            if(Phase=="COMPLETED" || Phase=="CLOSED")
            {
                Text("FINAL SCORE",24,150,340,18,mint);
                Text($"{state["red"]}   /   {state["blue"]}",24,203,350,38);
                Text((string)state["winner"],24,265,350,24);
                var best=state["players"].FirstOrDefault(p=>(string)p["id"]==(string)state["mvp"]);
                Text("MVP   "+(string)best?["name"],24,325);
                Text($"Your tags   {self["tags"]} / {self["attempts"]}",24,400);
                if(Button("Return home",550)){Send("LOBBY_LEAVE");state=null;self=null;screen="Home";safe=consent=false;}
                return;
            }
            if(Phase=="COUNTDOWN"){Text(remaining.ToString(),171,330,120,44,mint);return;}
            if(Phase!="IN_PROGRESS")
            {
                Text("ROOM   "+session.Code,24,78,280,27);
                if(Button("Invite",75,267,109)) GUIUtility.systemCopyBuffer="arstrike://join/"+session.Code;
                int i=0;
                foreach(var p in state["players"])
                {
                    bool isRed=(string)p["team"]=="RED";
                    Text($"{(isRed?"R":"B")}  {(string)p["name"]} {((string)p["state"]=="READY"?"✓":"")}",24+178*(i%2),139+26*(i/2),176,13,isRed?red:blue);
                    i++;
                }
                if(Button("Switch team",356,24,165)) Send("SWITCH_TEAM");
                if(Button(simulation?"Simulation":"AR camera",356,201,175)) simulation=!simulation;
                Text(team+"  /  "+(Host?"HOST":"PLAYER"),24,420,216,17,accent);
                Text("Walk only. Stop if unsafe.",24,452,220,14);
                Badge((string)self["marker"]);
                if(Button((consent?"[x]":"[ ]")+"  I consent to play",534)) consent=!consent;
                if(Button((safe?"[x]":"[ ]")+"  Arena clear and approved",592)) safe=!safe;
                bool ready=status=="READY";
                if (ready && (!safe || !consent)) Send("PLAYER_READY",new{ready=false});
                if(Button(ready?"Unready":"Ready",661,24,165,blue)) Send("PLAYER_READY",new{ready=!ready,consent,arenaSafe=safe});
                if(Host && Phase=="READY" && Button("Start",661,201,175,mint)) Send("MATCH_START");
                return;
            }
            Box(18,74,364,60,panel);
            Text($"R   {state["red"]}",31,88,98,22,red);
            Text($"{remaining/60:00} : {remaining%60:00}",147,88,112,22);
            Text($"B   {state["blue"]}",298,88,81,22,blue);
            Text($"{team}   /   {status}",24,145,262,16,accent);
            Text($"{ping:0} ms",296,145,96,15);
            if(!Live)
            {
                Text("PAUSED",24,243,340,34);
                Text("Stop in a safe place.",24,295);
                if(localPause && Button("Return to play",400))localPause=false;
                if(Host && (bool)state["paused"] && Button("Resume arena",465,24,352,mint))Send("RESUME");
                return;
            }
            if(!simulation && !CameraReady && Button("Use simulation",470))simulation=true;
            if(Button("Pause",185,24,111))localPause=true;
            if(Host&&Button("Pause all",185,251,125,red))Send("PAUSE");
            if(status!="ACTIVE")
            {
                Text($"Respawn in   {self["respawn"]} s",48,343,325,28,mint);
                Text("Move to safety if needed.",48,400);
                return;
            }
            var target=simulation?(string)Target?["marker"]:detected;
            Text(simulation?"SIM  /  "+(string)Target?["name"]:tracking,24,270,350,16,mint);
            var glow=Time.unscaledTime<pulse?mint:Color.white;
            for(int i=0;i<4;i++)
            {
                GUIUtility.RotateAroundPivot(90,new Vector2(200,390));
                Box(198,360,4,15,glow);
            }
            // A hovering geometric energy prism.
            for(int i=0;i<3;i++)
            {
                GUIUtility.RotateAroundPivot(45,new Vector2(200,542));
                Box(169+i*9,511+i*9,62-i*18,62-i*18,i==1?ink:accent);
                GUIUtility.RotateAroundPivot(-45,new Vector2(200,542));
            }
            Box(24,620,352,8,panel);Box(24,620,(int)self["health"]*3.52f,8,mint);
            Text($"HP  {self["health"]}        ENERGY  {self["energy"]}/10        +{self["shield"]}s",24,633,352,16);
            if(Button("Recharge",677,24,148))Send("RECHARGE");
            if(Button("TAG",677,184,192,blue)&&!string.IsNullOrEmpty(target))Send("TAG_REQUEST",new{marker=target});
        }
    }
}
