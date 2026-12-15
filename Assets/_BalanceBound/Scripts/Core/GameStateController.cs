using System;
using UnityEngine;

namespace BalanceBound.Core
{
    public enum RoundState { Countdown, Playing, Paused, Failing, GameOver, Victory, RoundOver }
    public sealed class GameStateController : MonoBehaviour
    {
        public RoundState State { get; private set; } = RoundState.Countdown;
        public event Action<RoundState> Changed;
        public void Set(RoundState state)
        {
            if (State == state) return;
            State = state;
            Changed?.Invoke(state);
        }
    }
}
