using BalanceBound.Animation;
using BalanceBound.Input;
using UnityEngine;

namespace BalanceBound.Player
{
    public sealed class PlayerRig : MonoBehaviour
    {
        public int Index { get; private set; }
        public Rigidbody2D Body { get; private set; }
        public PlayerMovement2D Movement { get; private set; }
        public PlayerGroundDetector Ground { get; private set; }
        public PlayerStateController State { get; private set; }
        public PlayerInputHandler Input { get; private set; }
        public PlayerAnimationController Visuals { get; private set; }
        public PlayerFallDetector Fall { get; private set; }
        public PlayerHealth Health { get; private set; }
        public PlayerFeedback2D Feedback { get; private set; }
        public string DisplayName => Index == 0 ? "PLAYER 1 / BLUE" : "PLAYER 2 / GREEN";
        public Vector2 Spawn => new Vector2(Index == 0 ? -3.2f : 3.2f, 0.76f);

        public void Initialize(int index)
        {
            Index = index;
            Body = GetComponent<Rigidbody2D>();
            Movement = GetComponent<PlayerMovement2D>();
            Ground = GetComponent<PlayerGroundDetector>();
            State = GetComponent<PlayerStateController>();
            Input = GetComponent<PlayerInputHandler>();
            Visuals = GetComponent<PlayerAnimationController>();
            Fall = GetComponent<PlayerFallDetector>();
            Health = GetComponent<PlayerHealth>();
            if (Health == null) Health = gameObject.AddComponent<PlayerHealth>();
            Feedback = GetComponent<PlayerFeedback2D>();
            if (Feedback == null) Feedback = gameObject.AddComponent<PlayerFeedback2D>();
            Health.Configure(this);
        }
    }
}
