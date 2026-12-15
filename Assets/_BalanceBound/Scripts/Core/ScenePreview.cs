using UnityEngine;
#if UNITY_EDITOR
using BalanceBound.Gameplay;
using BalanceBound.Input;
using BalanceBound.UI;
using UnityEditor;
using UnityEngine.SceneManagement;
#endif

namespace BalanceBound.Core
{
    [ExecuteAlways]
    public sealed class ScenePreview : MonoBehaviour
    {
#if UNITY_EDITOR
        private GameObject preview;
        public GameObject PreviewRoot => preview;
        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += PlayChanged;
            EditorApplication.delayCall += Rebuild;
        }
        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= PlayChanged;
            EditorApplication.delayCall -= Rebuild;
            Clear();
        }
        private void PlayChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode) Clear();
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Rebuild;
        }
        private void Clear()
        {
            if (preview != null) DestroyImmediate(preview);
            preview = null;
        }
        public void Rebuild()
        {
            if (this == null || EditorApplication.isPlayingOrWillChangePlaymode || gameObject.scene != SceneManager.GetActiveScene()) return;
            Clear();
            preview = new GameObject("Editor game preview");
            SceneManager.MoveGameObjectToScene(preview, gameObject.scene);
            preview.hideFlags = HideFlags.HideAndDontSave;
            var content = new GameContent();
            var devices = preview.AddComponent<DevicePairingManager>();
            var ui = preview.AddComponent<UIManager>();
            ui.Configure(content, devices, null, null);
            if (gameObject.scene.name == SceneCatalog.Gameplay)
            {
                var art = new MedievalArt();
                var backdrop = new GameObject("Arena background preview", typeof(SpriteRenderer), typeof(MedievalBackdrop));
                backdrop.transform.SetParent(preview.transform, false);
                backdrop.GetComponent<MedievalBackdrop>().Configure(Camera.main, MapCatalog.Background(SessionSettings.ActiveMap));
                backdrop.GetComponent<SpriteRenderer>().sortingOrder = -999;
                backdrop.GetComponent<SpriteRenderer>().color = SessionSettings.ActiveMap == 0 ? Color.white : new Color(0.85f, 0.87f, 0.92f);
                var beam = MedievalArt.World(ArenaSurfaceArt.Beam(SessionSettings.ActiveMap), preview.transform, "Plank preview", Vector2.zero, Vector2.one, 3);
                ArenaSurfaceArt.SetBeam(beam, SessionSettings.ActiveMap, content.PlankConfig.Length, content.PlankConfig.Thickness * 0.5f);
                var support = MedievalArt.World(ArenaSurfaceArt.Support(SessionSettings.ActiveMap), preview.transform, "Support preview", new Vector2(0, -1.12f), Vector2.one, 1);
                ArenaSurfaceArt.SetSupport(support, SessionSettings.ActiveMap, 1.8f);
                if (SessionSettings.ActiveMap == 0)
                    MedievalArt.World(art["MoonStone"], preview.transform, "Arena preview", new Vector2(0, -2.25f), new Vector2(17, 0.55f), 0);
                for (int i = 0; i < 2; i++)
                    MedievalArt.World(content.Character(i, "Idle"), preview.transform, "Player preview " + i, new Vector2(i == 0 ? -3.2f : 3.2f, 0.76f), new Vector2(1.2f, 1.2f), 6).flipX = i == 1;
                ui.ShowHUD();
            }
            else if (gameObject.scene.name == SceneCatalog.PlayerSetup) ui.ShowSetup();
            else ui.ShowMainMenu();
            foreach (var child in preview.GetComponentsInChildren<Transform>(true)) child.gameObject.hideFlags = HideFlags.HideAndDontSave;
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
#endif
    }
}
