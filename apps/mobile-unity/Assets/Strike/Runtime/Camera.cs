using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;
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
        [SerializeField] bool useArFoundation;
        readonly BadgeDetector detector = new BadgeDetector();
        readonly List<string> roster = new List<string>(16);
        readonly Aim sight = new Aim();
        bool requesting, denied, streaming, suspended;
        string tracking, badgeKey;
        float nextFrame, deadline;
        Coroutine setup;
        byte[] grayscale;
        Texture2D badge;
        WebCamTexture rear;
        Color32[] pixels;
        CameraLayout layout;
        IReadOnlyList<BadgeReading> visible;
        int imageWidth, imageHeight;
        double lastImage;
        float deadlineImage;
        int newestPreview = -1;
        int scannedPreview = -1;
        bool CameraReady => streaming && !suspended && Application.isFocused && (useArFoundation
            ? cameraFeed && cameraFeed.enabled && ARSession.state == ARSessionState.SessionTracking
            : rear && rear.isPlaying && rear.width > 16 && rear.height > 16);

        void Badge(string marker)
        {
            if (!BadgeDetector.Valid(marker)) { Text("Waiting for a badge",24,240); return; }
            if (badgeKey != marker)
            {
                badgeKey = marker;
                if (badge) Destroy(badge);
                const int n = BadgeDetector.Side;
                badge = new Texture2D(n, n, TextureFormat.RGB24, false) {filterMode=FilterMode.Point};
                ulong payload = ulong.Parse(marker, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                for (int y=0; y<n; y++)
                for (int x=0; x<n; x++)
                    badge.SetPixel(x,n-1-y,BadgeDetector.White(payload,x,y)?Color.white:Color.black);
                badge.Apply();
            }
            var area = new Rect(56,205,288,288);
            GUI.DrawTexture(area,badge);
            if (!GUI.Button(area,"",GUIStyle.none)) return;
            Texture2D print = null;
            try
            {
                const int size = 600;
                var data = new Color32[size * size];
                var cells = badge.GetPixels32();
                for (int y=0;y<size;y++)
                for (int x=0;x<size;x++)
                    data[y*size+x]=cells[(y/50)*BadgeDetector.Side+x/50];
                print = new Texture2D(size,size,TextureFormat.RGB24,false);
                print.SetPixels32(data);
                print.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,"badge.png"),print.EncodeToPNG());
                notice="Saved badge.png in app data";
            }
            catch (Exception) { notice="Save failed. Show this badge instead."; }
            finally { if (print) Destroy(print); }
        }

        bool Permitted()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera);
#else
            return Application.HasUserAuthorization(UserAuthorization.WebCam);
#endif
        }

        IEnumerator EnableCamera()
        {
            requesting = true;
            deadline = Time.unscaledTime + 30;
            tracking = "Allow camera access to scan badges";
            if (!Permitted())
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                var callbacks = new UnityEngine.Android.PermissionCallbacks();
                bool done = false;
                callbacks.PermissionGranted += _ => done=true;
                callbacks.PermissionDenied += _ => done=true;
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera,callbacks);
                yield return new WaitUntil(()=>done);
#else
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
#endif
            }
            if (!Permitted()) { FailCamera("Camera permission required"); yield break; }
            if (useArFoundation)
            {
                tracking = "Checking AR support";
                if (!ar || !cameraFeed || !background) { FailCamera("AR scene incomplete"); yield break; }
                if (ARSession.state == ARSessionState.None) yield return ARSession.CheckAvailability();
                if (ARSession.state == ARSessionState.NeedsInstall) yield return ARSession.Install();
                if (ARSession.state == ARSessionState.Unsupported || ARSession.state == ARSessionState.NeedsInstall)
                { FailCamera("AR unavailable"); yield break; }
            }
            requesting = false;
            if (!Playing || suspended || simulation || !Application.isFocused) yield break;
            tracking = "Starting rear camera";
            deadline = Time.unscaledTime + 10;
            nextFrame = 0;
            try
            {
                if (useArFoundation)
                {
                    cameraFeed.requestedFacingDirection = CameraFacingDirection.World;
                    ar.enabled = cameraFeed.enabled = background.enabled = true;
                }
                else
                {
                    foreach (var device in WebCamTexture.devices)
                    {
                        if (device.isFrontFacing) continue;
                        rear = new WebCamTexture(device.name, 960, 540, 30);
                        rear.Play();
                        break;
                    }
                    if (!rear) FailCamera("No rear camera available");
                }
            }
            catch (Exception) { FailCamera("Camera could not start"); }
        }

        void FailCamera(string message)
        {
            requesting = false;
            StopCamera();
            tracking = message;
            denied = true;
        }

        void ClearSight()
        {
            sight.Reset();
            visible = null;
            lastImage = double.NegativeInfinity;
        }

        void StopCamera()
        {
            if (requesting && setup != null) StopCoroutine(setup);
            requesting = streaming = false;
            setup = null;
            ClearSight();
            if (rear)
            {
                if (rear.isPlaying) rear.Stop();
                Destroy(rear);
                rear = null;
            }
            if (background) background.enabled = false;
            if (cameraFeed) cameraFeed.enabled = false;
            if (ar) ar.enabled = false;
            newestPreview = scannedPreview = -1;
            pixels = null;
            grayscale = null;
        }

        void OnDisable() => StopCamera();

        void Scan()
        {
            // Native permission sheets can temporarily remove focus. No camera
            // has started yet, so let their callbacks finish before retrying.
            if (suspended || !Application.isFocused)
            {
                if (!requesting) StopCamera();
                return;
            }
            if (denied) return;
            float now = Time.unscaledTime;
            if (!requesting && !rear && !(cameraFeed && cameraFeed.enabled))
            {
                setup=StartCoroutine(EnableCamera());
                return;
            }
            if (now > deadline)
            {
                StopCamera();
                denied = true;
                tracking = "Camera timed out";
                return;
            }
            if (requesting) return;
            if (!Permitted()) { FailCamera("Camera permission lost"); return; }
            if (streaming && now > deadlineImage)
            {
                ClearSight();
                streaming = false;
                tracking = "Waiting for a fresh frame";
            }
            if (useArFoundation && ARSession.state != ARSessionState.SessionTracking)
            {
                ClearSight();
                tracking = "Waiting for AR tracking";
                return;
            }
            // Do not keep an old lock through a camera orientation change.
            if (streaming && rear && (((rear.videoRotationAngle % 360)+360)%360!=layout.Turn ||
                rear.videoVerticallyMirrored!=layout.Flipped))
            {
                ClearSight();
                streaming=false;
                nextFrame=0;
            }
            if (rear && rear.didUpdateThisFrame) newestPreview = Time.frameCount;
            if (now < nextFrame) return;
            try
            {
                if (useArFoundation) ReadXR();
                else ReadRear();
            }
            catch (Exception) { FailCamera("Camera frame unavailable"); }
        }

        // The smooth preview can advance between scheduled scans. Verify the latest
        // displayed pixels on release, even when the battery saver is enabled.
        bool VerifyPreview()
        {
            if (!CameraReady || !Permitted()) return false;
            try
            {
                if (useArFoundation) ReadXR();
                else if (newestPreview != scannedPreview) ReadRear();
            }
            catch (Exception) { FailCamera("Camera frame unavailable"); return false; }
            return CameraReady && (useArFoundation || scannedPreview == newestPreview);
        }

        void ReadRear()
        {
            if (!rear || !rear.isPlaying || newestPreview == scannedPreview || rear.width <= 16 || rear.height <= 16) return;
            if (rear.width * (long)rear.height > 4096L * 2160)
            {
                FailCamera("Unsupported camera resolution");
                return;
            }
            var next = new CameraLayout(rear.width,rear.height,rear.videoRotationAngle,rear.videoVerticallyMirrored);
            if (next.Width != layout.Width || next.Height != layout.Height || next.Turn != layout.Turn || next.Flipped != layout.Flipped) ClearSight();
            layout = next;
            int step = Mathf.Max(1,Mathf.CeilToInt(Mathf.Max(layout.Width,layout.Height)/800f));
            Resize(layout.Width / step, layout.Height / step);
            if (pixels == null || pixels.Length != rear.width * rear.height) pixels = new Color32[rear.width * rear.height];
            pixels = rear.GetPixels32(pixels);
            for (int y=0;y<imageHeight;y++)
            for (int x=0;x<imageWidth;x++)
            {
                Color32 p = pixels[layout.Index(x*step+step/2,y*step+step/2)];
                grayscale[y*imageWidth+x] = (byte)((77*p.r + 150*p.g + 29*p.b) >> 8);
            }
            scannedPreview = newestPreview;
            ProcessFrame(scannedPreview);
        }

        void ReadXR()
        {
            if (!cameraFeed.TryAcquireLatestCpuImage(out var frame))
            {
                ClearSight();
                tracking = "Waiting for a camera image";
                return;
            }
            using (frame)
            {
                if (frame.timestamp == lastImage) return;
                if (!frame.FormatSupported(TextureFormat.R8)) { FailCamera("Grayscale unavailable"); return; }
                int step = Mathf.Max(1,Mathf.CeilToInt(Mathf.Max(frame.width,frame.height)/800f));
                Resize(frame.width/step,frame.height/step);
                var conversion=new XRCpuImage.ConversionParams(frame,TextureFormat.R8)
                    {outputDimensions=new Vector2Int(imageWidth,imageHeight)};
                using var raw=new NativeArray<byte>(frame.GetConvertedDataSize(conversion),Allocator.Temp);
                frame.Convert(conversion,raw);
                raw.CopyTo(grayscale);
                ProcessFrame(frame.timestamp);
            }
        }

        void Resize(int width,int height)
        {
            if (width != imageWidth || height != imageHeight) ClearSight();
            imageWidth=width;imageHeight=height;
            if (grayscale==null || grayscale.Length!=width*height) grayscale=new byte[width*height];
        }

        void ProcessFrame(double timestamp)
        {
            lastImage=timestamp;
            float now = Time.unscaledTime;
            deadline = now+4;
            deadlineImage = now+(float)Aim.Lifetime;
            nextFrame = now+(battery?.125f:.065f);
            streaming=true;
            roster.Clear();
            foreach (var player in (JArray)state["players"])
                if (Aim.Eligible(self,player,state["settings"])) roster.Add((string)player["marker"]);
            visible=detector.Scan(grayscale,imageWidth,imageHeight,roster);
            sight.Observe(visible,imageWidth,imageHeight,timestamp,now);
            tracking = visible.Count==0?"Scanning for active badges":sight.Marker==null?
                "Center one badge in the ring":"Hold steady";
        }

        // Draw the preview and the overlays in screen space, before applying safe-area UI scaling.
        void DrawCamera()
        {
            if (!CameraReady || useArFoundation) return;
            float zoom=Mathf.Max(Screen.width/(float)layout.Width,Screen.height/(float)layout.Height);
            var center=new Vector2(Screen.width*.5f,Screen.height*.5f);
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(layout.Turn,center);
            float w=rear.width*zoom,h=rear.height*zoom;
            GUI.DrawTextureWithTexCoords(new Rect(center.x-w/2,center.y-h/2,w,h),rear,
                layout.Flipped?new Rect(0,1,1,-1):new Rect(0,0,1,1));
            GUI.matrix=matrix;
            if (visible==null || Time.unscaledTime>deadlineImage) return;
            foreach (var item in visible)
            {
                float x=center.x+(item.X/imageWidth-.5f)*layout.Width*zoom;
                float y=center.y+(item.Y/imageHeight-.5f)*layout.Height*zoom;
                float r=Mathf.Max(12,item.Radius*zoom*layout.Width/imageWidth);
                var color=item.Marker==sight.Marker && sight.Stable?mint:amber;
                for (int i=-1;i<=1;i+=2)
                for (int j=-1;j<=1;j+=2)
                {
                    Box(x+i*r-(i>0?r*.4f:0),y+j*r,r*.4f,3,color);
                    Box(x+i*r,y+j*r-(j>0?r*.4f:0),3,r*.4f,color);
                }
            }
        }
    }
}
