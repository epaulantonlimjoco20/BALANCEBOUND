using UnityEngine;

namespace BalanceBound.Player
{
    [CreateAssetMenu(menuName = "BalanceBound/Shared player physics")]
    public sealed class PlayerPhysicsConfig : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float mass = 1.2f;
        [SerializeField, Min(0.1f)] private float radius = 0.58f;
        [SerializeField, Min(0.1f)] private float maximumSpeed = 3.6f;
        [SerializeField, Min(0.1f)] private float acceleration = 22f;
        [SerializeField, Min(0.1f)] private float braking = 18f;
        [SerializeField, Min(0f)] private float airAcceleration = 6f;
        [SerializeField, Min(0.1f)] private float jumpImpulse = 6.5f;
        [SerializeField, Range(0f, 0.3f)] private float coyoteTime = 0.1f;
        [SerializeField, Range(0f, 0.3f)] private float jumpBuffer = 0.12f;
        [SerializeField, Range(0f, 1f)] private float friction = 0.65f;
        [SerializeField, Min(0f)] private float angularDamping = 1.7f;
        [SerializeField] private bool jumpAlongSurfaceNormal = false;
        public float Mass => mass;
        public float Radius => radius;
        public float MaximumSpeed => maximumSpeed;
        public float Acceleration => acceleration;
        public float Braking => braking;
        public float AirAcceleration => airAcceleration;
        public float JumpImpulse => jumpImpulse;
        public float CoyoteTime => coyoteTime;
        public float JumpBuffer => jumpBuffer;
        public float Friction => friction;
        public float AngularDamping => angularDamping;
        public bool JumpAlongSurfaceNormal => jumpAlongSurfaceNormal;
    }
}
