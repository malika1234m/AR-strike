using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Strike.Mobile
{
    public sealed partial class Arena
    {
        string avatar="orbit",timeline="";
        JToken page,profile;
        bool reduced,battery,contrast,left;
        float fontScale,hudSize,hudAlpha,effects,music;
        int theme,tab;
        static readonly string[] avatars={"orbit","nova","comet"};
        void LoadOptions()
        {
            reduced=PlayerPrefs.GetInt("motion")==1; battery=PlayerPrefs.GetInt("eco")==1;
            left=PlayerPrefs.GetInt("left")==1; contrast=PlayerPrefs.GetInt("contrast")==1;
            fontScale=PlayerPrefs.GetFloat("text",1);hudSize=PlayerPrefs.GetFloat("hud",1);
            hudAlpha=PlayerPrefs.GetFloat("alpha",1);effects=PlayerPrefs.GetFloat("fx",.65f);
            music=PlayerPrefs.GetFloat("music",.5f);theme=PlayerPrefs.GetInt("theme");
            Application.targetFrameRate=battery?30:60;
        }
        void SaveOptions()
        {
            PlayerPrefs.SetInt("motion",reduced?1:0);PlayerPrefs.SetInt("eco",battery?1:0);
            PlayerPrefs.SetInt("left",left?1:0);PlayerPrefs.SetInt("contrast",contrast?1:0);
            PlayerPrefs.SetFloat("text",fontScale);PlayerPrefs.SetFloat("hud",hudSize);
            PlayerPrefs.SetFloat("alpha",hudAlpha);PlayerPrefs.SetFloat("fx",effects);
            PlayerPrefs.SetFloat("music",music);PlayerPrefs.SetInt("theme",theme);
            PlayerPrefs.Save(); LoadOptions();
            Run(async()=>{
                var current=session;
                await current.Rest("players/me",new{avatar,haptics=haptic},"PUT");
                if(current==session&&screen=="Settings"){screen="Home";notice="Settings saved";}
            });
        }
        async Task Preferences()
        {
            var current=session;
            var data=await current.Rest("players/me");
            if(current!=session)return;
            if(profile!=null&&(int)data["level"]>(int)profile["level"]){notice="Level up!";Cue(10);}
            profile=data;
            haptic=(bool)data["profile"]["haptics"];avatar=(string)data["profile"]["avatar"];
        }
        void Home()
        {
            if(profile!=null)
            {
                var stats=profile["stats"];
                int xp=(int)stats["xp"];
                Prism(49,106,15,avatar=="orbit"?accent:avatar=="nova"?red:mint);
                Text((string)profile["username"],84,76,213,18);
                Text("LV "+profile["level"]+"    /    "+xp%250+" OF 250 XP",84,104,213,12,secondary);
                Meter(84,134,188,xp%250/250f,accent);
                if(Button("Profile",84,290,86))Inspect("My stats","players/me");
                Text($"TODAY    {profile["today"]}/1 played      WEEK    {profile["week"]}/5",24,488,352,13,mint);
                Text($"LAST    {profile["last"]}      /     {stats["wins"]} wins",24,517,352,14);
            }
            else if(Button("Refresh player card",83))Run(Preferences);
            Banner(166,"FEATURED    /    PRIVATE","Team arcade");
            if(Button("QUICK PLAY    /    OPEN ROOM",300,24,352,accent))Send("LOBBY_CREATE");
            if(Button("Create custom",360,24,170))screen="Configure";
            if(Button("Join friends",360,206,170))screen="Join";
            if(Button("Training",420,24,170))screen="Practice";
            if(Button("Friends  "+profile?["onlineFriends"],420,206,170))Inspect("Friends","friends");
            if(Button("Rankings",556,24,170))Inspect("Rankings","leaderboards");
            if(Button("Awards  "+profile?["awards"],556,206,170))Inspect("Achievements","achievements");
            if(Button("Match history",615,24,170))Inspect("History","matches/history");
            if(Button("Settings",615,206,170))screen="Settings";
            if(Button("Sign out",678))Run(async()=>{var current=session;await current.Rest("auth/logout",null,"POST");if(session==current)Exit();});
        }
        void Settings()
        {
            if(Button("Display",130,24,112,tab==0?accent:panel))tab=0;
            if(Button("Controls",130,144,112,tab==1?accent:panel))tab=1;
            if(Button("Locker",130,264,112,tab==2?accent:panel))tab=2;
            if(tab==0)
            {
                if(Button(reduced?"Motion reduced":"Motion on",204))reduced=!reduced;
                if(Button(battery?"Eco graphics   /   30 fps":"Full graphics   /   60 fps",262))battery=!battery;
                if(Button(contrast?"High contrast":"Standard contrast",320))contrast=!contrast;
                fontScale=Slider("Text",fontScale,396,.95f,1.16f,"%");
                hudSize=Slider("Reticle size",hudSize,458,.8f,1.3f,"%");
                hudAlpha=Slider("HUD opacity",hudAlpha,520,.7f,1,"%");
            }
            if(tab==1)
            {
                if(Button(left?"Left handed":"Right handed",204))left=!left;
                if(Button(haptic?"Vibration on":"Vibration off",262))haptic=!haptic;
                if(Button(simulation?"Simulation on":"Camera on during play",320))simulation=!simulation;
                effects=Slider("Effects",effects,405,0,1,"%"); music=Slider("Result music",music,484,0,1,"%");
            }
            if(tab==2)
            {
                Banner(208,"PLAYER CARD",avatar.ToUpperInvariant());
                for(int i=0;i<3;i++)
                    if(Button(avatars[i],350,24+120*i,112,avatars[i]==avatar?accent:panel))avatar=avatars[i];
                Text("PRISM AND HUD    /    COSMETIC ONLY",24,445,352,13,secondary);
                if(Button("Ice",490,24,112,cyan))theme=0;
                if(Button("Solar",490,144,112,amber))theme=1;
                if(Button("Jade",490,264,112,mint))theme=2;
            }
            if(Button("Save settings",610,24,352,mint))SaveOptions();
        }
        void PlayerPage()
        {
            if(page==null)return;
            if(screen=="My stats")
            {
                var stats=page["stats"];
                Banner(165,"LEVEL "+page["level"]+"     /     "+avatar,(string)page["username"]);
                Text($"Matches     {stats["games"]}     /     {stats["wins"]} wins",24,340);
                Text($"Tags           {stats["tags"]}",24,394);
                Text($"Accuracy    {(float)page["accuracy"]:P0}",24,448);
                Text($"Total XP     {stats["xp"]}",24,502,352,16,accent);
                if(Button("Customize card",580)){tab=2;screen="Settings";}
                return;
            }
            var items=(JArray)page;
            if(items.Count==0){Text(screen=="Friends"?"Add friends in the room invite panel.":"No matches yet.",24,185,352,14);return;}
            scroll=GUI.BeginScrollView(new Rect(24,150,352,490),scroll,new Rect(0,0,327,items.Count*61));
            int i=0;
            foreach(var entry in items)
            {
                float y=i++*61;Box(0,y,327,54,panel,8);
                if(screen=="Rankings"){
                    Text(i.ToString("00")+"   "+(string)entry["username"],10,y+12,220,15);
                    Text(entry["xp"]+" XP",232,y+12,92,14,mint);
                }else if(screen=="History"){
                    string label=(int?)entry["modeId"] switch {4=>"S&D",5=>"FFA",6=>"Gun",_=>""};
                    string result=(string)entry["team"]=="SOLO"
                        ? $"{entry["eliminations"]} outs   "+((string)entry["soloWinner"]==session.Id?"WIN":"")
                        : $"{entry["team"]}   {entry["red"]} / {entry["blue"]}";
                    Text(label+"  "+result,10,y+12,212,15);
                    Text("+"+entry["xp"]+" XP",230,y+12,94,14,accent);
                }else if(screen=="Friends"){
                    Text((string)entry["username"],8,y+12,183,14);
                    if((bool)entry["incoming"]){
                        if(Button("Accept",y+3,197,120,mint))Friend((string)entry["id"],true);
                    }else Text((bool)entry["pending"]?"Pending":(bool?)entry["online"]==true?"Online":(bool?)entry["online"]==false?"Offline":"Unknown",200,y+12,119,14,accent);
                }else{
                    bool unlocked=(bool)entry["unlocked"];
                    Text((string)entry["name"],10,y+12,204,15);
                    Text(unlocked?"EARNED":"LOCKED",230,y+12,95,14,unlocked?mint:secondary);
                }
            }
            GUI.EndScrollView();
        }
        void Friend(string id,bool accept=false)=>Run(async()=>{
            var current=session;
            await current.Rest("friends/"+id,new{},"POST");
            if(current!=session)return;
            if(accept){var data=await current.Rest("friends");if(current==session)page=data;}
            notice=accept?"Friend added":"Invitation sent";
        });
    }
}

