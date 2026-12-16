using System;
using System.Collections.Generic;
using System.Linq;

namespace Strike.Mobile
{
    public static class ClientRules
    {
        public static bool ValidCode(string code) => code?.Length==8 && code.All(c=>c>='A'&&c<='Z'||c>='2'&&c<='7');
        public static bool CanTag(bool active,string marker,int energy) => active&&energy>0&&BadgeDetector.Alias(marker)>=0;
        public static string Gate(int red,int blue,int waiting)
        {
            if(red==0||blue==0)return "Invite at least one player per team";
            if(Math.Abs(red-blue)>1)return "Switch teams to balance the sides";
            if(waiting>0)return $"Waiting for {waiting} ready confirmation(s)";
            return "Ready for host to start";
        }
    }
    public sealed class SimulationDetector : IPlayerDetectionService
    {
        public string Selection { get; set; }
        public string Observe(byte[] gray,int width,int height,IEnumerable<string> roster,out float confidence)
        {
            bool found=BadgeDetector.Alias(Selection)>=0&&roster!=null&&roster.Count(s=>s==Selection)==1;
            confidence=found?1:0;
            return found?Selection:null;
        }
    }
}
