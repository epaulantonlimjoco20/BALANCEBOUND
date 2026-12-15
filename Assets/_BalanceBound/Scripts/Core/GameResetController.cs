using BalanceBound.Physics;
using BalanceBound.Player;
using UnityEngine;

namespace BalanceBound.Core
{
    public sealed class GameResetController : MonoBehaviour
    {
        public void ResetRound(SeesawController plank, PlayerRig[] players)
        {
            Time.timeScale = 1;
            plank.ResetBody();
            foreach (PlayerRig player in players)
            {
                player.Body.simulated = false;
                // With simulation disabled, SyncTransforms reads the Transform back into
                // the body. Reset both poses so interpolation cannot restore a stale pose.
                player.transform.SetPositionAndRotation(player.Spawn, Quaternion.identity);
                player.Body.position = player.Spawn;
                player.Body.rotation = 0;
                player.Body.linearVelocity = Vector2.zero;
                player.Body.angularVelocity = 0;
                player.Body.totalForce = Vector2.zero;
                player.Body.totalTorque = 0;
                player.Body.mass = player.Movement.Config.Mass;
                player.State.ResetState();
                player.Health.ResetHealth();
                player.Feedback.ResetFeedback();
                player.Ground.ResetProbe();
                player.Movement.ResetMovement();
                player.Input.ClearBufferedInput();
                player.Fall.Armed = false;
                player.Visuals.ResetVisuals();
            }
            Physics2D.SyncTransforms();
        }

        public void SetSimulation(SeesawController plank, PlayerRig[] players, bool value)
        {
            plank.Body.simulated = value;
            foreach (var player in players) { player.Body.simulated = value; if (value) player.Body.WakeUp(); }
            if (value) plank.Body.WakeUp();
        }

        public void Respawn(PlayerRig player, SeesawController plank)
        {
            player.Body.simulated = false;
            Vector2 position = plank.transform.TransformPoint(new Vector3(player.Index == 0 ? -2.6f : 2.6f, 1.35f));
            player.transform.SetPositionAndRotation(position, Quaternion.identity);
            player.Body.position = position;
            player.Body.rotation = 0;
            player.Body.linearVelocity = plank.Body.GetPointVelocity(position);
            player.Body.angularVelocity = 0;
            player.Body.totalForce = Vector2.zero; player.Body.totalTorque = 0;
            player.State.ResetState(); player.Health.RestoreBubble();
            player.Feedback.ResetFeedback(); player.Ground.ResetProbe();
            player.Movement.ResetMovement(); player.Input.ClearBufferedInput(); player.Visuals.ResetVisuals();
            Physics2D.SyncTransforms();
            player.Body.simulated = true; player.Body.WakeUp();
            player.State.ControlsEnabled = true; player.Fall.Armed = true;
        }
    }
}
