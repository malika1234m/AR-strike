using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Strike.Mobile
{
    public sealed partial class Arena
    {
        static readonly string[] choices={"TDM","SND","FFA","GUN","MEDIC","ENERGY"};
        static string Title(string value)=>value switch {
            "SND"=>"Search & Destroy", "FFA"=>"Free-for-All", "GUN"=>"Gun Game",
            "MEDIC"=>"Medic", "ENERGY"=>"Energy Hunt", _=>"Team Deathmatch"
        };
        static string Objective(string value)=>value switch {
            "SND"=>"Plant or defuse at A or B. One life per round.",
            "FFA"=>"Every other player is a rival. Score solo.",
            "GUN"=>"Get one elimination with each of 5 emitters.",
            "MEDIC"=>"Tag rivals or restore a teammate's HP",
            "ENERGY"=>"Collect team tokens every 10 seconds",
            _=>"Score a team point for each elimination"
        };
        static string Clock(int time)=>$"{time/60:00}:{time%60:00}";
        int Round => (int?)state?["round"]??0;
        void Configure(bool editing)
        {
            if(editing)Text("Match rules",24,74,352,25);
            for(int i=0;i<choices.Length;i++)
            {
                var id=choices[i];
                if(Button(Title(id),122+(i/2)*55,24+(i%2)*181,171,mode==id?accent:panel) && mode!=id)
                {
                    mode=id;
                    seconds=id=="SND"?90:600;
                    score=id switch {"SND"=>4,"GUN"=>5,"FFA"=>10,_=>30};
                }
            }
            bool search=mode=="SND";
            Text(Objective(mode),24,289,352,13,mint);
            capacity=Mathf.RoundToInt(Slider("Players",capacity,320,editing?Mathf.Max(2,state["players"].Count()):2,16));
            if(search)seconds=15*Mathf.RoundToInt(Slider("Round time",seconds,383,30,180,"s")/15f);
            else seconds=60*Mathf.RoundToInt(Slider("Minutes",seconds/60f,383,1,30));
            if(mode=="GUN")Text("Pulse   /   Ripple   /   Prism   /   Nova   /   Spark",24,456,352,13,accent);
            else score=Mathf.RoundToInt(Slider(search?"Rounds to win":mode=="FFA"?"Eliminations to win":"Points to win",score,446,1,search?7:50));
            if(search)Text("Camera off until the next round",24,525,352,15,amber);
            else respawn=10*Mathf.RoundToInt(Slider("Camera off after elimination",respawn,509,10,180,"s")/10f);
            if(!search && respawn>=seconds)Text("Eliminated players will sit out this match.",24,560,352,13,amber);
            if(Button(editing?"Apply and reset readiness":"Open private lobby",590,24,352,mint,!busy))
            {
                overlay="";
                Send(editing?"CONFIGURE":"LOBBY_CREATE",new{settings=new{capacity,seconds,limit=score,mode,respawnSeconds=search?0:respawn}});
            }
        }

        string Goal(string kind,string team)
        {
            if(kind=="GUN")return $"Stage {(int)self["eliminations"]+1}/5    {self["blaster"]}    {self["damage"]} HP per hit";
            if(kind!="SND")return Objective(kind);
            string site=(string)state["plantedSite"];
            if((string)state["operatorId"]!="")
                return $"{(site==""?"Planting":"Defusing")} {state["actionSite"]}    /    {state["actionRemaining"]} s";
            bool attack=team==(string)state["attackers"];
            if(site=="")return attack?"Attack   /   Plant at A or B":"Defend   /   Protect both sites";
            return (attack?"Hold site ":"Defuse at ")+site+"    /    "+state["remaining"]+" s left";
        }

        void SiteControls(string team, bool enabled)
        {
            if(Operating)
            {
                if(Button("Cancel   /   "+state["actionRemaining"]+" s",516,24,352,amber,!busy))
                    Send("CANCEL_OBJECTIVE",new{round=Round});
                return;
            }
            if((string)state["operatorId"]!="")return;
            bool attack=team==(string)state["attackers"];
            string site=(string)state["plantedSite"];
            enabled &= (int)state["remaining"]>(attack?3:4);
            if(site=="" && attack)
            {
                if(Button("Plant A   /   3 s",516,24,170,accent,enabled))Send("PLANT",new{site="A",round=Round});
                if(Button("Plant B   /   3 s",516,206,170,accent,enabled))Send("PLANT",new{site="B",round=Round});
            }
            if(site!="" && !attack && Button("Defuse "+site+"   /   4 s",516,24,352,mint,enabled))
                Send("DEFUSE",new{site,round=Round});
        }

        void SoloRoster(JToken players)
        {
            Box(24,163,352,204,panel,9);
            Text("SOLO    /    "+players.Count()+" PLAYERS",34,167,326,14,accent);
            rosterScroll=GUI.BeginScrollView(new Rect(24,197,352,166),rosterScroll,new Rect(0,0,330,players.Count()*24));
            int i=0;
            foreach(var p in players)
            {
                bool host=(string)p["id"]==(string)state["host"];
                string status=(string)p["state"];
                Text((host?"H   ":"·   ")+(string)p["name"],10,i*24,170,13);
                Text(status,185,i*24,145,12,status=="READY"?mint:secondary);
                i++;
            }
            GUI.EndScrollView();
            Text("H Host    /    Every other player is a rival",24,372,352,12,secondary);
        }

        void SoloScores()
        {
            int i=0;
            var players=state["players"].OrderByDescending(p=>(int)p["eliminations"]).ThenByDescending(p=>(int)p["tags"]);
            rosterScroll=GUI.BeginScrollView(new Rect(24,270,352,225),rosterScroll,new Rect(0,0,330,players.Count()*36));
            foreach(var p in players)
            {
                var tint=(string)p["id"]==session.Id?mint:paper;
                Text((string)p["name"],8,i*36,185,15,tint);
                Text(p["eliminations"]+" outs",207,i*36,115,15,tint);
                i++;
            }
            GUI.EndScrollView();
        }
    }
}
