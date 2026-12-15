using BalanceBound.Audio;
using BalanceBound.Core;
using BalanceBound.Player;
using UnityEngine;

namespace BalanceBound.Gameplay
{
    public sealed class HeartPickupController : MonoBehaviour
    {
        private readonly HeartPickup[] hearts = new HeartPickup[3];
        private GameManager game;
        private AudioManager audioManager;
        private float elapsed, nextSpawn;
        private int spawned;
        public int Collected { get; private set; }
        public float SpawnInterval => 17 + (int)SessionSettings.Difficulty * 3;

        public void Configure(PlayerRig[] players, GameManager round, AudioManager audio, Sprite pixel)
        {
            game = round; audioManager = audio;
            var art = new MedievalArt();
            for (int i = 0; i < hearts.Length; i++)
            {
                var go = new GameObject("Recovery heart " + i, typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(HeartPickup));
                var body = go.GetComponent<Rigidbody2D>();
                body.gravityScale = 0.08f; body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                go.GetComponent<CircleCollider2D>().isTrigger = true;
                go.GetComponent<CircleCollider2D>().radius = 0.38f;
                var heart = MedievalArt.World(art["BlueHeart"], go.transform, "Plus life heart", Vector2.zero, new Vector2(0.65f, 0.65f), 10);
                heart.color = new Color(1, 0.65f, 0.82f);
                ArenaFactory.Quad(pixel, go.transform, "Plus horizontal", new Vector2(0.22f, 0.07f), new Vector2(0, 0.01f), Color.white, 11);
                ArenaFactory.Quad(pixel, go.transform, "Plus vertical", new Vector2(0.07f, 0.22f), new Vector2(0, 0.01f), Color.white, 11);
                hearts[i] = go.GetComponent<HeartPickup>(); hearts[i].Configure(this, body);
                go.SetActive(false);
            }
            ResetPickups();
        }
        private void FixedUpdate()
        {
            if (game == null || game.States.State != RoundState.Playing) return;
            elapsed += Time.fixedDeltaTime;
            if (elapsed >= nextSpawn)
            {
                var pickup = hearts[spawned % hearts.Length];
                float x = Mathf.Sin(++spawned * 2.1f) * 3.3f;
                pickup.Spawn(new Vector2(x, 4.8f));
                nextSpawn = elapsed + SpawnInterval;
            }
            foreach (var heart in hearts)
                if (heart.gameObject.activeSelf && heart.transform.position.y < -3.5f) heart.gameObject.SetActive(false);
        }
        public bool TryCollect(HeartPickup pickup, PlayerRig player)
        {
            if (game.States.State != RoundState.Playing || player == null || !player.State.ControlsEnabled || !player.Health.RestoreLife()) return false;
            Collected++; pickup.gameObject.SetActive(false);
            audioManager.PlayPickup();
            return true;
        }
        public void ResetPickups()
        {
            elapsed = spawned = Collected = 0; nextSpawn = 12;
            foreach (var heart in hearts) if (heart != null) heart.gameObject.SetActive(false);
        }
        private void OnDestroy() { foreach (var heart in hearts) if (heart != null) Destroy(heart.gameObject); }
    }
}
