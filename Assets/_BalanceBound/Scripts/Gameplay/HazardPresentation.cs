using UnityEngine;

namespace BalanceBound.Gameplay
{
    // Flat silhouettes keep textured hazards readable against every arena.
    public static class HazardPresentation
    {
        public static readonly Color Dark = new Color(0.045f, 0.025f, 0.055f, 0.95f);
        public static readonly Color Warning = new Color(1, 0.8f, 0.22f);
        private static Material silhouette;

        public static SpriteRenderer Outline(SpriteRenderer source, string name, float scale, Color tint, int order)
        {
            if (silhouette == null)
                silhouette = new Material(Resources.Load<Shader>("BalanceBoundHazard")) { hideFlags = HideFlags.HideAndDontSave };
            var child = new GameObject(name, typeof(SpriteRenderer));
            child.transform.SetParent(source.transform, false);
            child.transform.localScale = Vector3.one * scale;
            var renderer = child.GetComponent<SpriteRenderer>();
            renderer.sprite = source.sprite; renderer.color = tint;
            renderer.sharedMaterial = silhouette; renderer.sortingOrder = order;
            return renderer;
        }
    }
}
