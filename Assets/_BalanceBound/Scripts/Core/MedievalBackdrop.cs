using UnityEngine;

namespace BalanceBound.Core
{
    [ExecuteAlways, RequireComponent(typeof(SpriteRenderer))]
    public sealed class MedievalBackdrop : MonoBehaviour
    {
        [SerializeField] private Camera sceneCamera;
        private SpriteRenderer artwork;
        private float previousSize, previousAspect;

        public void Configure(Camera camera, Sprite sprite)
        {
            sceneCamera = camera;
            artwork = GetComponent<SpriteRenderer>();
            artwork.sprite = sprite; artwork.sortingOrder = -1000;
            Refresh();
        }
        private void LateUpdate()
        {
            if (sceneCamera == null) return;
            if (artwork == null) artwork = GetComponent<SpriteRenderer>();
            if (previousSize != sceneCamera.orthographicSize || previousAspect != sceneCamera.aspect || transform.position.x != sceneCamera.transform.position.x || transform.position.y != sceneCamera.transform.position.y) Refresh();
        }
        private void Refresh()
        {
            if (sceneCamera == null || artwork == null || artwork.sprite == null) return;
            previousSize = sceneCamera.orthographicSize; previousAspect = sceneCamera.aspect;
            float scale = Mathf.Max(previousSize * 2 / artwork.sprite.bounds.size.y, previousSize * 2 * previousAspect / artwork.sprite.bounds.size.x);
            transform.position = new Vector3(sceneCamera.transform.position.x, sceneCamera.transform.position.y, 2);
            transform.localScale = new Vector3(scale, scale, 1);
        }
    }
}
