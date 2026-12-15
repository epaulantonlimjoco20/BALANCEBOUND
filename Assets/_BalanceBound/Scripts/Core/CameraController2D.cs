using UnityEngine;

namespace BalanceBound.Core
{
    /// <summary>Keeps the whole arena visible when the desktop window changes shape.</summary>
    [RequireComponent(typeof(Camera)), DisallowMultipleComponent]
    public sealed class CameraController2D : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float minimumVerticalSize = 5.2f;
        [SerializeField, Min(1f)] private float arenaWidth = 18f;
        private Camera view;
        private int lastWidth, lastHeight;

        private void Awake() { view = GetComponent<Camera>(); Refresh(); }
        private void LateUpdate()
        {
            if (Screen.width != lastWidth || Screen.height != lastHeight) Refresh();
        }

        private void Refresh()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            view.orthographic = true;
            float aspect = Mathf.Max(0.1f, (float)lastWidth / Mathf.Max(1, lastHeight));
            view.orthographicSize = Mathf.Max(minimumVerticalSize, arenaWidth / (2f * aspect));
        }
    }
}
