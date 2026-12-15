using System;
using System.Collections.Generic;
using BalanceBound.Physics;
using BalanceBound.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BalanceBound.Core
{
    /// <summary>Loads the project's authored resources once for each scene.</summary>
    public sealed class GameContent
    {
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public InputActionAsset Input { get; }
        public SeesawPhysicsConfig PlankConfig { get; }
        public PlayerPhysicsConfig PlayerConfig { get; }
        public Sprite Pixel { get; }
        public Sprite Sphere { get; }

        public GameContent()
        {
            foreach (var sprite in Resources.LoadAll<Sprite>("CHARACTERS")) sprites[sprite.name] = sprite;
            Input = Resources.Load<InputActionAsset>("BalanceBound");
            PlankConfig = Resources.Load<SeesawPhysicsConfig>("SeesawPhysics");
            PlayerConfig = Resources.Load<PlayerPhysicsConfig>("PlayerPhysics");
            Pixel = Resources.Load<Sprite>("WhitePixel");
            Sphere = Resources.Load<Sprite>("PivotSphere");
            if (sprites.Count != 30 || Input == null || PlankConfig == null || PlayerConfig == null || Pixel == null || Sphere == null)
                throw new InvalidOperationException("BalanceBound content is incomplete. Run BalanceBound > Rebuild generated game assets in the Editor.");
        }

        public Sprite Character(int player, string state, int frame = 1)
        { return sprites["Player" + (player + 1) + "_" + state + "_" + frame.ToString("00")]; }
    }
}
