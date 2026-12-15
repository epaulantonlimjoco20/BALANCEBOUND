using UnityEngine;

namespace BalanceBound.UI
{
    /// <summary>Subtle menu-only illustration motion; never drives gameplay physics.</summary>
    public sealed class MenuSeesawPreview : MonoBehaviour
    {
        private RectTransform beam, blue, green, support, canvas;
        private Vector2 blueRest, greenRest;
        public void Configure(RectTransform timber, RectTransform first, RectTransform second, RectTransform stone)
        { beam = timber; blue = first; green = second; support = stone; canvas = (RectTransform)GetComponentInParent<Canvas>().transform; blueRest = first.anchoredPosition; greenRest = second.anchoredPosition; }
        private void Update()
        {
            float tilt = Mathf.Sin(Time.unscaledTime * 0.45f) * 1.1f;
            // Match the bridge surface in the covering background at every aspect.
            float coverHeight = Mathf.Max(canvas.rect.height, canvas.rect.width / (1672f / 941));
            float floor = -0.18f * coverHeight;
            support.anchoredPosition = new Vector2(support.anchoredPosition.x, floor + 44);
            beam.anchoredPosition = new Vector2(beam.anchoredPosition.x, floor + 104);
            blueRest.y = greenRest.y = floor + 167;
            beam.localRotation = Quaternion.Euler(0, 0, tilt);
            float slope = Mathf.Tan(tilt * Mathf.Deg2Rad);
            blue.anchoredPosition = blueRest + Vector2.up * ((blueRest.x - beam.anchoredPosition.x) * slope + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.6f);
            green.anchoredPosition = greenRest + Vector2.up * ((greenRest.x - beam.anchoredPosition.x) * slope + Mathf.Sin(Time.unscaledTime * 2.2f + 1) * 0.6f);
        }
    }
}
