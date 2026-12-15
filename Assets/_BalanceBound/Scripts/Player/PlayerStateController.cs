using System;
using UnityEngine;

namespace BalanceBound.Player
{
    public enum PlayerState { Idle, Moving, Airborne, Hurt }

    public sealed class PlayerStateController : MonoBehaviour
    {
        public PlayerState State { get; private set; }
        public bool IsHurt => State == PlayerState.Hurt;
        public bool ControlsEnabled { get; set; }
        public event Action Hurt;

        public bool EnterHurt()
        {
            if (IsHurt) return false;
            State = PlayerState.Hurt;
            ControlsEnabled = false;
            Hurt?.Invoke();
            return true;
        }

        public void UpdateMotion(bool grounded, float speed)
        {
            if (!IsHurt) State = !grounded ? PlayerState.Airborne : Mathf.Abs(speed) > 0.15f ? PlayerState.Moving : PlayerState.Idle;
        }

        public void ResetState() { State = PlayerState.Idle; ControlsEnabled = false; }
    }
}
