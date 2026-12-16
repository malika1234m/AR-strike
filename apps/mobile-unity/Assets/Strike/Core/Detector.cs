using System;
using System.Collections.Generic;

namespace Strike.Mobile
{
    public interface IPlayerDetectionService
    {
        string Observe(byte[] gray, int width, int height, IEnumerable<string> roster, out float confidence);
    }

    // ArUco Original uses five rows of five bits and a one-cell black border.
    // ID is only a visual alias. The network always uses the full session marker.
    public sealed class BadgeDetector : IPlayerDetectionService
    {
        static readonly int[] Rows = { 16, 23, 9, 14 };
        public static int Alias(string marker) => marker?.Length==16 &&
            ulong.TryParse(marker,System.Globalization.NumberStyles.AllowHexSpecifier,
                System.Globalization.CultureInfo.InvariantCulture,out var bits)?(int)((bits>>48)&1023):-1;
        public static bool White(int id, int x, int y)
        {
            if (x < 0 || y < 0 || x > 6 || y > 6) return true;
            if (x == 0 || y == 0 || x == 6 || y == 6) return false;
            return (Rows[(id >> (2*(5-y))) & 3] & (1 << (5-x))) != 0;
        }

        // Find a centered, nearly front-facing square. Require a quiet margin and
        // an exact match in one orientation. Ambiguity always suppresses tagging.
        public string Observe(byte[] gray, int w, int h, IEnumerable<string> roster, out float confidence)
        {
            confidence = 0;
            if (w < 45 || h < 45 || gray == null || roster==null || gray.Length < (long)w*h) return null;
            int cx = w/2, cy = h/2;
            int max = Math.Min(w,h)*4/9;
            int low=255, high=0;
            for(int y=-max;y<max;y+=3)
            for(int x=-max;x<max;x+=3)
            {
                int v = gray[(cy+y)*w+cx+x];
                low=Math.Min(v,low); high=Math.Max(v,high);
            }
            if (high-low < 85) return null;
            int threshold=(low+high)/2;
            bool Light(int x,int y) => gray[y*w+x]>threshold;
            var ids=new Dictionary<int,string>();
            foreach(var key in roster)
            {
                int n=Alias(key); if(n<0)continue;
                ids[n]=ids.ContainsKey(n)?null:key;
            }
            var cells=new bool[49];
            for(int half=max-1;half>=14;half--)
            {
                float step=2f*half/7;
                int edge=(int)(step*.5f);
                if(cx-half-edge<0 || cy-half-edge<0 || cx+half+edge>=w || cy+half+edge>=h) continue;
                if(!Light(cx-half-edge,cy)||!Light(cx+half+edge,cy)||!Light(cx,cy-half-edge)||!Light(cx,cy+half+edge)) continue;
                bool border=true;
                for(int y=0;y<7 && border;y++)
                for(int x=0;x<7;x++)
                {
                    bool white=Light(cx+(int)Math.Round((x-3)*step),cy+(int)Math.Round((y-3)*step));
                    if(white&&(x==0||y==0||x==6||y==6)){border=false;break;}
                    cells[y*7+x]=white;
                }
                if(!border)continue;
                string found=null;
                for(int rotation=0;rotation<4;rotation++)
                {
                    int id=0;
                    for(int y=1;y<=5;y++)
                    {
                        int bits=0;
                        for(int x=1;x<=5;x++)
                        {
                            int i=x,j=y;
                            for(int k=0;k<rotation;k++) (i,j)=(6-j,i);
                            bits=bits*2+(cells[7*j+i]?1:0);
                        }
                        int index=Array.IndexOf(Rows,bits);
                        if(index<0){id=-1;break;}
                        id=id*4+index;
                    }
                    if(id<0 || !ids.TryGetValue(id,out var marker) || marker==null) continue;
                    if(found!=null && found!=marker)return null;
                    found=marker;
                }
                if(found==null)continue;
                confidence=(high-low)/255f;
                return found;
            }
            return null;
        }
    }
}
