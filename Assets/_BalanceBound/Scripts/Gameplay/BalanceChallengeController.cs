using BalanceBound.Audio;
using BalanceBound.Core;
using BalanceBound.Physics;
using BalanceBound.Player;
using UnityEngine;

namespace BalanceBound.Gameplay
{
    public sealed class BalanceChallengeController : MonoBehaviour
    {
        private PlayerRig[] players;
        private SeesawController plank;
        private AudioManager audioManager;
        private SpriteRenderer[] markers;
        private int challenge;
        private float remaining = 24, held;
        public int Completed { get; private set; }
        public bool Active { get; private set; }
        public bool AllComplete => Completed >= 5;
        public string Instruction { get; private set; } = "";
        public string Status => !Active ? "" : Instruction + "   " + Mathf.CeilToInt(remaining) + "s   •   " + Completed + "/5";

        public void Configure(PlayerRig[] team, SeesawController seesaw, AudioManager sound, Sprite pixel)
        {
            players = team; plank = seesaw; audioManager = sound;
            markers = new SpriteRenderer[2];
            for (int i = 0; i < 2; i++)
                markers[i] = ArenaFactory.Quad(pixel, plank.transform, "Challenge zone " + i,
                    new Vector2(1.3f, 0.045f), new Vector2(i == 0 ? -3.2f : 3.2f, 0.16f),
                    i == 0 ? new Color(0.35f, 0.8f, 1, 0.9f) : new Color(0.4f, 1, 0.55f, 0.9f), 4);
            ResetChallenges();
        }

        public void ResetChallenges()
        {
            // Retained for archived scene compatibility; no longer a selectable mode.
            Active = false;
            challenge = Completed = 0; remaining = 24; held = 0;
            UpdateInstruction();
            if (markers != null) foreach (var marker in markers) marker.enabled = Active;
        }

        public void Tick(float dt)
        {
            if (!Active || AllComplete) return;
            remaining -= dt;
            float blue = plank.transform.InverseTransformPoint(players[0].Body.position).x;
            float green = plank.transform.InverseTransformPoint(players[1].Body.position).x;
            bool condition;
            float required;
            switch (challenge)
            {
                case 0: condition = Mathf.Abs(blue + 3.2f) < 0.65f && Mathf.Abs(green - 3.2f) < 0.65f; required = 3; break;
                case 1: condition = blue > 1.7f && green < -1.7f && players[0].Ground.IsGrounded && players[1].Ground.IsGrounded; required = 0.7f; break;
                case 2: condition = !players[0].Ground.IsGrounded && players[1].Ground.IsGrounded && Mathf.Abs(plank.Angle) < 20; required = 0.18f; break;
                case 3: condition = Mathf.Abs(plank.Angle) < 5 && players[0].Ground.IsGrounded && players[1].Ground.IsGrounded; required = 2; break;
                default: condition = Mathf.Abs(blue) < 1.5f && Mathf.Abs(green) < 1.5f && players[0].Ground.IsGrounded && players[1].Ground.IsGrounded; required = 2; break;
            }
            held = condition ? held + dt : 0;
            if (held >= required)
            {
                Completed++;
                audioManager.Play(SoundEvent.TaskComplete, 0.6f);
                challenge = (challenge + 1) % 5;
                held = 0; remaining = 24;
                UpdateInstruction();
            }
            else if (remaining <= 0)
            {
                // The missed task remains achievable; survival continues without a fake fall.
                held = 0; remaining = 24;
                Instruction = "TRY AGAIN — " + TaskName(challenge);
                audioManager.Play(SoundEvent.TaskRetry, 0.45f);
            }
        }

        private static string TaskName(int task)
        {
            switch (task)
            {
                case 0: return "Hold the colored end zones for 3 seconds";
                case 1: return "Swap sides — jump past each other";
                case 2: return "Blue jumps while Green holds the plank below 20°";
                case 3: return "Keep the plank within 5° for 2 seconds";
                default: return "Both stay near the center for 2 seconds";
            }
        }

        private void UpdateInstruction()
        {
            Instruction = TaskName(challenge);
            if (markers == null) return;
            float left = challenge == 4 ? -0.8f : -3.2f;
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? left : -left;
                if (challenge == 1) x = -x;
                markers[i].transform.localPosition = new Vector3(x, 0.16f);
                markers[i].enabled = Active && (challenge == 0 || challenge == 1 || challenge == 4);
            }
        }
    }
}
