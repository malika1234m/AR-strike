using System;
using System.Collections;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace Strike.Mobile
{
    public sealed partial class Arena
    {
        [SerializeField] ARSession ar;
        [SerializeField] ARCameraManager cameraFeed;
        [SerializeField] ARCameraBackground background;
        readonly IPlayerDetectionService detector = new BadgeDetector();
        bool requesting, denied;
        string tracking, detected, badgeKey;
        float nextFrame,deadline;
        Coroutine setup;
        byte[] grayscale;
        Texture2D badge;
        bool CameraReady => cameraFeed != null && cameraFeed.enabled && ARSession.state == ARSessionState.SessionTracking;

        void Badge(string marker)
        {
            if(badgeKey!=marker)
            {
                badgeKey=marker;
                if(badge)Destroy(badge);
                badge=new Texture2D(9,9,TextureFormat.RGB24,false){filterMode=FilterMode.Point};
                int n=BadgeDetector.Alias(marker);
                for(int y=0;y<9;y++)
                for(int x=0;x<9;x++)
                    badge.SetPixel(x,8-y,BadgeDetector.White(n,x-1,y-1)?Color.white:Color.black);
                badge.Apply();
            }
            GUI.DrawTexture(new Rect(143,237,114,114),badge);
            if(GUI.Button(new Rect(143,237,114,114),"",GUIStyle.none))
            {
                var print = new Texture2D(540,540,TextureFormat.RGB24,false);
                for(int y=0;y<540;y++)
                for(int x=0;x<540;x++)print.SetPixel(x,y,badge.GetPixel(x/60,y/60));
                print.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,"badge.png"),print.EncodeToPNG());
                Destroy(print);
                notice="Badge saved in app data.";
            }
        }

        IEnumerator EnableCamera()
        {
            requesting=true;
            tracking="Checking AR support";
            if(ARSession.state==ARSessionState.None)yield return ARSession.CheckAvailability();
            if(ARSession.state==ARSessionState.NeedsInstall)yield return ARSession.Install();
            if(ARSession.state==ARSessionState.Unsupported || ARSession.state==ARSessionState.NeedsInstall)
            {
                denied=true; requesting=false; tracking="AR unavailable. Choose simulation."; yield break;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            const string permission=UnityEngine.Android.Permission.Camera;
            if(!UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission))
            {
                var callbacks=new UnityEngine.Android.PermissionCallbacks();
                bool finished=false;
                callbacks.PermissionGranted+=_=>finished=true;
                callbacks.PermissionDenied+=_=>finished=true;
                UnityEngine.Android.Permission.RequestUserPermission(permission,callbacks);
                yield return new WaitUntil(()=>finished);
            }
            denied=!UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission);
#else
            yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            denied=!Application.HasUserAuthorization(UserAuthorization.WebCam);
#endif
            requesting=false;
            if(denied){tracking="Camera denied. Choose simulation.";yield break;}
            if(!Active||simulation||!Application.isFocused)return;
            deadline=Time.unscaledTime+12; ar.enabled=true;cameraFeed.enabled=true;background.enabled=true;
        }

        void StopCamera()
        {
            if(requesting && setup!=null)StopCoroutine(setup);
            requesting=false;setup=null;
            detected=null;
            if(background)background.enabled=false;
            if(cameraFeed)cameraFeed.enabled=false;
            if(ar)ar.enabled=false;
        }

        void Scan()
        {
            if(!Application.isFocused){StopCamera();return;}
            if(!ar||!cameraFeed||!background){tracking="Camera unavailable. Choose simulation.";return;}
            if((requesting||cameraFeed.enabled&&!CameraReady)&&Time.unscaledTime>deadline)
            {
                StopCamera();denied=true;tracking="AR timed out. Retry or simulate.";return;
            }
            if(!cameraFeed.enabled)
            {
                if(!requesting && !denied){deadline=Time.unscaledTime+30;setup=StartCoroutine(EnableCamera());}
                return;
            }
            if(Time.unscaledTime<nextFrame)return;
            nextFrame=Time.unscaledTime+(battery?.25f:.125f);
            detected=null;tracking="Center a registered badge";
            if(!CameraReady || !cameraFeed.TryAcquireLatestCpuImage(out var frame)){tracking="Tracking lost";return;}
            deadline=Time.unscaledTime+12;
            using(frame)
            {
                var size=new Vector2Int(frame.width/2,frame.height/2);
                var conversion=new XRCpuImage.ConversionParams(frame,TextureFormat.R8) { outputDimensions = size };
                if(!frame.FormatSupported(TextureFormat.R8)){tracking="Grayscale unavailable";return;}
                using var pixels=new NativeArray<byte>(frame.GetConvertedDataSize(conversion),Allocator.Temp);
                frame.Convert(conversion,pixels);
                var players=state["players"].Where(p=>(string)p["id"]!=session.Id && (string)p["state"]=="ACTIVE");
                if(grayscale==null||grayscale.Length!=pixels.Length)grayscale=new byte[pixels.Length];
                pixels.CopyTo(grayscale);
                detected=detector.Observe(grayscale,size.x,size.y,players.Select(p=>(string)p["marker"]),out float confidence);
                if(detected!=null)
                {
                    var seen=players.First(p=>(string)p["marker"]==detected);
                    tracking=$"{seen["team"]}  /  {seen["name"]}   {confidence:P0} contrast";
                }
            }
        }
    }
}
