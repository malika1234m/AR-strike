using System.Collections.Generic;
using UnityEngine;

namespace Strike.Mobile
{
    public sealed partial class Arena
    {
        static Color Hex(int n) => new Color32((byte)(n >> 16),(byte)(n >> 8),(byte)n,255);
        static readonly Color ink=Hex(0x060910), panel=Hex(0x101722), surface=Hex(0x182332),
            cyan=Hex(0x00D4FF), red=Hex(0xFF4057), blue=Hex(0x3284FF), mint=Hex(0x21E6A5),
            amber=Hex(0xFFBD45), paper=Hex(0xF5F7FA), muted=Hex(0x8D9BAE);
        Color accent => theme==1?amber:theme==2?mint:cyan;
        Color secondary => contrast?paper:muted;
        float Motion => reduced||battery?0:Time.unscaledTime;
        readonly Dictionary<int,GUIStyle> styles=new Dictionary<int,GUIStyle>();
        GUIStyle Style(int size,bool center=false)
        {
            int px=Mathf.RoundToInt(size*(size<=20?fontScale:1));
            int key=center?-px:px;
            if(!styles.TryGetValue(key,out var style))
            {
                style=new GUIStyle(GUIStyle.none){fontSize=px,fontStyle=FontStyle.Bold,
                    alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft,richText=false,
                    clipping=TextClipping.Clip,wordWrap=false};
                styles[key]=style;
            }
            return style;
        }
        void Box(float x,float y,float w,float h,Color color,float radius=0)
        {
            if(w<=0||h<=0)return;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }
        void Text(string value,float x,float y,float width=352,int size=17,Color? tint=null)
        {
            var style=Style(size);
            style.normal.textColor=tint??paper;
            GUI.Label(new Rect(x,y,width,Mathf.Max(size*1.36f,24)),value??"",style);
        }
        bool Button(string label,float y,float x=24,float w=352,Color? tint=null,bool enabled=true)
        {
            var area=new Rect(x,y,w,48);
            var color=tint??surface;
            bool focus=area.Contains(Event.current.mousePosition)&&enabled;
            Box(x,y+3,w,48,ink,9);
            Box(x,y,w,48,enabled?(focus?Color.Lerp(color,paper,.13f):color):panel,9);
            if(contrast||focus) Box(x+10,y+45,w-20,2,accent);
            var style=Style(w<145?13:15,true);
            style.normal.textColor=!enabled?muted:tint.HasValue&&color!=panel?ink:paper;
            style.active.textColor=style.hover.textColor=style.normal.textColor;
            if(!enabled){GUI.Label(area,label,style);return false;}
            if(!GUI.Button(area,label,style))return false;
            Cue(0); GUI.FocusControl(null);
            return true;
        }
        void Meter(float x,float y,float w,float ratio,Color color)
        {
            Box(x,y,w,6,surface,3);Box(x,y,w*Mathf.Clamp01(ratio),6,color,3);
        }
        void Prism(float x,float y,float radius,Color color)
        {
            var old=GUI.matrix;
            float bob=3*Mathf.Sin(Motion*2);
            GUIUtility.RotateAroundPivot(45+Motion*8,new Vector2(x,y+bob));
            for(int i=0;i<3;i++)
            {
                float r=radius*(1-.29f*i);
                Box(x-r,y+bob-r,2*r,2*r,i==0?color:paper,4);
                Box(x-r+2,y+bob-r+2,2*r-4,2*r-4,i==2?color:ink,4);
                GUIUtility.RotateAroundPivot(12*Mathf.Sin(Motion),new Vector2(x,y+bob));
            }
            GUI.matrix=old;
        }
        void Banner(float y,string eyebrow,string title)
        {
            Box(24,y,352,122,panel,12);
            if(!battery)for(int i=0;i<12;i++) Box(255+9*i,y+12,1,98,surface);
            Text(eyebrow,40,y+18,230,12,accent);
            Text(title,40,y+49,250,24);
            Prism(308,y+60,31,accent);
        }
        string Field(string value,float y,string label,bool hidden=false)
        {
            Text(label,24,y,350,13,accent);
            var area=new Rect(24,y+25,352,46);
            GUI.skin.textField.fontSize=19;
            return hidden?GUI.PasswordField(area,value,'*',128):GUI.TextField(area,value,32);
        }
        float Slider(string name,float value,float y,float min,float max,string suffix="")
        {
            Text(name+"    "+(suffix=="%"?value.ToString("P0"):value.ToString("0")+suffix),24,y,352,14,secondary);
            return GUI.HorizontalSlider(new Rect(24,y+31,352,26),value,min,max);
        }
        readonly AudioClip[] tones=new AudioClip[12];
        // Interaction, countdown, assignment, tag, recharge, shield, out, return, win, loss, achievement, incoming impact.
        void Cue(int id)
        {
            float volume=id==8||id==9?music:effects;
            if(volume<=0||fx==null)return;
            if(!tones[id])
            {
                int[] notes={760,440,550,990,320,660,294,784,523,392,880,205};
                int steps=id==11?2:id>=8?4:id==0?1:2;
                var wave=new float[steps*3200];
                for(int i=0;i<wave.Length;i++){
                    float t=(i%3200)/24000f;
                    float frequency=notes[id]*Mathf.Pow(2,(id==9||id==6?-1:1)*(i/3200)/4f);
                    wave[i]=.14f*Mathf.Sin(6.28318f*frequency*t)*Mathf.Exp(-32*t);
                }
                tones[id]=AudioClip.Create("Prism "+id,wave.Length,1,24000,false);
                tones[id].SetData(wave,0);
            }
            fx.PlayOneShot(tones[id],volume);
        }
    }
}
