using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BalanceBound.Animation;
using BalanceBound.Gameplay;
using BalanceBound.Physics;
using BalanceBound.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BalanceBound.Editor
{
    /// <summary>Native Editor recovery/authoring path for the checked-in generated assets.</summary>
    public static class GeneratedAssetTools
    {
        private const string Root = "Assets/_BalanceBound/";

        [MenuItem("BalanceBound/Refresh player physics prefabs")]
        public static void RefreshPlayerPrefabs()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before saving prefabs.");
            DesktopBuilds.EnsurePresentationShaders();
            for (int player = 1; player <= 2; player++)
            {
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Root + "Animations/Controllers/Resources/Player" + player + ".controller");
                if (controller == null) throw new InvalidOperationException("Missing existing Animator Controller.");
                SavePlayerPrefab(player, controller);
            }
            AssetDatabase.SaveAssets();
            ProjectValidation.ValidateMenu();
        }

        [MenuItem("BalanceBound/Rebuild generated game assets")]
        public static void Rebuild()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before rebuilding assets.");
            CharacterSpriteTools.ReapplyCrops();
            EnsureConfig<SeesawPhysicsConfig>("SeesawPhysics");
            EnsureConfig<PlayerPhysicsConfig>("PlayerPhysics");
            for (int player = 1; player <= 2; player++)
            {
                AnimatorController controller = MakeController(player);
                SavePlayerPrefab(player, controller);
            }
            SavePlankPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ProjectValidation.ValidateMenu();
        }

        private static T EnsureConfig<T>(string name) where T : ScriptableObject
        {
            string path = Root + "Settings/Resources/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var config = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        private static AnimatorController MakeController(int player)
        {
            string controllerPath = Root + "Animations/Controllers/Resources/Player" + player + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.layers = Array.Empty<AnimatorControllerLayer>();
            foreach (var child in AssetDatabase.LoadAllAssetsAtPath(controllerPath))
                if (child != controller) UnityEngine.Object.DestroyImmediate(child, true);
            controller.parameters = Array.Empty<AnimatorControllerParameter>();
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            foreach (var name in new[] { "IsGrounded", "IsJumping", "IsHurt", "IsFalling" })
                controller.AddParameter(name, AnimatorControllerParameterType.Bool);
            controller.AddParameter("LandingTrigger", AnimatorControllerParameterType.Trigger);
            controller.AddLayer("Base Layer");
            var layers = controller.layers;
            layers[0].defaultWeight = 1;
            controller.layers = layers;
            var machine = controller.layers[0].stateMachine;
            var states = new Dictionary<string, AnimatorState>();
            string[] names = { "Idle", "Walk", "Jump", "Land", "Hurt" };
            for (int i = 0; i < names.Length; i++)
            {
                var state = machine.AddState(names[i], new Vector3(230 + i * 180, 120));
                state.motion = MakeClip(player, names[i]);
                states[names[i]] = state;
            }
            machine.defaultState = states["Idle"];
            Transition(machine.AddAnyStateTransition(states["Hurt"]), "IsHurt", AnimatorConditionMode.If);
            var land = machine.AddAnyStateTransition(states["Land"]);
            Transition(land, "LandingTrigger", AnimatorConditionMode.If);
            land.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            land.AddCondition(AnimatorConditionMode.IfNot, 0, "IsHurt");
            var jump = machine.AddAnyStateTransition(states["Jump"]);
            Transition(jump, "IsGrounded", AnimatorConditionMode.IfNot);
            jump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsHurt");
            var walk = states["Idle"].AddTransition(states["Walk"]);
            Transition(walk, "Speed", AnimatorConditionMode.Greater, 0.15f);
            walk.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            Transition(states["Walk"].AddTransition(states["Idle"]), "Speed", AnimatorConditionMode.Less, 0.15f);
            Transition(states["Jump"].AddTransition(states["Land"]), "IsGrounded", AnimatorConditionMode.If);
            var finishLand = states["Land"].AddTransition(states["Idle"]);
            finishLand.hasExitTime = true; finishLand.exitTime = 1; finishLand.duration = 0;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void Transition(AnimatorStateTransition transition, string parameter, AnimatorConditionMode mode, float threshold = 0)
        {
            transition.duration = 0; transition.hasExitTime = false; transition.canTransitionToSelf = false;
            transition.AddCondition(mode, threshold, parameter);
        }

        private static AnimationClip MakeClip(int player, string state)
        {
            string path = Root + "Animations/Player" + player + "/" + state + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) { clip = new AnimationClip { name = state }; AssetDatabase.CreateAsset(clip, path); }
            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip)) AnimationUtility.SetObjectReferenceCurve(clip, binding, null);
            string source = state == "Land" ? "Idle" : state;
            int count = state == "Walk" ? 4 : state == "Jump" || state == "Hurt" ? 5 : 1;
            float fps = state == "Hurt" ? 4.5f : state == "Walk" ? 8 : 10;
            float duration = state == "Idle" ? 0.6f : state == "Land" ? 0.14f : state == "Hurt" ? 1.12f : 0.5f;
            bool loop = state == "Idle" || state == "Walk";
            var sprites = AssetDatabase.LoadAllAssetsAtPath(CharacterSpriteTools.SheetPath).OfType<Sprite>().ToArray();
            var keys = new ObjectReferenceKeyframe[count + 1];
            for (int i = 0; i < count; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites.Single(s => s.name == "Player" + player + "_" + source + "_" + (i + 1).ToString("00")) };
            keys[count] = new ObjectReferenceKeyframe { time = duration, value = keys[loop ? 0 : count - 1].value };
            clip.frameRate = fps;
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static void SavePlayerPrefab(int player, RuntimeAnimatorController controller)
        {
            string path = Root + "Prefabs/Players/Resources/Prefabs/Player" + player + ".prefab";
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            var root = exists ? PrefabUtility.LoadPrefabContents(path) : ArenaFactory.CreatePlayerObject("Player" + player);
            try
            {
                root.layer = 6;
                if (root.GetComponent<PlayerHealth>() == null) root.AddComponent<PlayerHealth>();
                if (root.GetComponent<PlayerFeedback2D>() == null) root.AddComponent<PlayerFeedback2D>();
                var config = EnsureConfig<PlayerPhysicsConfig>("PlayerPhysics");
                root.GetComponent<Rigidbody2D>().mass = config.Mass;
                root.GetComponent<CircleCollider2D>().radius = config.Radius;
                var data = new SerializedObject(root.GetComponent<PlayerMovement2D>());
                data.FindProperty("config").objectReferenceValue = config;
                data.ApplyModifiedPropertiesWithoutUndo();
                var animator = root.GetComponentInChildren<Animator>();
                if (animator == null)
                {
                    var child = new GameObject("CharacterVisual", typeof(SpriteRenderer), typeof(Animator));
                    child.transform.SetParent(root.transform, false);
                    child.transform.localScale = Vector3.one * (player == 1 ? 1.15f : 1.07f);
                    animator = child.GetComponent<Animator>();
                }
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                var renderer = animator.GetComponent<SpriteRenderer>();
                renderer.sprite = AssetDatabase.LoadAllAssetsAtPath(CharacterSpriteTools.SheetPath).OfType<Sprite>().Single(s => s.name == "Player" + player + "_Idle_01");
                renderer.sortingOrder = 6;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { if (exists) PrefabUtility.UnloadPrefabContents(root); else UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void SavePlankPrefab()
        {
            string path = Root + "Prefabs/Environment/Resources/Prefabs/SeesawPlank.prefab";
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            var root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject("SeesawPlank", typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(HingeJoint2D), typeof(SeesawController), typeof(SpriteRenderer));
            try
            {
                root.layer = 7;
                var config = EnsureConfig<SeesawPhysicsConfig>("SeesawPhysics");
                root.GetComponent<Rigidbody2D>().mass = config.Mass;
                root.GetComponent<BoxCollider2D>().size = new Vector2(config.Length, config.Thickness);
                var renderer = root.GetComponent<SpriteRenderer>();
                renderer.sprite = Resources.Load<Sprite>("WhitePixel");
                renderer.drawMode = SpriteDrawMode.Sliced;
                renderer.size = new Vector2(config.Length, config.Thickness);
                renderer.color = new Color(0.78f, 0.57f, 0.33f);
                renderer.sortingOrder = 1;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { if (exists) PrefabUtility.UnloadPrefabContents(root); else UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
