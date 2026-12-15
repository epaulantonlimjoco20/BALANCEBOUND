using System;
using UnityEngine;

namespace BalanceBound.Physics
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(HingeJoint2D))]
    public sealed class SeesawController : MonoBehaviour
    {
        [SerializeField] private SeesawPhysicsConfig config;
        private Rigidbody2D body;
        private HingeJoint2D hinge;
        private PhysicsMaterial2D ownedMaterial;
        private float lastLimitSound = -10;
        private float lastCreak = -10;
        public Rigidbody2D Body => body;
        public HingeJoint2D Hinge => hinge;
        public float Angle => body != null ? Mathf.DeltaAngle(0, body.rotation) : 0;
        public bool JointIntact => hinge != null && hinge.enabled && hinge.connectedBody != null;
        public event Action LimitReached;
        public event Action<float> Creaked;

        public void Configure(SeesawPhysicsConfig settings, Rigidbody2D fixedAnchor)
        {
            config = settings;
            body = GetComponent<Rigidbody2D>();
            hinge = GetComponent<HingeJoint2D>();
            var shape = GetComponent<BoxCollider2D>();
            shape.size = new Vector2(config.Length, config.Thickness);
            shape.edgeRadius = 0.025f;
            ownedMaterial = new PhysicsMaterial2D("BalanceBound plank contact") { friction = config.Friction, bounciness = 0 };
            shape.sharedMaterial = ownedMaterial;
            body.bodyType = RigidbodyType2D.Dynamic;
            body.mass = config.Mass;
            body.gravityScale = config.GravityScale;
            body.linearDamping = config.LinearDamping;
            body.angularDamping = config.AngularDamping;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            if (config.InertiaOverride > 0) body.inertia = config.InertiaOverride;
            hinge.connectedBody = fixedAnchor;
            hinge.autoConfigureConnectedAnchor = false;
            hinge.anchor = Vector2.zero;
            hinge.connectedAnchor = Vector2.zero;
            hinge.enableCollision = false;
            hinge.useLimits = true;
            hinge.limits = new JointAngleLimits2D { min = -config.MaximumTilt, max = config.MaximumTilt };
            hinge.breakForce = Mathf.Infinity;
            hinge.breakTorque = Mathf.Infinity;
        }

        private void FixedUpdate()
        {
            if (config == null || body == null) return;
            if (body.simulated && Mathf.Abs(body.angularVelocity) > 2.5f && Time.time - lastCreak > 0.7f)
            { lastCreak = Time.time; Creaked?.Invoke(Mathf.Clamp01(Mathf.Abs(body.angularVelocity) / 45f)); }
            if (Mathf.Abs(Angle) >= config.MaximumTilt - 0.8f && Mathf.Abs(body.angularVelocity) > 2f && Time.time - lastLimitSound > 0.8f)
            { lastLimitSound = Time.time; LimitReached?.Invoke(); }
        }

        public void ResetBody()
        {
            body.simulated = false;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            body.position = Vector2.zero;
            body.rotation = 0;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0;
            body.totalForce = Vector2.zero;
            body.totalTorque = 0;
            lastLimitSound = -10;
            lastCreak = -10;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(Vector3.zero, 0.12f);
        }

        private void OnDestroy()
        {
            if (ownedMaterial == null) return;
            if (Application.isPlaying) Destroy(ownedMaterial); else DestroyImmediate(ownedMaterial);
        }
    }
}
