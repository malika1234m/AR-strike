using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using Unity.XR.CoreUtils;

namespace Strike.Mobile.Editor
{
    static class Scene
    {
        [MenuItem("AR Strike/Create arena scene")]
        static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var view = new GameObject("Arena").AddComponent<Arena>();
            var session = new GameObject("AR Session").AddComponent<ARSession>();
            session.enabled = false;
            var origin = new GameObject("XR Origin").AddComponent<XROrigin>();
            var offset = new GameObject("Offset");
            offset.transform.SetParent(origin.transform, false);
            origin.CameraFloorOffsetObject = offset;
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.transform.SetParent(offset.transform, false);
            origin.Camera = camera.GetComponent<Camera>();
            var feed = camera.AddComponent<ARCameraManager>();
            var background = camera.AddComponent<ARCameraBackground>();
            feed.enabled = background.enabled = false;
            var fields = new SerializedObject(view);
            fields.FindProperty("ar").objectReferenceValue = session;
            fields.FindProperty("cameraFeed").objectReferenceValue = feed;
            fields.FindProperty("background").objectReferenceValue = background;
            fields.ApplyModifiedPropertiesWithoutUndo();
            Selection.activeObject = view;
            EditorSceneManager.SaveScene(scene, AssetDatabase.GenerateUniqueAssetPath("Assets/Arena.unity"));
        }
    }
}
