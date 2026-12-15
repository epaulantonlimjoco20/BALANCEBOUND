using BalanceBound.Audio;
using UnityEngine;

namespace BalanceBound.Player
{
    /// <summary>Contact-driven sounds and visual impact feedback, independent of movement forces.</summary>
    public sealed class PlayerFeedback2D : MonoBehaviour
    {
        private PlayerRig owner;
        private AudioManager audioManager;
        private SpriteRenderer character;
        private float stepDistance, flashUntil;
        private int step;

        public void Configure(PlayerRig rig, AudioManager audio)
        {
            owner = rig; audioManager = audio;
            character = GetComponentInChildren<Animator>().GetComponent<SpriteRenderer>();
            owner.Health.Damaged += Damage;
        }

        private void FixedUpdate()
        {
            if (owner == null || !owner.State.ControlsEnabled || !owner.Ground.IsGrounded || Mathf.Abs(owner.Input.Move) < 0.1f)
            { stepDistance = 0; return; }
            Vector2 surface = owner.Ground.SurfaceBody != null ? owner.Ground.SurfaceBody.GetPointVelocity(owner.Body.position) : Vector2.zero;
            Vector2 tangent = new Vector2(owner.Ground.Normal.y, -owner.Ground.Normal.x);
            float speed = Mathf.Abs(Vector2.Dot(owner.Body.linearVelocity - surface, tangent));
            stepDistance += speed * Time.fixedDeltaTime;
            if (speed > 0.4f && stepDistance >= 0.55f)
            {
                stepDistance %= 0.55f;
                audioManager.Step(owner.Index, step++, Mathf.Clamp01(speed / 3.6f));
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (owner == null || !owner.State.ControlsEnabled || owner.State.IsHurt) return;
            float closingSpeed = 0;
            bool landing = false;
            for (int i = 0; i < collision.contactCount; i++)
            {
                var contact = collision.GetContact(i);
                closingSpeed = Mathf.Max(closingSpeed, Mathf.Abs(Vector2.Dot(collision.relativeVelocity, contact.normal)));
                landing |= Mathf.Abs(contact.normal.y) > 0.55f && collision.gameObject.layer == 7;
            }
            if (closingSpeed > 0.8f && !landing)
                audioManager.Play(collision.gameObject.layer == 6 ? SoundEvent.Bump : SoundEvent.WoodBump,
                    Mathf.Clamp(closingSpeed / 7, 0.2f, 0.85f), owner.Index == 0 ? 1.04f : 0.94f, owner.Index);
            owner.Health.ApplyImpact(closingSpeed);
        }

        private void Damage(int amount)
        {
            flashUntil = Time.unscaledTime + 0.18f;
            audioManager.Play(SoundEvent.Damage, Mathf.Clamp(amount / 40f, 0.3f, 0.8f), 1, owner.Index);
        }
        private void LateUpdate()
        {
            if (character == null) return;
            character.color = Time.unscaledTime < flashUntil ? new Color(1, 0.55f, 0.55f)
                : owner != null && owner.Health.Invulnerable && !owner.State.IsHurt
                    ? new Color(1, 1, 1, Mathf.Sin(Time.unscaledTime * 24) > 0 ? 0.45f : 1) : Color.white;
        }
        public void ResetFeedback() { flashUntil = stepDistance = 0; step = 0; if (character != null) character.color = Color.white; }
        private void OnDestroy() { if (owner != null && owner.Health != null) owner.Health.Damaged -= Damage; }
    }
}
