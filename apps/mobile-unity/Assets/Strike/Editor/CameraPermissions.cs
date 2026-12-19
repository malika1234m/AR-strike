#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

namespace Strike.Mobile.Editor
{
    // A generated project may have permission entries from AR Foundation already.
    // Defer Android's automatic launch prompt to the active match.
    public sealed class CameraPermissions : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            var document = XDocument.Load(manifest);
            XNamespace android = "http://schemas.android.com/apk/res/android";
            var root = document.Root;
            var application = root.Element("application");
            if (!root.Elements("uses-permission").Any(e => (string)e.Attribute(android+"name")=="android.permission.CAMERA"))
                application.AddBeforeSelf(new XElement("uses-permission", new XAttribute(android+"name", "android.permission.CAMERA")));
            const string key = "unityplayer.SkipPermissionsDialog";
            var prompt = application.Elements("meta-data").FirstOrDefault(e => (string)e.Attribute(android+"name")==key);
            if (prompt == null)
            {
                prompt = new XElement("meta-data", new XAttribute(android+"name", key));
                application.Add(prompt);
            }
            prompt.SetAttributeValue(android+"value", "true");
            document.Save(manifest);
        }
    }
}
#elif UNITY_IOS
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Strike.Mobile.Editor
{
    public sealed class CameraPermissions : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.iOS && string.IsNullOrWhiteSpace(PlayerSettings.iOS.cameraUsageDescription))
                PlayerSettings.iOS.cameraUsageDescription =
                    "Show your surroundings and read registered game badges on this phone during play.";
        }
    }
}
#endif
