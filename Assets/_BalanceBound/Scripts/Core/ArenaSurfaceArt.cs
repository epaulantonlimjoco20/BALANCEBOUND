using System;
using UnityEngine;

namespace BalanceBound.Core
{
    /// <summary>Visual map materials share the same authoritative seesaw physics.</summary>
    public static class ArenaSurfaceArt
    {
        private static readonly Sprite[] beams = new Sprite[MapCatalog.Count];
        private static readonly Sprite[] supports = new Sprite[MapCatalog.Count];

        private static void Load(int map)
        {
            if (map < 0 || map >= MapCatalog.Count) throw new ArgumentOutOfRangeException(nameof(map));
            if (beams[map] != null && supports[map] != null) return;
            foreach (var sprite in Resources.LoadAll<Sprite>("ArenaSurfaces/" + MapCatalog.All[map].Key))
            {
                if (sprite.name == "Beam") beams[map] = sprite;
                if (sprite.name == "Support") supports[map] = sprite;
            }
            if (beams[map] == null || supports[map] == null)
                throw new InvalidOperationException("Missing arena surface sprites for " + MapCatalog.All[map].Name + ". Run BalanceBound > Maps > Prepare arena surfaces.");
        }

        public static Sprite Beam(int map) { Load(map); return beams[map]; }
        public static Sprite Support(int map) { Load(map); return supports[map]; }

        private static void SetWidth(SpriteRenderer renderer, Sprite sprite, float width)
        {
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Simple;
            renderer.color = Color.white;
            float scale = width / sprite.bounds.size.x;
            renderer.transform.localScale = new Vector3(scale, scale, 1);
        }

        public static void SetBeam(SpriteRenderer renderer, int map, float width, float walkingHeight)
        {
            // The imported beam pivot lies on its flat walking edge. Decorative
            // moss, icicles and coral extend below the unchanged collider.
            SetWidth(renderer, Beam(map), width);
            renderer.transform.localPosition = new Vector3(0, walkingHeight, 0);
        }

        public static void SetSupport(SpriteRenderer renderer, int map, float diameter)
        { SetWidth(renderer, Support(map), diameter); }
    }
}
