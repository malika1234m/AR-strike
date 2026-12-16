using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Strike.Mobile
{
    public sealed partial class Arena
    {
        string avatar = "orbit";
        JToken page;
        async Task Preferences()
        {
            var data = await session.Rest("players/me");
            haptic = (bool)data["profile"]["haptics"];
            avatar = (string)data["profile"]["avatar"];
        }
        void Settings()
        {
            if(Button(simulation ? "Simulation on" : "Camera mode",190)) simulation=!simulation;
            if(Button(haptic ? "Vibration on" : "Vibration off",255)) haptic=!haptic;
            Text("AVATAR",24,342,352,14,mint);
            var options = new[]{"orbit","nova","comet"};
            for(int i=0;i<options.Length;i++)
            {
                var selected = options[i]==avatar;
                if(Button(options[i].ToUpperInvariant(),377,24+120*i,112,selected?blue:panel))
                    avatar=options[i];
            }
            if(Button("Save settings",490,24,352,mint)) Run(async () =>
            {
                await session.Rest("players/me",new{avatar,haptics=haptic},"PUT");
                screen="Home";notice="";
            });
        }
        void PlayerPage()
        {
            if (page == null) return;
            if (screen=="My stats")
            {
                var stats=page["stats"];
                Text((string)page["username"],24,160,352,24,mint);
                Text($"LEVEL {page["level"]}    /    {stats["xp"]} XP    /    {avatar.ToUpperInvariant()}",24,208,352,16,blue);
                Text($"Matches     {stats["games"]}",24,280);
                Text($"Wins           {stats["wins"]}",24,334);
                Text($"Tags           {stats["tags"]}",24,388);
                Text($"Accuracy    {(float)page["accuracy"]:P0}",24,442);
                return;
            }
            var items=(JArray)page;
            if(items.Count==0){Text("No completed matches yet.",24,184);return;}
            scroll=GUI.BeginScrollView(new Rect(24,155,352,480),scroll,new Rect(0,0,327,items.Count*58));
            int i=0;
            foreach(var entry in items)
            {
                float y=i++*58;
                Box(0,y,327,51,panel);
                if(screen=="Rankings")
                {
                    Text(i.ToString("00")+"   "+(string)entry["username"],10,y+11,225,15);
                    Text(entry["xp"]+" XP",238,y+11,85,15,mint);
                }
                else
                {
                    bool unlocked=(bool)entry["unlocked"];
                    Text((string)entry["name"],10,y+11,200,16);
                    Text(unlocked?"EARNED":"LOCKED",230,y+11,95,14,unlocked?mint:Color.gray);
                }
            }
            GUI.EndScrollView();
        }
    }
}
