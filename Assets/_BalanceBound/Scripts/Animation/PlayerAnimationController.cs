using BalanceBound.Audio;
using BalanceBound.Player;
using UnityEngine;

namespace BalanceBound.Animation
{
    public sealed class PlayerAnimationController : MonoBehaviour
    {
        private PlayerRig player;
        private Animator animator;
        private Transform visual;
        private Vector3 visualScale;
        private SpriteRenderer sprite;
        private AudioManager audioManager;
        private float landingUntil;
        private readonly int speedId = Animator.StringToHash("Speed");
        private readonly int groundedId = Animator.StringToHash("IsGrounded");
        private readonly int hurtId = Animator.StringToHash("IsHurt");
        private readonly int jumpingId = Animator.StringToHash("IsJumping");
        private readonly int fallingId = Animator.StringToHash("IsFalling");

        public void Configure(PlayerRig rig, Animator target, AudioManager audio)
        {
            player = rig;
            animator = target;
            visual = target.transform;
            sprite = target.GetComponent<SpriteRenderer>();
            sprite.flipX = player.Index == 1;
            visualScale = visual.localScale;
            audioManager = audio;
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            player.Movement.Jumped += Jumped;
            player.Ground.Landed += Landed;
            player.State.Hurt += Hurt;
        }

        private void Jumped() { if (audioManager != null) audioManager.Play(SoundEvent.Jump, 0.7f, player.Index == 0 ? 1.06f : 0.95f, player.Index); }
        private void Hurt() { if (audioManager != null) audioManager.Play(SoundEvent.Hurt, 0.85f, player.Index == 0 ? 1.04f : 0.96f, player.Index); }
        private void Landed(float impact)
        {
            if (player.State.IsHurt || impact < 2.5f) return;
            landingUntil = Time.unscaledTime + 0.14f;
            animator.SetTrigger("LandingTrigger");
            if (audioManager != null) audioManager.Play(SoundEvent.Land, Mathf.Clamp01(impact / 8f), 1, player.Index);
        }

        private void LateUpdate()
        {
            if (player == null || animator == null) return;
            bool active = player.State.ControlsEnabled;
            bool grounded = player.Ground.IsGrounded;
            Vector2 supportVelocity = player.Ground.SurfaceBody != null ? player.Ground.SurfaceBody.GetPointVelocity(player.Body.position) : Vector2.zero;
            float speed = Mathf.Abs(player.Body.linearVelocity.x - supportVelocity.x);
            animator.speed = Time.timeScale > 0 || player.State.IsHurt ? 1 : 0;
            animator.SetFloat(speedId, active ? speed : 0);
            animator.SetBool(groundedId, grounded || !active && !player.State.IsHurt);
            animator.SetBool(hurtId, player.State.IsHurt);
            animator.SetBool(jumpingId, !grounded && player.Body.linearVelocity.y > 0.1f);
            animator.SetBool(fallingId, !grounded && player.Body.linearVelocity.y < -0.1f);
            // Only this presentation layer counters the Rigidbody's rolling angle.
            visual.rotation = Quaternion.identity;
            if (Mathf.Abs(player.Input.Move) > 0.1f && active) sprite.flipX = player.Input.Move < 0;
            float squash = Time.unscaledTime < landingUntil ? 0.965f : 1f;
            visual.localScale = new Vector3(visualScale.x / squash, visualScale.y * squash, visualScale.z);
            visual.localPosition = new Vector3(0, grounded && active && speed < 0.15f ? Mathf.Sin(Time.time * 2.5f) * 0.005f : 0, 0);
            if (audioManager != null) audioManager.Roll(player.Index, speed, grounded && active);
        }

        public void ResetVisuals()
        {
            landingUntil = 0;
            animator.Rebind();
            animator.Update(0);
            animator.Play("Idle", 0, 0);
            visual.localScale = visualScale;
            visual.rotation = Quaternion.identity;
            visual.localPosition = Vector3.zero;
            sprite.flipX = player.Index == 1;
        }

        private void OnDestroy()
        {
            if (player == null) return;
            player.Movement.Jumped -= Jumped;
            player.Ground.Landed -= Landed;
            player.State.Hurt -= Hurt;
        }
    }
}
