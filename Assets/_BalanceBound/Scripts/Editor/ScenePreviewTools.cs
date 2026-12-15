using BalanceBound.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Linq;
using UnityEngine.UI;

namespace BalanceBound.Editor
{
    public static class ScenePreviewTools
    {
        public static void VerifyAndCapture()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Preview must be verified outside Play mode.");
            var scene = SceneManager.GetActiveScene();
            var preview = scene.GetRootGameObjects().Select(r => r.GetComponent<ScenePreview>()).First(p => p != null);
            preview.Rebuild();
            var root = preview.PreviewRoot;
            var images = root.GetComponentsInChildren<Image>();
            if (images.Length < 8) throw new System.InvalidOperationException("Full preview UI is missing.");
            if (scene.name == SceneCatalog.MainMenu && root.GetComponentsInChildren<Button>().Length != 5)
                throw new System.InvalidOperationException("Main menu preview must include all five menu actions.");
            var camera = scene.GetRootGameObjects().Select(r => r.GetComponent<Camera>()).First(c => c != null);
            var canvas = root.GetComponentInChildren<Canvas>();
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var target = new RenderTexture(1280, 720, 24);
            var screenshot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                camera.Render(); RenderTexture.active = target;
                screenshot.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); screenshot.Apply();
                Directory.CreateDirectory("Documentation/QA");
                File.WriteAllBytes("Documentation/QA/Editor-NotPlaying.png", screenshot.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget; RenderTexture.active = previousActive;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
                Canvas.ForceUpdateCanvases();
                target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(screenshot);
            }
        }

        [MenuItem("BalanceBound/Refresh saved scene previews")]
        public static void Prepare()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Exit Play mode before saving scene previews.");
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string name in new[] { SceneCatalog.MainMenu, SceneCatalog.PlayerSetup, SceneCatalog.Gameplay })
                {
                    var scene = EditorSceneManager.OpenScene(SceneCatalog.SceneDirectory + name + ".unity", OpenSceneMode.Single);
                    ScenePreview preview = null;
                    foreach (var root in scene.GetRootGameObjects()) if (root.TryGetComponent<ScenePreview>(out var found)) preview = found;
                    if (preview == null)
                    {
                        var root = new GameObject("Scene preview");
                        SceneManager.MoveGameObjectToScene(root, scene);
                        preview = root.AddComponent<ScenePreview>();
                    }
                    preview.gameObject.SetActive(true);
                    preview.Rebuild();
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally { EditorSceneManager.RestoreSceneManagerSetup(previous); }
        }
    }
}
