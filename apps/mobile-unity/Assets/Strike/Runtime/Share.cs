using UnityEngine;
using Newtonsoft.Json.Linq;

namespace Strike.Mobile
{
    public sealed partial class Arena
    {
        void LoadQr()=>Run(async()=>{
            var current=session;
            string room=current.Code;
            var rows=(JArray)await current.Rest("invitations",new{code=room},"POST");
            if(current!=session||current.Code!=room||rows.Count<21||rows.Count>64)return;
            if(qr)Destroy(qr);
            int n=rows.Count+8;
            qr=new Texture2D(n,n,TextureFormat.RGB24,false){filterMode=FilterMode.Point};
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                bool dark=y>=4&&y<n-4&&x>=4&&x<n-4&&((string)rows[y-4])[x-4]=='1';
                qr.SetPixel(x,n-y-1,dark?Color.black:Color.white);
            }
            qr.Apply();
        });
        void Invitation()
        {
            Text(session.Code,24,93,352,30);
            if(qr)GUI.DrawTexture(new Rect(101,156,198,198),qr);
            else if(!busy&&Button("Retry QR",218))LoadQr();
            if(Button("Share private invitation",380,24,352,accent))Share("arstrike://join/"+session.Code);
            Text("ADD A FRIEND   /   CURRENT ROOM",24,447,352,13,secondary);
            var players=(JArray)state["players"];
            inviteScroll=GUI.BeginScrollView(new Rect(24,482,352,165),inviteScroll,new Rect(0,0,328,(players.Count-1)*54));
            int i=0;
            foreach(var p in players){
                if((string)p["id"]==session.Id)continue;
                if(Button("+   "+p["name"],i++*54,0,328))Friend((string)p["id"]);
            }
            GUI.EndScrollView();
        }
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void StrikeShare(string text);
#endif
        void Share(string value)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try{
                using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent=new AndroidJavaObject("android.content.Intent","android.intent.action.SEND");
                using var type=intent.Call<AndroidJavaObject>("setType","text/plain");
                using var extra=intent.Call<AndroidJavaObject>("putExtra","android.intent.extra.TEXT",value);
                using var chooser=intent.CallStatic<AndroidJavaObject>("createChooser",intent,"AR Strike");
                activity.Call("startActivity",chooser);
                return;
            }catch(AndroidJavaException){notice="Share unavailable. Copied instead.";}
#elif UNITY_IOS && !UNITY_EDITOR
            StrikeShare(value);return;
#endif
            GUIUtility.systemCopyBuffer=value;notice="Copied to clipboard";
        }
    }
}
