using System;
using UnityEngine;

namespace BalanceBound.Player
{
    [DefaultExecutionOrder(-60), RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class PlayerGroundDetector : MonoBehaviour
    {
        [SerializeField, Range(0.1f, 1f)] private float minimumNormalY = 0.55f;
        [SerializeField, Range(0.02f, 0.2f)] private float probeDistance = 0.09f;
        private Rigidbody2D body;
        private CircleCollider2D circle;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[4];
        private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
        private ContactFilter2D filter;
        private float suppressedUntil;
        private float lastDownwardSpeed;
        public bool IsGrounded { get; private set; }
        public Vector2 Normal { get; private set; } = Vector2.up;
        public Vector2 Point { get; private set; }
        public Rigidbody2D SurfaceBody { get; private set; }
        public bool OnPlank => SurfaceBody != null && SurfaceBody.GetComponent<BalanceBound.Physics.SeesawController>() != null;
        public event Action<float> Landed;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            circle = GetComponent<CircleCollider2D>();
            filter = new ContactFilter2D { useLayerMask = true, layerMask = (1 << 7) | 1, useTriggers = false };
        }

        private void FixedUpdate() { Probe(); }

        public void Probe()
        {
            bool previous = IsGrounded;
            IsGrounded = false;
            SurfaceBody = null;
            Normal = Vector2.up;
            if (body == null || !body.simulated || Time.time < suppressedUntil) return;
            int touching = body.GetContacts(filter, contacts);
            for (int i = 0; i < touching; i++)
            {
                var contact = contacts[i];
                Vector2 normal = contact.normal;
                if (Vector2.Dot(normal, body.position - contact.point) < 0) normal = -normal;
                if (normal.y < minimumNormalY) continue;
                Collider2D surface = contact.collider == circle ? contact.otherCollider : contact.collider;
                if (surface == null) continue;
                IsGrounded = true; Normal = normal; Point = contact.point; SurfaceBody = surface.attachedRigidbody;
                break;
            }
            int count = IsGrounded ? 0 : Physics2D.CircleCast(body.position + circle.offset, circle.radius * 0.95f,
                Vector2.down, filter, hits, probeDistance + circle.radius * 0.05f);
            for (int i = 0; i < count; i++)
            {
                // Start-overlap casts synthesize an upward normal even at a side.
                // Actual contact normals above handle those cases correctly.
                if (hits[i].collider == null || hits[i].distance <= 0.00001f || hits[i].normal.y < minimumNormalY) continue;
                // A rising bubble must separate from its launch surface.
                Vector2 surfaceVelocity = hits[i].rigidbody != null ? hits[i].rigidbody.GetPointVelocity(body.position) : Vector2.zero;
                if (Vector2.Dot(body.linearVelocity - surfaceVelocity, hits[i].normal) > 1.2f) continue;
                IsGrounded = true;
                Normal = hits[i].normal;
                Point = hits[i].point;
                SurfaceBody = hits[i].rigidbody;
                break;
            }
            if (IsGrounded && !previous) Landed?.Invoke(lastDownwardSpeed);
            if (!IsGrounded) lastDownwardSpeed = Mathf.Max(0, -body.linearVelocity.y);
        }

        public void Suppress(float seconds)
        { suppressedUntil = Time.time + seconds; IsGrounded = false; SurfaceBody = null; }
        public void ResetProbe()
        { suppressedUntil = 0; lastDownwardSpeed = 0; IsGrounded = false; SurfaceBody = null; Normal = Vector2.up; }

        private void OnDrawGizmosSelected()
        {
            var shape = GetComponent<CircleCollider2D>();
            if (shape == null) return;
            Gizmos.color = IsGrounded ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(transform.position, shape.radius);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.down * (shape.radius + probeDistance));
            if (IsGrounded) Gizmos.DrawLine(Point, Point + Normal * 0.7f);
        }
    }
}
