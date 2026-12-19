using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;

namespace Strike.Mobile
{
    // Only the screen changes aim. A nearby badge never pulls the reticle towards it.
    public sealed class Aim
    {
        public const double Lifetime = .22;
        public const double Recovery = .35;
        public string Marker { get; private set; }
        public bool Stable { get; private set; }
        double last, frame = double.NegativeInfinity;

        public void Reset()
        {
            Clear();
            frame = double.NegativeInfinity;
        }

        public void Clear()
        {
            Stable = false;
            Marker = null;
        }

        public void Observe(IReadOnlyList<BadgeReading> badges, int w, int h, double timestamp, double now)
        {
            // A repeated CPU image isn't a second observation.
            if (double.IsNaN(timestamp) || timestamp <= frame)
            {
                if (!Fresh(now) || timestamp < frame) Clear();
                return;
            }
            frame = timestamp;
            string candidate = null;
            for (int i = 0; i < badges.Count; i++)
            {
                var item = badges[i];
                if (!item.Centered(w, h) || !BadgeDetector.Valid(item.Marker)) continue;
                if (candidate != null) { Clear(); return; }
                candidate = item.Marker;
            }
            if (candidate == null) { Clear(); return; }
            Stable = candidate == Marker && Fresh(now);
            Marker = candidate;
            last = now;
        }

        public bool Fresh(double now) => Marker != null && now >= last && now - last <= Lifetime;

        public static bool Solo(string mode) => mode=="FFA" || mode=="GUN";

        public static bool CanPlay(JObject state, JToken self) =>
            (string)state?["phase"]=="IN_PROGRESS" && (bool?)state["paused"]==false &&
            (bool?)state["intermission"]!=true && (string)self?["state"]=="ACTIVE" &&
            (int?)self["health"]>0;

        public static bool Eligible(JToken self, JToken other, JToken settings)
        {
            if (self == null || other == null || settings == null ||
                (string)self["id"] == (string)other["id"] || (string)other["state"] != "ACTIVE" ||
                !((int?)other["health"]>0) || !BadgeDetector.Valid((string)other["marker"])) return false;
            if (Solo((string)settings["mode"]) || (string)self["team"] != (string)other["team"]) return (int?)other["shield"] == 0;
            if ((string)settings["mode"] == "MEDIC") return (int?)other["health"] < 100;
            return (bool?)settings["friendlyFire"] == true && (int?)other["shield"] == 0;
        }

        // Recheck the current authoritative view after scanning and again at input time.
        public JToken Target(JObject state, JToken self, double now)
        {
            if (!Stable || !Fresh(now) || !CanPlay(state,self) || !((int?)self["energy"]>0) ||
                (string)state["operatorId"]==(string)self["id"] || !(state["players"] is JArray players)) return null;
            foreach (var other in players)
                if ((string)other["marker"] == Marker && Eligible(self, other, state["settings"])) return other;
            return null;
        }

        // Only a new server snapshot can trigger incoming hit feedback.
        public static int Damage(JToken before, JToken after)
        {
            if (before == null || after == null || (string)before["id"] != (string)after["id"] ||
                (string)before["state"] != "ACTIVE") return 0;
            return Math.Max(0, (int)before["health"] - (int)after["health"]);
        }
    }

    // Input pixels are Unity's bottom-up texture. Output is the upright preview, top-left origin.
    public readonly struct CameraLayout
    {
        public readonly int Width, Height, Turn;
        readonly int width, height;
        public readonly bool Flipped;
        public CameraLayout(int width, int height, int rotation, bool flipped)
        {
            this.width = width;
            this.height = height;
            Flipped = flipped;
            Turn = ((rotation % 360) + 360) % 360;
            bool swap = Turn == 90 || Turn == 270;
            Width = swap ? height : width;
            Height = swap ? width : height;
        }
        public int Index(int x, int y)
        {
            int u = x, v = y;
            switch (Turn)
            {
                case 90: u = y; v = height - 1 - x; break;
                case 180: u = width - 1 - x; v = height - 1 - y; break;
                case 270: u = width - 1 - y; v = x; break;
            }
            return (Flipped ? v : height - 1 - v) * width + u;
        }
    }
}
