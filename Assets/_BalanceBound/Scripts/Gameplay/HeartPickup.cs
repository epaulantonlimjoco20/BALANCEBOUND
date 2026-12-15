using BalanceBound.Player;
using UnityEngine;

namespace BalanceBound.Gameplay
{
    public sealed class HeartPickup : MonoBehaviour
    {
        private HeartPickupController owner;
        private Rigidbody2D body;
        public void Configure(HeartPickupController controller, Rigidbody2D physics) { owner = controller; body = physics; }
        public void Spawn(Vector2 position)
        {
            gameObject.SetActive(false);
            transform.SetPositionAndRotation(position, Quaternion.identity);
            body.position = position; body.rotation = 0; body.linearVelocity = Vector2.down * 0.5f;
            body.angularVelocity = 0; body.simulated = true;
            gameObject.SetActive(true);
        }
        private void OnTriggerEnter2D(Collider2D other) { Collect(other); }
        private void OnTriggerStay2D(Collider2D other) { Collect(other); }
        private void Collect(Collider2D other)
        { if (other.TryGetComponent<PlayerRig>(out var player)) owner.TryCollect(this, player); }
    }
}
