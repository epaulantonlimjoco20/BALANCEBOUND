using BalanceBound.Animation;
using BalanceBound.Audio;
using BalanceBound.Core;
using BalanceBound.Input;
using BalanceBound.Physics;
using BalanceBound.Player;
using UnityEngine;

namespace BalanceBound.Gameplay
{
    public static class ArenaFactory
    {
        public static SeesawController CreateSeesaw(GameContent content)
        {
            var anchor = new GameObject("Fixed sphere center — static pivot").AddComponent<Rigidbody2D>();
            anchor.bodyType = RigidbodyType2D.Static;
            anchor.position = Vector2.zero;
            var prefab = Resources.Load<GameObject>("Prefabs/SeesawPlank");
            var root = prefab != null ? Object.Instantiate(prefab) : new GameObject("SeesawPlank", typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(HingeJoint2D), typeof(SeesawController));
            root.name = "SeesawPlank";
            root.layer = 7;
            var controller = root.GetComponent<SeesawController>();
            controller.Configure(content.PlankConfig, anchor);
            var medieval = new MedievalArt();
            var plankArt = root.GetComponent<SpriteRenderer>();
            if (plankArt != null)
            {
                plankArt.drawMode = SpriteDrawMode.Sliced;
                plankArt.size = new Vector2(content.PlankConfig.Length, content.PlankConfig.Thickness);
                var edge = root.transform.Find("Top edge");
                if (edge != null)
                {
                    edge.localScale = new Vector3(content.PlankConfig.Length, 0.05f, 1);
                    edge.localPosition = new Vector3(0, content.PlankConfig.Thickness * 0.4f, 0);
                }
            }
            if (root.transform.childCount == 0)
            {
                Quad(content.Pixel, root.transform, "Timber", new Vector2(10.4f, 0.26f), Vector2.zero, new Color(0.78f, 0.57f, 0.33f), 1);
                Quad(content.Pixel, root.transform, "Top edge", new Vector2(10.4f, 0.05f), new Vector2(0, 0.1f), new Color(0.98f, 0.78f, 0.46f), 2);
                for (int i = -4; i <= 4; i++)
                    Quad(content.Pixel, root.transform, "Timber pin", new Vector2(0.035f, 0.075f), new Vector2(i, 0), new Color(0.31f, 0.27f, 0.24f), 3);
            }
            // Presentation follows the existing physics body. Collider and hinge
            // dimensions remain authoritative; the stone is a stationary support.
            if (plankArt != null) plankArt.enabled = false;
            foreach (Transform child in root.transform) child.gameObject.SetActive(false);
            MedievalArt.World(medieval["Timber"], root.transform, "Iron-banded timber", new Vector2(0, -0.07f), new Vector2(content.PlankConfig.Length, 0.45f), 3);
            MedievalArt.World(medieval["StoneBall"], anchor.transform, "Weathered stone support", new Vector2(0, -1.12f), new Vector2(1.8f, 1.8f), 1);
            MedievalArt.World(medieval["MoonStone"], anchor.transform, "Courtyard stonework", new Vector2(0, -2.25f), new Vector2(17, 0.55f), 0);
            var fallZone = new GameObject("Fall zone", typeof(BoxCollider2D));
            fallZone.layer = 8;
            fallZone.transform.position = new Vector3(0, -3.3f);
            var trigger = fallZone.GetComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(30, 0.3f);
            return controller;
        }

        public static PlayerRig CreatePlayer(int index, GameContent content, DevicePairingManager pairing, AudioManager audio)
        {
            var prefab = Resources.Load<GameObject>("Prefabs/Player" + (index + 1));
            var root = prefab != null ? Object.Instantiate(prefab) : CreatePlayerObject("Player " + (index + 1));
            root.name = index == 0 ? "Player 1 — Blue" : "Player 2 — Green";
            root.layer = 6;
            var rig = root.GetComponent<PlayerRig>();
            rig.Initialize(index);
            root.transform.position = rig.Spawn;
            rig.Body.position = rig.Spawn;
            rig.Movement.Configure(content.PlayerConfig);
            rig.Input.Configure(index, content.Input, pairing);
            Animator animator = root.GetComponentInChildren<Animator>();
            if (animator == null)
            {
                var visual = new GameObject("CharacterVisual", typeof(SpriteRenderer), typeof(Animator));
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = Vector3.one * (index == 0 ? 1.15f : 1.07f);
                var renderer = visual.GetComponent<SpriteRenderer>();
                renderer.sprite = content.Character(index, "Idle");
                renderer.sortingOrder = 6;
                animator = visual.GetComponent<Animator>();
                animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("Player" + (index + 1));
            }
            animator.transform.localScale *= content.PlayerConfig.Radius / 0.58f;
            rig.Visuals.Configure(rig, animator, audio);
            rig.Feedback.Configure(rig, audio);
            AddShell(root.transform, index, content.Pixel, content.PlayerConfig.Radius);
            return rig;
        }

        public static GameObject CreatePlayerObject(string name)
        {
            return new GameObject(name, typeof(Rigidbody2D), typeof(CircleCollider2D),
                typeof(PlayerGroundDetector), typeof(PlayerStateController), typeof(PlayerInputHandler),
                typeof(PlayerMovement2D), typeof(PlayerAnimationController), typeof(PlayerFallDetector), typeof(PlayerHealth), typeof(PlayerFeedback2D), typeof(PlayerRig));
        }

        private static void AddShell(Transform root, int player, Sprite pixel, float radius)
        {
            Color color = player == 0 ? new Color(0.32f, 0.8f, 1, 0.8f) : new Color(0.3f, 1, 0.5f, 0.8f);
            // These marks rotate with the physical body while the character counters rotation.
            for (int i = 0; i < 3; i++)
            {
                float angle = (40 + i * 120) * Mathf.Deg2Rad;
                var tick = Quad(pixel, root, "Rolling shell highlight", new Vector2(0.035f, 0.12f),
                    new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius + 0.01f), color, 8);
                tick.transform.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg - 90);
            }
        }

        public static SpriteRenderer Quad(Sprite sprite, Transform parent, string label, Vector2 size, Vector2 position, Color color, int order)
        {
            var child = new GameObject(label, typeof(SpriteRenderer));
            child.layer = 9;
            child.transform.SetParent(parent, false);
            child.transform.localPosition = position;
            child.transform.localScale = new Vector3(size.x, size.y, 1);
            var renderer = child.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
