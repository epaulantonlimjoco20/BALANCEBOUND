using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BalanceBound.Core;
using BalanceBound.Input;
using BalanceBound.Physics;
using BalanceBound.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BalanceBound.Editor
{
    public static class ProjectValidation
    {
        [MenuItem("BalanceBound/Open Main Menu")]
        public static void OpenMainMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(SceneCatalog.SceneDirectory + "MainMenu.unity");
        }

        [InitializeOnLoadMethod]
        private static void InitialScene()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
                Scene current = SceneManager.GetActiveScene();
                if (current.IsValid() && !current.isDirty && string.IsNullOrEmpty(current.path))
                    EditorSceneManager.OpenScene(SceneCatalog.SceneDirectory + "MainMenu.unity");
            };
        }

        [MenuItem("BalanceBound/Validate complete project")]
        public static void ValidateMenu()
        {
            var report = Validate();
            Directory.CreateDirectory("Documentation");
            File.WriteAllLines("Documentation/EditorValidation.txt", report);
            Debug.Log(string.Join("\n", report));
        }

        public static List<string> Validate()
        {
            var result = new List<string>();
            Require(!EditorApplication.isPlaying, "Exit Play mode before validating imported assets.");
            var content = new GameContent();
            Require(Resources.Load<Font>("Fonts/BalanceText") != null, "Bundled pixel body font is missing.");
            Require(Mathf.Abs(Time.fixedDeltaTime - 1f / 60) < 0.00001f, "Fixed physics timestep is not 60 Hz.");
            Require(Physics2D.gravity == new Vector2(0, -9.81f), "Unexpected gravity.");
            Require(content.PlayerConfig.Mass > 0 && content.PlayerConfig.Radius > 0, "Invalid shared player configuration.");
            Require(content.PlankConfig.MaximumTilt > 0 && content.PlankConfig.MaximumTilt <= 60, "Invalid hinge limits.");
            result.Add("PASS: All resources import; shared physics settings and fixed timestep are valid.");

            var sprites = AssetDatabase.LoadAllAssetsAtPath(CharacterSpriteTools.SheetPath).OfType<Sprite>().ToArray();
            Require(sprites.Length == 30, "Expected 30 supplied character crops.");
            foreach (var slice in CharacterSpriteTools.ReadSlices().frames)
            {
                var sprite = sprites.SingleOrDefault(s => s.name == slice.name);
                Require(sprite != null && sprite.rect == new Rect(slice.x, slice.y, slice.width, slice.height), "Bad source crop " + slice.name);
                Require(Vector2.Distance(sprite.pivot, new Vector2(slice.width * slice.pivotX, slice.height * slice.pivotY)) < 0.1f, "Bad pivot " + slice.name);
            }
            result.Add("PASS: All 30 original sprite crops and bubble-center pivots import correctly.");
            var medieval = new MedievalArt();
            foreach (string name in new[] { "Logo", "Timber", "StoneBall", "Button", "ButtonSelected", "Frame", "TimerFrame", "BlueHeart", "GreenHeart", "Cursor", "NightArena", "SunsetMenu", "MoonStone", "GuideMove", "GuideJump", "GuideLand", "GuideBalance", "GuideFall" })
                Require(medieval[name] != null, "Missing themed sprite " + name);
            Require(Resources.Load<Font>("Fonts/BalancePixel") != null, "Missing bundled pixel font.");
            for (int map = 0; map < MapCatalog.Count; map++)
            {
                Require(MapCatalog.Background(map) != null, "Missing map background " + map);
                Require(ArenaSurfaceArt.Beam(map) != null && ArenaSurfaceArt.Support(map) != null, "Missing arena surface art " + map);
            }
            result.Add("PASS: Original castle and all ten new map backgrounds are available to the player.");

            for (int player = 1; player <= 2; player++)
            {
                var prefab = Resources.Load<GameObject>("Prefabs/Player" + player);
                Require(prefab != null, "Missing player prefab " + player);
                Require(prefab.GetComponent<PlayerMovement2D>() != null && prefab.GetComponent<PlayerInputHandler>() != null &&
                    prefab.GetComponent<PlayerGroundDetector>() != null && prefab.GetComponent<PlayerFallDetector>() != null, "Incomplete player prefab.");
                var other = Resources.Load<GameObject>("Prefabs/Player" + (player == 1 ? 2 : 1));
                Require(Mathf.Abs(prefab.GetComponent<CircleCollider2D>().radius - other.GetComponent<CircleCollider2D>().radius) < 0.0001f, "Player radii must match.");
                Require(Mathf.Abs(prefab.GetComponent<Rigidbody2D>().mass - other.GetComponent<Rigidbody2D>().mass) < 0.0001f, "Player masses must match.");
                var movement = new SerializedObject(prefab.GetComponent<PlayerMovement2D>());
                Require(movement.FindProperty("config").objectReferenceValue == content.PlayerConfig, "Both players must use the same live physics configuration.");
                var controller = Resources.Load<RuntimeAnimatorController>("Player" + player) as AnimatorController;
                Require(controller != null, "Missing Animator Controller " + player);
                foreach (string state in new[] { "Idle", "Walk", "Jump", "Land", "Hurt" })
                    Require(controller.layers[0].stateMachine.states.Any(s => s.state.name == state && s.state.motion != null), "Missing animation state " + state);
                foreach (var clip in controller.animationClips)
                {
                    var curves = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                    Require(curves.Length == 1 && curves[0].propertyName == "m_Sprite", "Clip must animate only the sprite.");
                    Require(AnimationUtility.GetObjectReferenceCurve(clip, curves[0]).All(k => k.value is Sprite), "Missing animation frame in " + clip.name);
                }
                var hurt = controller.layers[0].stateMachine.states.Single(s => s.state.name == "Hurt").state;
                Require(hurt.transitions.Length == 0, "Hurt must not be interrupted by normal state transitions.");
                result.Add("PASS: Player " + player + " prefab, equal physics and all five animation states.");
            }
            var plank = Resources.Load<GameObject>("Prefabs/SeesawPlank");
            Require(plank != null && plank.GetComponent<SeesawController>() != null && plank.GetComponent<HingeJoint2D>() != null, "Missing hinged plank prefab.");
            foreach (string sound in Enum.GetNames(typeof(BalanceBound.Audio.SoundEvent)))
                Require(Resources.Load<AudioClip>("SFX/" + sound) != null, "Missing synthesized sound: " + sound);
            Require(Resources.Load<AudioClip>("SFX/Rolling") != null && Resources.Load<AudioClip>("Music/BalanceLoop") != null, "Missing looping audio.");
            result.Add("PASS: Hinged plank prefab and every sound event have real assets.");

            foreach (string name in new[] { "MainMenu", "PlayerSetup", "Gameplay" })
            {
                string path = SceneCatalog.SceneDirectory + name + ".unity";
                Require(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == path), "Scene missing from build: " + name);
                Scene loaded = SceneManager.GetSceneByPath(path);
                bool existing = loaded.IsValid() && loaded.isLoaded;
                if (!existing) loaded = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var roots = loaded.GetRootGameObjects();
                    Require(roots.SelectMany(r => r.GetComponentsInChildren<GameBootstrap>(true)).Count() == 1, "Missing composition root: " + name);
                    Require(roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Count() == 1, "Camera count: " + name);
                    foreach (var root in roots)
                        foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                        {
                            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) == 0, "Missing script: " + transform.name);
                            var image = transform.GetComponent<SpriteRenderer>();
                            if (image != null) Require(image.sprite != null, "Missing scene sprite: " + transform.name);
                            Require(transform.GetComponent<Rigidbody>() == null && transform.GetComponent<Collider>() == null, "3D physics is prohibited.");
                        }
                }
                finally { if (!existing) EditorSceneManager.CloseScene(loaded, true); }
                result.Add("PASS: " + name + " native scene references.");
            }
            result.Add("Asset validation passed. Execute EditMode physics tests and PlayMode integration tests separately.");
            return result;
        }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
