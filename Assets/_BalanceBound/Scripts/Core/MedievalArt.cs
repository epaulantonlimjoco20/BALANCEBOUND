using System;
using System.Collections.Generic;
using UnityEngine;

namespace BalanceBound.Core
{
    public sealed class MedievalArt
    {
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public MedievalArt()
        {
            foreach (string sheet in new[] { "Atlas", "NightArena", "SunsetMenu", "Guide" })
                foreach (var sprite in Resources.LoadAll<Sprite>("Medieval/" + sheet)) sprites[sprite.name] = sprite;
        }
        public Sprite this[string name] => sprites.TryGetValue(name, out var sprite) ? sprite : throw new InvalidOperationException("Missing medieval art: " + name + ". Run BalanceBound > Art > Prepare medieval theme.");

        public static SpriteRenderer World(Sprite sprite, Transform parent, string name, Vector2 position, Vector2 size, int order)
        {
            var root = new GameObject(name, typeof(SpriteRenderer));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            root.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
            var renderer = root.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.sortingOrder = order;
            return renderer;
        }
    }
}
