using System;
using UnityEngine;

namespace BalanceBound.Player
{
    public sealed class PlayerFallDetector : MonoBehaviour
    {
        [SerializeField] private float minimumY = -2.8f;
        [SerializeField] private float maximumX = 7.5f;
        private Rigidbody2D body;
        private PlayerStateController state;
        public bool Armed { get; set; }
        public event Action Fell;

        private void Awake() { body = GetComponent<Rigidbody2D>(); state = GetComponent<PlayerStateController>(); }
        private void FixedUpdate()
        {
            if (Armed && (body.position.y < minimumY || Mathf.Abs(body.position.x) > maximumX)) Fall();
        }
        private void OnTriggerEnter2D(Collider2D other) { if (Armed && other.gameObject.layer == 8) Fall(); }
        public void Fall()
        {
            if (!Armed || state.IsHurt) return;
            Armed = false;
            if (state.EnterHurt()) Fell?.Invoke();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1, 0.35f, 0.4f);
            Gizmos.DrawLine(new Vector3(-maximumX, minimumY), new Vector3(maximumX, minimumY));
        }
    }
}
