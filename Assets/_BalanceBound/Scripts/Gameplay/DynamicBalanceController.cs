using BalanceBound.Core;
using BalanceBound.Physics;
using BalanceBound.Player;
using UnityEngine;

namespace BalanceBound.Gameplay
{
    public sealed class DynamicBalanceController : MonoBehaviour
    {
        private readonly Rigidbody2D[] objects = new Rigidbody2D[12];
        private readonly SpriteRenderer[] rims = new SpriteRenderer[12];
        private readonly SpriteRenderer[] outlines = new SpriteRenderer[12];
        private readonly SpriteRenderer[] dropPath = new SpriteRenderer[8];
        private readonly SpriteRenderer[] windStreaks = new SpriteRenderer[14];
        private Transform dropMarker;
        private PlayerRig[] players;
        private SeesawController plank;
        private GameManager game;
        private SpriteRenderer warning;
        private float elapsed, nextDrop, nextImpulse, pendingDrop = -1;
        private int drop;
        private float pendingX;
        public float Wind { get; private set; }
        public MapHazardController MapHazards { get; private set; }
        public int Stage { get; private set; } = 1;
        public bool Active => game != null && game.States != null && game.States.State == RoundState.Playing;
        public bool DropWarning => pendingDrop >= 0;
        public float WindStrength => Mathf.Min(18, new[] { 0.65f, 1.6f, 2.9f, 4.7f }[(int)SessionSettings.Difficulty] * (1 + (Stage - 1) * 0.22f) * MapCatalog.Active.Wind);
        public float DropInterval => Mathf.Max(0.85f, new[] { 15f, 8f, 4.7f, 2.8f }[(int)SessionSettings.Difficulty] * MapCatalog.Active.DropRate / (1 + (Stage - 1) * 0.13f));
        public float GustPhase => elapsed % 14;
        public bool GustWarning => SessionSettings.ActiveMap == 0 && GustPhase > 8 && GustPhase < 10;
        public bool GustActive => SessionSettings.ActiveMap == 0 && GustPhase >= 10 && GustPhase < 13;
        public string HazardNotice => MapHazards != null && MapHazards.Notice.Length > 0 ? MapHazards.Notice
            : DropWarning ? (SessionSettings.ActiveMap == 0 ? "ROCK INCOMING!" : MapCatalog.Active.Hazards.Split('/')[1].Trim().ToUpperInvariant() + " INCOMING!")
            : GustWarning ? "STRONG GUST INCOMING!" : (SessionSettings.ActiveMap == 7 ? "CURRENT " : "WIND ") + Wind.ToString("+0.0;-0.0;0.0");

        public void Configure(PlayerRig[] team, SeesawController seesaw, Sprite sphere, GameManager round)
        {
            players = team; plank = seesaw; game = round;
            MapHazards = gameObject.AddComponent<MapHazardController>();
            MapHazards.Configure(team,seesaw,round);
            var art = new MedievalArt();
            warning = MedievalArt.World(art["Cursor"], transform, "Falling rock warning", Vector2.zero, new Vector2(0.55f, 0.65f), 16);
            warning.transform.localRotation = Quaternion.Euler(0, 0, -90);
            warning.color = HazardPresentation.Warning;
            HazardPresentation.Outline(warning, "Warning outline", 1.25f, HazardPresentation.Dark, 15);
            warning.gameObject.SetActive(false);
            var pixel = Resources.Load<Sprite>("WhitePixel");
            dropMarker = new GameObject("Falling hazard path").transform;
            dropMarker.SetParent(transform, false);
            for (int i = 0; i < dropPath.Length; i++)
            {
                dropPath[i] = ArenaFactory.Quad(pixel, dropMarker, i == 0 ? "Landing marker" : "Drop path dash", Vector2.one, Vector2.zero, HazardPresentation.Warning, 13);
                HazardPresentation.Outline(dropPath[i], "Path outline", 1.5f, HazardPresentation.Dark, 12);
            }
            dropMarker.gameObject.SetActive(false);
            for (int i = 0; i < windStreaks.Length; i++)
            {
                windStreaks[i] = ArenaFactory.Quad(pixel, transform, "Wind direction streak " + i, new Vector2(0.4f, 0.04f), Vector2.zero, Color.white, 9);
                var windOutline = HazardPresentation.Outline(windStreaks[i], "Wind outline", 1, HazardPresentation.Dark, 8);
                windOutline.transform.localScale = new Vector3(1.12f, 1.8f, 1);
                windStreaks[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < objects.Length; i++)
            {
                var go = new GameObject("Pooled falling pebble " + i, typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D));
                var renderer = go.GetComponent<SpriteRenderer>();
                renderer.sprite = sphere; renderer.sortingOrder = 14;
                renderer.color = new Color(0.8f, 0.72f, 0.53f);
                outlines[i] = HazardPresentation.Outline(renderer, "Hazard dark outline", 1.4f, HazardPresentation.Dark, 11);
                rims[i] = HazardPresentation.Outline(renderer, "Hazard bright rim", 1.2f, HazardPresentation.Warning, 12);
                var body = go.GetComponent<Rigidbody2D>();
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                go.GetComponent<CircleCollider2D>().radius = 0.48f;
                var box = go.AddComponent<BoxCollider2D>(); box.size = Vector2.one; box.enabled = false;
                objects[i] = body; go.SetActive(false);
            }
        }

        public void SetStage(int stage) { Stage = Mathf.Max(1, stage); }
        private void FixedUpdate()
        {
            if (!Active || players == null) return;
            float dt = Time.fixedDeltaTime;
            elapsed += dt;
            float gust = GustPhase >= 10 && GustPhase < 13 ? 1.7f : 1;
            Wind = (Mathf.Sin(elapsed * 0.47f) * 0.7f + Mathf.Sin(elapsed * 0.19f + 0.4f) * 0.3f) * WindStrength * gust;
            DrawWind();
            foreach (var player in players)
                if (player.State.ControlsEnabled) player.Body.AddForce(Vector2.right * Wind * player.Body.mass);
            if (elapsed >= nextImpulse)
            {
                float impulse = new[] { 0.5f, 2f, 4f, 7f }[(int)SessionSettings.Difficulty] * (1 + Stage * 0.12f);
                if (SessionSettings.ActiveMap == 0) plank.Body.AddTorque(Mathf.Sin(elapsed) >= 0 ? impulse : -impulse, ForceMode2D.Impulse);
                nextImpulse = elapsed + Mathf.Max(5, 16 - Stage);
            }
            if (pendingDrop < 0 && elapsed >= nextDrop)
            {
                pendingX = Mathf.Sin((drop + 1) * 2.3f) * 4.2f;
                pendingDrop = elapsed + 0.9f;
                warning.gameObject.SetActive(true);
                dropMarker.gameObject.SetActive(true);
            }
            if (pendingDrop >= 0)
            {
                DrawDropWarning();
                if (elapsed >= pendingDrop) { SpawnRock(); pendingDrop = -1; nextDrop = elapsed + DropInterval; warning.gameObject.SetActive(false); dropMarker.gameObject.SetActive(false); }
            }
            foreach (var body in objects)
                if (body.gameObject.activeSelf && (body.position.y < -5.5f || Mathf.Abs(body.position.x) > 12)) body.gameObject.SetActive(false);
        }

        private void DrawDropWarning()
        {
            // Follow the actual plank height as it tilts; the arrow never blinks off.
            float landingY = Mathf.Tan(plank.Angle * Mathf.Deg2Rad) * pendingX + 0.22f;
            float top = Mathf.Max(3.35f, landingY + 1.1f);
            warning.enabled = true;
            warning.transform.position = new Vector3(pendingX, top + Mathf.Sin(elapsed * 12) * 0.06f);
            warning.color = Color.Lerp(HazardPresentation.Warning, Color.white, (Mathf.Sin(elapsed * 12) + 1) * 0.22f);
            for (int i = 0; i < dropPath.Length; i++)
            {
                var dash = dropPath[i];
                dash.transform.position = new Vector3(pendingX, i == 0 ? landingY : Mathf.Lerp(landingY + 0.25f, top - 0.5f, (i - 1f) / (dropPath.Length - 2)));
                dash.transform.localScale = i == 0 ? new Vector3(0.75f, 0.09f, 1) : new Vector3(0.055f, 0.13f, 1);
                dash.color = HazardPresentation.Warning;
            }
        }

        private void DrawWind()
        {
            float strength = Mathf.Clamp01(Mathf.Abs(Wind) / 4);
            for (int i = 0; i < windStreaks.Length; i++)
            {
                var streak = windStreaks[i];
                streak.gameObject.SetActive(strength > 0.2f);
                if (!streak.gameObject.activeSelf) continue;
                streak.transform.localPosition = new Vector3(Mathf.Repeat(i * 1.73f + elapsed * Wind * 1.7f, 14) - 7, 0.65f + Mathf.Repeat(i * 0.67f, 2.25f));
                streak.transform.localScale = new Vector3(0.22f + strength * 0.45f, 0.045f, 1);
                streak.color = new Color(1, 0.94f, 0.72f, 0.55f + strength * 0.35f);
            }
        }

        private void SpawnRock()
        {
            int slot = drop++ % objects.Length;
            var body = objects[slot];
            body.gameObject.SetActive(false);
            var map = MapCatalog.Active;
            float size = 0.28f + (int)SessionSettings.Difficulty * 0.07f + Mathf.Min(0.15f, Stage * 0.012f);
            var renderer = body.GetComponent<SpriteRenderer>();
            bool boxShape = map.Mechanic == MapMechanic.VineSweep || map.Mechanic == MapMechanic.PropellerBlast || map.Mechanic == MapMechanic.ElectricGrid || map.Mechanic == MapMechanic.SpiritSweep;
            var art = new MedievalArt();
            renderer.sprite = map.Mechanic == MapMechanic.IceSlick || map.Mechanic == MapMechanic.CrystalQuake ? art["Cursor"] : boxShape ? art["Timber"] : Resources.Load<Sprite>("PivotSphere");
            renderer.color = SessionSettings.ActiveMap == 0 ? new Color(0.8f,0.72f,0.53f) : map.Accent;
            outlines[slot].sprite = rims[slot].sprite = renderer.sprite;
            rims[slot].color = Color.Lerp(map.Accent, new Color(1, 0.96f, 0.7f), 0.65f);
            Vector2 dimensions = map.Mechanic == MapMechanic.VineSweep ? new Vector2(size*2.3f,size*0.5f)
                : map.Mechanic == MapMechanic.IceSlick || map.Mechanic == MapMechanic.CrystalQuake ? new Vector2(size*0.7f,size*1.7f) : Vector2.one*size;
            body.transform.localScale = new Vector3(dimensions.x/renderer.sprite.bounds.size.x,dimensions.y/renderer.sprite.bounds.size.y,1);
            body.GetComponent<CircleCollider2D>().enabled = !boxShape;
            body.GetComponent<BoxCollider2D>().enabled = boxShape;
            // Collider dimensions follow the sprite's local bounds, then scale with the body.
            body.GetComponent<BoxCollider2D>().size = renderer.sprite.bounds.size;
            body.GetComponent<CircleCollider2D>().radius = Mathf.Min(renderer.sprite.bounds.size.x,renderer.sprite.bounds.size.y)*0.48f;
            body.mass = (0.3f + (int)SessionSettings.Difficulty * 0.15f + Stage * 0.025f)*map.ProjectileMass;
            body.gravityScale = map.Mechanic == MapMechanic.SpiritSweep || map.Mechanic == MapMechanic.TidalCurrent ? 0.45f : 1;
            Vector2 spawn = new Vector2(pendingX, 5.2f);
            body.transform.SetPositionAndRotation(spawn, Quaternion.identity);
            body.position = spawn; body.rotation = 0;
            body.linearVelocity = new Vector2(Wind * 0.1f, -(int)SessionSettings.Difficulty * 0.7f);
            body.angularVelocity = (drop % 2 == 0 ? 1 : -1) * 90;
            body.totalForce = Vector2.zero; body.totalTorque = 0;
            body.simulated = true; body.gameObject.SetActive(true);
        }

        public void ResetDisturbances()
        {
            elapsed = drop = 0; pendingDrop = -1; Wind = 0;
            nextDrop = DropInterval; nextImpulse = 14;
            if (warning != null) warning.gameObject.SetActive(false);
            if (dropMarker != null) dropMarker.gameObject.SetActive(false);
            foreach (var streak in windStreaks) if (streak != null) streak.gameObject.SetActive(false);
            MapHazards?.ResetEnvironment();
            foreach (var body in objects) if (body != null) body.gameObject.SetActive(false);
        }
        public void FreezeObjects(bool value) { foreach (var body in objects) if (body != null) body.simulated = !value; }
        private void OnDestroy()
        {
            foreach (var body in objects) if (body != null) Destroy(body.gameObject);
        }
    }
}
