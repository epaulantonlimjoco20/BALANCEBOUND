using BalanceBound.Core;
using UnityEngine;

namespace BalanceBound.Gameplay
{
    public sealed class SurvivalTimer : MonoBehaviour
    {
        public float Seconds { get; private set; }
        public string Display => SessionSettings.FormatTime(Seconds);
        public void Tick(float deltaTime) { Seconds += Mathf.Max(0, deltaTime); }
        public void ResetTimer() { Seconds = 0; }
    }
}
