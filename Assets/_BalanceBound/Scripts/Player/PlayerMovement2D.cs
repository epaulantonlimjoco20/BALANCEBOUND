using System;
using BalanceBound.Input;
using UnityEngine;

namespace BalanceBound.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerGroundDetector), typeof(PlayerStateController))]
    public sealed class PlayerMovement2D : MonoBehaviour
    {
        [SerializeField] private PlayerPhysicsConfig config;
        private Rigidbody2D body;
        private PlayerGroundDetector ground;
        private PlayerStateController state;
        private PlayerInputHandler input;
        private PhysicsMaterial2D ownedMaterial;
        private float lastGrounded = -100, jumpRequestedUntil = -100;
        public Rigidbody2D Body => body;
        public PlayerPhysicsConfig Config => config;
        public float SurfaceGrip { get; set; } = 1;
        public event Action Jumped;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            ground = GetComponent<PlayerGroundDetector>();
            state = GetComponent<PlayerStateController>();
            input = GetComponent<PlayerInputHandler>();
        }

        public void Configure(PlayerPhysicsConfig settings)
        {
            config = settings;
            body.mass = settings.Mass;
            body.gravityScale = 1;
            body.linearDamping = 0.05f;
            body.angularDamping = settings.AngularDamping;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var circle = GetComponent<CircleCollider2D>();
            circle.radius = settings.Radius;
            ownedMaterial = new PhysicsMaterial2D("BalanceBound bubble contact") { friction = settings.Friction, bounciness = 0 };
            circle.sharedMaterial = ownedMaterial;
        }

        private void Update()
        {
            if (input != null && input.ConsumeJump() && state.ControlsEnabled)
                jumpRequestedUntil = Time.time + config.JumpBuffer;
        }

        private void FixedUpdate()
        {
            if (config == null || !body.simulated || !state.ControlsEnabled || state.IsHurt) return;
            float axis = input != null ? input.Move : 0;
            Vector2 tangent = ground.IsGrounded ? new Vector2(ground.Normal.y, -ground.Normal.x) : Vector2.right;
            Vector2 supportVelocity = ground.SurfaceBody != null ? ground.SurfaceBody.GetPointVelocity(body.position) : Vector2.zero;
            float speed = Vector2.Dot(body.linearVelocity - supportVelocity, tangent);
            float target = axis * config.MaximumSpeed;
            float acceleration = (target - speed) * (ground.IsGrounded ? 8f : 2f);
            float limit = ground.IsGrounded ? (Mathf.Abs(axis) < 0.05f ? config.Braking : config.Acceleration) : config.AirAcceleration;
            if (ground.IsGrounded) { acceleration *= SurfaceGrip; limit *= SurfaceGrip; }
            if (ground.IsGrounded)
            {
                // Surface-tangent control preserves normal velocity and compensates
                // gravity along an incline; contact impulses still drive the seesaw.
                acceleration -= Vector2.Dot(Physics2D.gravity * body.gravityScale, tangent);
                lastGrounded = Time.time;
            }
            body.AddForce(tangent * (Mathf.Clamp(acceleration, -limit, limit) * body.mass));
            if (jumpRequestedUntil >= Time.time && Time.time - lastGrounded <= config.CoyoteTime)
            {
                Vector2 direction = config.JumpAlongSurfaceNormal ? ground.Normal : Vector2.up;
                body.AddForce(direction * config.JumpImpulse, ForceMode2D.Impulse);
                // The launch impulse is shared with the contacted dynamic plank.
                if (ground.SurfaceBody != null && ground.SurfaceBody.bodyType == RigidbodyType2D.Dynamic)
                    ground.SurfaceBody.AddForceAtPosition(-direction * config.JumpImpulse, ground.Point, ForceMode2D.Impulse);
                ground.Suppress(0.12f);
                lastGrounded = jumpRequestedUntil = -100;
                Jumped?.Invoke();
            }
            if (!ground.IsGrounded && body.linearVelocity.y > 0 && input != null && !input.JumpHeld)
                body.AddForce(Vector2.down * (body.mass * 10f));
            state.UpdateMotion(ground.IsGrounded, speed);
        }

        public void ResetMovement() { lastGrounded = jumpRequestedUntil = -100; }
        private void OnDestroy() { if (ownedMaterial != null) Destroy(ownedMaterial); }
    }
}
