using System;
using System.Collections.Generic;
using System.Diagnostics;
using Newtonsoft.Json.Linq;
using Strike.Mobile;

internal static class CameraChecks
{
    internal const int W = 480, H = 320;
    const string Key = "1234567890abcdef";
    const string Second = "1234fedcba098765";

    static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }

    static byte[] Background()
    {
        var gray = new byte[W * H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            gray[y * W + x] = (byte)(64 + (x / 34 * 47 + y / 37 * 71) % 144);
        return gray;
    }

    // Inverse project a flat print into a synthetic camera frame. The varying
    // vertical scale exercises foreshortening. Photons and motion blur still need a phone.
    static void Draw(byte[] gray, string key, int cx, int cy, int cell, double angle = 0, double tilt = 0)
    {
        ulong payload = Convert.ToUInt64(key, 16);
        double c = Math.Cos(angle), s = Math.Sin(angle);
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            double dx = x - cx, dy = y - cy;
            double v = (dy * c - dx * s) / cell;
            double u = (dx * c + dy * s) / cell / (1 + v * tilt);
            if (Math.Abs(u) >= 6 || Math.Abs(v) >= 6) continue;
            bool white = BadgeDetector.White(payload, (int)(u + 6), (int)(v + 6));
            gray[y * W + x] = (byte)((white ? 212 : 24) + (x * 31 + y * 17) % 19);
        }
    }

    public static void Run()
    {
        var scanner = new BadgeDetector();
        var keys = new[] { Key, Second };
        var image = Background();
        Draw(image, Key, 105, 100, 9, .38, .016);
        var found = scanner.Scan(image, W, H, keys);
        Check(found.Count == 1 && found[0].Marker == Key && !found[0].Centered(W,H), "off-axis badge");
        Check(scanner.Observe(image, W, H, keys, out _) == null, "off-axis lock");
        Draw(image, Second, W/2, H/2, 8, .78, -.013);
        Check(scanner.Scan(image, W, H, keys).Count == 2, "multiple badges");
        Check(scanner.Observe(image, W, H, keys, out _) == Second, "wrong player selected");
        Check(scanner.Observe(image, W, H, new[]{Key}, out _) == null, "old alias collision");
        Check(scanner.Observe(image, W, H, new[]{Second, Second}, out _) == null, "duplicate registration");
        Check(scanner.Scan(image, int.MaxValue, H, keys).Count == 0, "invalid frame size");
        Check(scanner.Scan(new byte[W*H], W, H, keys).Count == 0, "blank frame");
        for (int i=0;i<24;i++)
        {
            var rotated=Background();
            Draw(rotated,Key,W/2,H/2,9,i*Math.PI/12,.014);
            Check(scanner.Observe(rotated,W,H,keys,out _)==Key,"tilt and rotation "+i);
        }
        var partlyHidden=Background();
        Draw(partlyHidden,Key,W/2,H/2,9);
        for(int y=115;y<205;y++) Array.Fill(partlyHidden,(byte)128,y*W+200,36);
        Check(scanner.Observe(partlyHidden,W,H,keys,out _)==null,"occluded badge");
        var low=Background();
        Draw(low,Key,W/2,H/2,8);
        for(int i=0;i<low.Length;i++)low[i]=(byte)(100+low[i]/8);
        Check(scanner.Observe(low,W,H,keys,out _)==null,"low contrast");
        var ready = new Aim();
        var sights = scanner.Scan(image,W,H,keys);
        ready.Observe(sights,W,H,11,1);
        ready.Observe(sights,W,H,11,1.01);
        Check(!ready.Stable,"same image counted twice");
        ready.Observe(sights,W,H,12,1.08);
        Check(ready.Stable && ready.Fresh(1.09) && !ready.Fresh(1.31),"freshness");
        ready.Observe(Array.Empty<BadgeReading>(),W,H,13,1.10);
        Check(!ready.Stable && ready.Marker==null,"lost target");
        ready.Observe(new[]{new BadgeReading(Key,240,160,50,.9f),new BadgeReading(Second,240,160,50,.9f)},W,H,14,1.19);
        Check(ready.Marker==null,"ambiguous center");
        var self=new JObject {["id"]="a", ["team"]="RED", ["state"]="ACTIVE",["health"]=100,["energy"]=10};
        var other=new JObject {["id"]="b", ["marker"]=Second, ["team"]="BLUE", ["state"]="ACTIVE",["shield"]=0,["health"]=75};
        var settings=new JObject {["mode"]="TDM"};
        var state=new JObject {["phase"]="IN_PROGRESS",["paused"]=false,["settings"]=settings,["players"]=new JArray(self,other)};
        ready.Observe(sights,W,H,15,2);
        ready.Observe(sights,W,H,16,2.1);
        Check(ready.Target(state,self,2.1)==other,"expected active opponent");
        void Blocked(JToken item,string field,JToken changed)
        {
            var original=item[field];
            item[field]=changed;
            Check(ready.Target(state,self,2.1)==null,"late change "+field);
            item[field]=original;
        }
        Blocked(state,"intermission",true);Blocked(state,"operatorId","a");
        Blocked(self,"health",0);Blocked(other,"health",0);
        foreach(string mode in new[]{"FFA","GUN"})
        {
            settings["mode"]=mode;
            other["team"]=self["team"]="SOLO";
            Check(ready.Target(state,self,2.1)==other,"solo badge rejected");
            Blocked(other,"shield",1);
        }
        settings["mode"]="SND";
        self["team"]="RED";
        other["team"]="BLUE";
        foreach(string inactive in new[]{"ELIMINATED","RESPAWNING","SPECTATING","DISCONNECTED"})
        {
            self["state"]=inactive;
            Check(!Aim.CanPlay(state,self) && ready.Target(state,self,2.1)==null,"camera allowed while "+inactive);
        }
        self["state"]="ACTIVE";
        state["intermission"]=true;
        Check(!Aim.CanPlay(state,self),"round break left camera running");
        state["intermission"]=false;
        Check(Aim.CanPlay(state,self),"fresh round blocked camera");
        settings["mode"]="TDM";
        Blocked(other,"team","RED");Blocked(other,"state","ELIMINATED");Blocked(other,"shield",2);
        Blocked(other,"marker",Key);Blocked(self,"state","RESPAWNING");Blocked(self,"energy",0);
        Blocked(state,"paused",true);Blocked(state,"phase","COMPLETED");
        other["team"]="RED";
        settings["friendlyFire"]=true;
        Check(ready.Target(state,self,2.1)==other,"enabled friendly fire");
        Blocked(other,"shield",2);
        settings["friendlyFire"]=false;
        settings["mode"]="MEDIC";
        Check(ready.Target(state,self,2.1)==other,"medic support");
        Blocked(other,"health",100);
        ready.Observe(new[]{new BadgeReading(Key,240,160,50,.9f)},W,H,17,2.13);
        Check(!ready.Stable && ready.Target(state,self,2.13)==null,"changed target on tap");
        ready.Reset();
        ready.Observe(sights,W,H,0,2.30);
        Check(!ready.Stable && ready.Target(state,self,2.30)==null,"paused lock survived camera restart");
        ready.Observe(sights,W,H,1,2.40);
        Check(ready.Target(state,self,2.40)==other,"new camera stream failed to acquire");
        ready.Clear();
        Check(ready.Target(state,self,2.41)==null,"pause cleared lock");
        Console.WriteLine("PASS · multiple, tilted, rotated, unknown, obscured and low-contrast prints, stale images and eligibility");

        // Six texels in Unity's bottom-up order.
        int[][] upright = {new[]{3,4,5,0,1,2},new[]{0,3,1,4,2,5},new[]{2,1,0,5,4,3},new[]{5,2,4,1,3,0}};
        for(int i=0;i<4;i++)
        foreach(bool flip in new[]{false,true})
        {
            var layout=new CameraLayout(3,2,i*90,flip);
            for(int j=0;j<6;j++)
            {
                int expected=upright[i][j];
                if(flip)expected=(expected+3)%6;
                Check(layout.Index(j%layout.Width,j/layout.Width)==expected,"preview orientation");
            }
        }
        Console.WriteLine("PASS · four camera orientations with and without vertical reflection");
        var timer=Stopwatch.StartNew();
        for(int i=0;i<100;i++) scanner.Scan(image,W,H,keys);
        Console.WriteLine($"Synthetic 480x320, two prints, 100 scans in {timer.ElapsedMilliseconds} ms");
    }

    public static string Acquire(JObject state, string shooter, string target, string distractor = null)
    {
        JToken self = null;
        var roster = new List<string>();
        foreach (var p in state["players"]) if ((string)p["id"] == shooter) self = p;
        foreach (var p in state["players"]) if (Aim.Eligible(self,p,state["settings"])) roster.Add((string)p["marker"]);
        var image = Background();
        var scanner = new BadgeDetector();
        var sight = new Aim();
        if (distractor != null) Draw(image,distractor,92,96,8,.1);
        Draw(image,target,385,172,8,.39);
        sight.Observe(scanner.Scan(image,W,H,roster),W,H,1,0);
        Check(sight.Marker == null, "off-center target acquired");
        for (int i=0;i<2;i++)
        {
            image=Background();
            if (distractor != null) Draw(image,distractor,92,96,8,.1);
            Draw(image,target,W/2+i,H/2,8,.39,.011);
            sight.Observe(scanner.Scan(image,W,H,roster),W,H,2+i,.08*(i+1));
        }
        var selected=(string)sight.Target(state,self,.17)?["marker"];
        Check(selected==target,"no stable selection from live room");
        return selected;
    }
}
