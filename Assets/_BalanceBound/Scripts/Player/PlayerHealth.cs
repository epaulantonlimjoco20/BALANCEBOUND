using System;
using UnityEngine;

namespace BalanceBound.Player
{
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximum = 100;
        [SerializeField, Min(1)] private float safeImpactSpeed = 7.5f;
        [SerializeField, Min(0)] private float damagePerExcessSpeed = 12;
        [SerializeField, Min(0)] private float damageCooldown = 0.65f;
        private PlayerRig owner;
        private float nextDamage;
        public int Current { get; private set; } = 100;
        public int Maximum => maximum;
        public float Fraction => (float)Current / maximum;
        public bool DepletedByImpact { get; private set; }
        public const int MaximumLives = 3;
        public int Lives { get; private set; } = MaximumLives;
        public float InvulnerableUntil { get; private set; }
        public bool Invulnerable => Time.time < InvulnerableUntil;
        public event Action<int> Damaged;

        public void Configure(PlayerRig rig)
        {
            owner = rig;
            owner.Fall.Fell += MarkFallen;
            ResetHealth();
        }

        public void ApplyImpact(float closingSpeed)
        {
            if (owner == null || !owner.State.ControlsEnabled || owner.State.IsHurt || Invulnerable || Time.time < nextDamage || closingSpeed <= safeImpactSpeed) return;
            int amount = Mathf.CeilToInt((closingSpeed - safeImpactSpeed) * damagePerExcessSpeed);
            nextDamage = Time.time + damageCooldown;
            Current = Mathf.Max(0, Current - amount);
            Damaged?.Invoke(amount);
            if (Current == 0) { DepletedByImpact = true; owner.Fall.Fall(); }
        }

        public void ApplyHazardDamage(int amount)
        {
            if (owner == null || !owner.State.ControlsEnabled || owner.State.IsHurt || Invulnerable || Time.time < nextDamage || amount <= 0) return;
            nextDamage = Time.time + damageCooldown;
            Current = Mathf.Max(0, Current - amount); Damaged?.Invoke(amount);
            if (Current == 0) { DepletedByImpact = true; owner.Fall.Fall(); }
        }

        private void MarkFallen() { Current = 0; Lives = Mathf.Max(0, Lives - 1); }
        public void ResetHealth() { Lives = MaximumLives; RestoreBubble(false); }
        public void RestoreBubble(bool protect = true)
        { Current = maximum; nextDamage = -1; DepletedByImpact = false; InvulnerableUntil = protect ? Time.time + 2.5f : -1; }
        public bool RestoreLife()
        {
            if (Lives <= 0 || Lives >= MaximumLives) return false;
            Lives++; Current = maximum;
            return true;
        }
        private void OnDestroy() { if (owner != null && owner.Fall != null) owner.Fall.Fell -= MarkFallen; }
    }
}
