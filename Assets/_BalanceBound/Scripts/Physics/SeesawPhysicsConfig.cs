using UnityEngine;

namespace BalanceBound.Physics
{
    [CreateAssetMenu(menuName = "BalanceBound/Seesaw physics")]
    public sealed class SeesawPhysicsConfig : ScriptableObject
    {
        [Header("Plank")]
        [SerializeField, Min(1f)] private float length = 10.4f;
        [SerializeField, Min(0.1f)] private float thickness = 0.26f;
        [SerializeField, Min(0.1f)] private float mass = 7f;
        [SerializeField, Range(5f, 60f)] private float maximumTilt = 35f;
        [SerializeField, Min(0f)] private float angularDamping = 1.2f;
        [SerializeField, Min(0f)] private float linearDamping = 0.05f;
        [SerializeField, Min(0f)] private float gravityScale = 1f;
        [Tooltip("Zero lets the collider calculate inertia.")]
        [SerializeField, Min(0f)] private float inertiaOverride = 0;
        [Header("Contact")]
        [SerializeField, Range(0f, 1f)] private float friction = 0.7f;
        public float Length => length;
        public float Thickness => thickness;
        public float Mass => mass;
        public float MaximumTilt => maximumTilt;
        public float AngularDamping => angularDamping;
        public float LinearDamping => linearDamping;
        public float GravityScale => gravityScale;
        public float InertiaOverride => inertiaOverride;
        public float Friction => friction;
    }
}
