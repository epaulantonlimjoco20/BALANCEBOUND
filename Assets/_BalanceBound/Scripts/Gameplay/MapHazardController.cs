using BalanceBound.Audio;
using BalanceBound.Core;
using BalanceBound.Physics;
using BalanceBound.Player;
using UnityEngine;

namespace BalanceBound.Gameplay
{
    public sealed class MapHazardController : MonoBehaviour
    {
        private PlayerRig[] players;
        private SeesawController plank;
        private GameManager game;
        private AudioManager audioManager;
        private readonly SpriteRenderer[] zones = new SpriteRenderer[2];
        private readonly SpriteRenderer[] backings = new SpriteRenderer[2];
        private readonly SpriteRenderer[] pointers = new SpriteRenderer[2];
        private readonly SpriteRenderer[,] borders = new SpriteRenderer[2, 4];
        private readonly SpriteRenderer[] particles = new SpriteRenderer[24];
        private GameObject visualRoot;
        private float elapsed, nextPulse, phaseEnd;
        private int phase, cycle;
        private readonly float[] nextHit = new float[2];
        public bool Warning => phase == 1;
        public bool PulseActive => phase == 2;
        public int PulsesStarted { get; private set; }
        public MapMechanic Mechanic => MapCatalog.Active.Mechanic;
        public string Notice => Warning ? MapCatalog.Active.Warning : PulseActive ? MapCatalog.Active.ActiveNotice : "";
        public float Duration => Mechanic == MapMechanic.IceSlick ? 4 : Mechanic == MapMechanic.LavaJets ? 1.5f : Mechanic == MapMechanic.ElectricGrid ? 2 : 3;
        private float Power => 1 + (int)SessionSettings.Difficulty * 0.25f + (game.HazardStage - 1) * 0.12f;

        public void Configure(PlayerRig[] team, SeesawController seesaw, GameManager match)
        {
            players = team; plank = seesaw; game = match; audioManager = GetComponent<AudioManager>();
            var pixel = Resources.Load<Sprite>("WhitePixel");
            var art = new MedievalArt();
            visualRoot = new GameObject("Map hazard visuals"); visualRoot.transform.SetParent(plank.transform, false);
            for (int i = 0; i < 2; i++)
            {
                backings[i] = ArenaFactory.Quad(pixel, visualRoot.transform, "Danger zone contrast " + i, Vector2.one, Vector2.zero, Color.clear, 4);
                zones[i] = ArenaFactory.Quad(pixel, visualRoot.transform, "Warning and effect zone " + i, Vector2.one, Vector2.zero, Color.clear, 5);
                for (int edge = 0; edge < 4; edge++)
                    borders[i, edge] = ArenaFactory.Quad(pixel, visualRoot.transform, "Danger zone edge " + i + ":" + edge, Vector2.one, Vector2.zero, HazardPresentation.Warning, 9);
                pointers[i] = MedievalArt.World(art["Cursor"], visualRoot.transform, "Danger zone pointer " + i, Vector2.zero, new Vector2(0.33f, 0.42f), 11);
                pointers[i].transform.localRotation = Quaternion.Euler(0, 0, -90);
                HazardPresentation.Outline(pointers[i], "Pointer outline", 1.25f, HazardPresentation.Dark, 10);
                zones[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < particles.Length; i++)
            {
                particles[i] = ArenaFactory.Quad(pixel, visualRoot.transform, "Map effect particle " + i, Vector2.one * 0.1f, Vector2.zero, Color.clear, 10);
                HazardPresentation.Outline(particles[i], "Effect particle outline", 1.25f, HazardPresentation.Dark, 9);
                particles[i].gameObject.SetActive(false);
            }
            ResetEnvironment();
        }

        public void ResetEnvironment()
        {
            elapsed = 0; phase = cycle = PulsesStarted = 0;
            nextPulse = Mathf.Max(4, 10 - (int)SessionSettings.Difficulty * 2);
            nextHit[0] = nextHit[1] = -1;
            foreach (var player in players) player.Movement.SurfaceGrip = 1;
            HideVisuals();
        }
        private void HideVisuals()
        {
            foreach (var zone in zones) if (zone != null) zone.gameObject.SetActive(false);
            foreach (var backing in backings) if (backing != null) backing.gameObject.SetActive(false);
            foreach (var pointer in pointers) if (pointer != null) pointer.gameObject.SetActive(false);
            foreach (var edge in borders) if (edge != null) edge.gameObject.SetActive(false);
            foreach (var particle in particles) if (particle != null) particle.gameObject.SetActive(false);
        }
        private void FixedUpdate()
        {
            if (game == null || game.States.State != RoundState.Playing || Mechanic == MapMechanic.CastleGust) return;
            elapsed += Time.fixedDeltaTime;
            if (phase == 0 && elapsed >= nextPulse) { phase = 1; phaseEnd = elapsed + 1.2f; }
            if (phase == 1 && elapsed >= phaseEnd)
            {
                phase = 2; phaseEnd = elapsed + Duration; PulsesStarted++;
                audioManager?.Play(SoundEvent.Countdown, 0.4f, 0.85f + SessionSettings.ActiveMap * 0.035f);
                if (Mechanic == MapMechanic.CrystalQuake)
                    plank.Body.AddTorque((cycle % 2 == 0 ? 1 : -1) * 5.5f * Power, ForceMode2D.Impulse);
            }
            if (phase == 2 && elapsed >= phaseEnd)
            {
                phase = 0; cycle++; nextPulse = elapsed + Mathf.Max(4, 15 / Power);
                foreach (var player in players) player.Movement.SurfaceGrip = 1;
                HideVisuals();
            }
            if (phase == 0) return;
            DrawZones();
            if (phase == 2) ApplyHazard();
        }

        private void DrawZones()
        {
            Color tint = Color.Lerp(MapCatalog.Active.Accent, Color.white, 0.22f);
            Color signal = Warning ? HazardPresentation.Warning : Color.Lerp(tint, Color.white, 0.4f);
            float alpha = Warning ? 0.22f + (Mathf.Sin(elapsed * 12) + 1) * 0.06f : 0.12f;
            bool sweep = Mechanic == MapMechanic.VineSweep || Mechanic == MapMechanic.SpiritSweep;
            float progress = PulseActive ? 1 - (phaseEnd - elapsed) / Duration : 0;
            float sweepX = Mathf.Lerp(cycle % 2 == 0 ? -5.5f : 5.5f, cycle % 2 == 0 ? 5.5f : -5.5f, progress);
            for (int i = 0; i < zones.Length; i++)
            {
                var zone = zones[i];
                bool visible = !sweep || i == 0;
                zone.gameObject.SetActive(visible); backings[i].gameObject.SetActive(visible); pointers[i].gameObject.SetActive(visible);
                for (int edge = 0; edge < 4; edge++) borders[i, edge].gameObject.SetActive(visible);
                if (!visible) continue;
                zone.color = new Color(Warning ? signal.r : tint.r, Warning ? signal.g : tint.g, Warning ? signal.b : tint.b, alpha);
                Vector2 position, size;
                if (sweep)
                {
                    position = new Vector2(sweepX, Mechanic == MapMechanic.SpiritSweep ? 0.48f : 0.32f);
                    size = new Vector2(1.7f, Mechanic == MapMechanic.SpiritSweep ? 1.3f : 1.05f);
                }
                else if (Mechanic == MapMechanic.IceSlick || Mechanic == MapMechanic.ElectricGrid)
                {
                    position = new Vector2(i == 0 ? -2.6f : 2.6f, 0.18f);
                    size = new Vector2(Mechanic == MapMechanic.IceSlick ? 5.1f : 2.4f, Mechanic == MapMechanic.IceSlick ? 0.16f : 0.3f);
                }
                else
                {
                    position = new Vector2(i == 0 ? -2.6f : 2.6f, Warning ? 0.18f : 1.05f);
                    size = new Vector2(Mechanic == MapMechanic.LavaJets ? 1.5f : 2.5f, Warning ? 0.22f : Mechanic == MapMechanic.LavaJets ? 2.35f : 3.4f);
                    if (Mechanic == MapMechanic.Sandstorm || Mechanic == MapMechanic.TidalCurrent || Mechanic == MapMechanic.PropellerBlast)
                    { position = new Vector2(i == 0 ? -4.5f : 4.5f, 1); size = new Vector2(0.22f,2.5f); }
                    if (Mechanic == MapMechanic.CrystalQuake)
                    { position = new Vector2(i == 0 ? -2.6f : 2.6f, 0.18f); size = new Vector2(5.1f, 0.25f); }
                }
                zone.transform.localPosition = position; zone.transform.localScale = new Vector3(size.x,size.y,1);
                backings[i].transform.localPosition = position;
                backings[i].transform.localScale = new Vector3(size.x + 0.13f, size.y + 0.13f, 1);
                backings[i].color = new Color(0.045f, 0.025f, 0.055f, Warning ? 0.55f : 0.12f);
                bool lowZone = size.y < 0.4f;
                for (int edge = 0; edge < 4; edge++)
                {
                    bool horizontal = edge < 2;
                    var border = borders[i, edge];
                    // Tall effects use a floor bracket, leaving their particles
                    // to describe the column rather than drawing a solid box.
                    float edgeHeight = lowZone ? size.y : 0.25f;
                    border.gameObject.SetActive(edge != 1 || lowZone);
                    border.transform.localPosition = position + (horizontal ? new Vector2(0, (edge == 0 ? -1 : 1) * size.y * 0.5f) : new Vector2((edge == 2 ? -1 : 1) * size.x * 0.5f, lowZone ? 0 : -size.y * 0.5f + edgeHeight * 0.5f));
                    border.transform.localScale = horizontal ? new Vector3(size.x, 0.045f, 1) : new Vector3(0.045f, edgeHeight, 1);
                    border.color = signal;
                }
                pointers[i].color = signal;
                pointers[i].transform.localPosition = position + new Vector2(0, size.y * 0.5f + 0.38f + Mathf.Sin(elapsed * 10) * 0.05f);
            }
            for (int i = 0; i < particles.Length; i++)
            {
                var particle = particles[i]; particle.gameObject.SetActive(true);
                float x = Mathf.Repeat(i * 1.71f + elapsed * (Mechanic == MapMechanic.PropellerBlast ? 6 : 2.5f),12)-6;
                float y = 0.4f + Mathf.Repeat(i * 0.41f + elapsed * 0.9f,2.7f);
                if (sweep) { x = sweepX + Mathf.Sin(i * 2.7f) * 0.6f; y = zones[0].transform.localPosition.y + Mathf.Cos(i) * 0.2f; }
                if (Mechanic == MapMechanic.LavaJets) { x = (i % 2 == 0 ? -2.6f : 2.6f) + Mathf.Sin(i*4.3f)*0.32f; y = Mathf.Repeat(elapsed*2+i*0.23f,2); }
                if (Mechanic == MapMechanic.CrystalQuake) { x = Mathf.Sin(i*2.1f)*5; y = Mathf.Abs(Mathf.Sin(elapsed*3+i))*1.7f; }
                particle.transform.localPosition = new Vector3(x,y);
                particle.transform.localRotation = Quaternion.Euler(0,0,Mechanic == MapMechanic.Sandstorm ? 12 : i*17+elapsed*35);
                bool current = Mechanic == MapMechanic.Sandstorm || Mechanic == MapMechanic.TidalCurrent || Mechanic == MapMechanic.PropellerBlast;
                if (current)
                {
                    float direction = cycle % 2 == 0 ? 1 : -1;
                    particle.transform.localPosition = new Vector3(Mathf.Repeat(i * 1.71f + elapsed * direction * (Mechanic == MapMechanic.PropellerBlast ? 6 : 3.5f), 12) - 6, y);
                    particle.transform.localRotation = Quaternion.Euler(0, 0, Mechanic == MapMechanic.Sandstorm ? 12 : 0);
                }
                particle.transform.localScale = new Vector3(current ? 0.36f : 0.12f, current ? 0.055f : 0.085f, 1);
                particle.color = Warning ? new Color(1, 0.8f, 0.22f, 0.7f) : new Color(signal.r, signal.g, signal.b, 0.95f);
                if (PulseActive)
                {
                    if (Mechanic == MapMechanic.LavaJets)
                    {
                        particle.transform.localScale = new Vector3(0.13f + i % 3 * 0.035f, 0.22f + i % 4 * 0.045f, 1);
                        particle.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 6 + i) * 18);
                        particle.color = Color.Lerp(new Color(1, 0.32f, 0.06f), new Color(1, 0.94f, 0.35f), i % 3 * 0.5f);
                    }
                    else if (Mechanic == MapMechanic.Updraft)
                    {
                        particle.transform.localPosition = new Vector3((i % 2 == 0 ? -2.6f : 2.6f) + Mathf.Sin(elapsed * 3 + i * 1.8f) * 0.9f, Mathf.Repeat(elapsed * 2.4f + i * 0.27f, 3.4f));
                        particle.transform.localScale = new Vector3(0.065f, 0.3f, 1);
                        particle.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 3 + i * 1.8f) * 25);
                    }
                    else if (Mechanic == MapMechanic.ElectricGrid)
                    {
                        particle.transform.localPosition = new Vector3((i % 2 == 0 ? -2.6f : 2.6f) + Mathf.Sin(i * 2.3f) * 1.1f, 0.28f + Mathf.Repeat(i * 0.17f + elapsed * 3, 0.45f));
                        particle.transform.localScale = new Vector3(0.07f, 0.23f, 1);
                        particle.transform.localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? -1 : 1) * 40);
                    }
                    else if (Mechanic == MapMechanic.IceSlick)
                    {
                        particle.transform.localPosition = new Vector3(Mathf.Repeat(i * 1.71f, 10.2f) - 5.1f, 0.23f + Mathf.Sin(elapsed * 4 + i) * 0.035f);
                        particle.transform.localScale = new Vector3(0.07f, 0.18f, 1);
                        particle.transform.localRotation = Quaternion.Euler(0, 0, 35);
                    }
                    else if (Mechanic == MapMechanic.VineSweep)
                    {
                        particle.transform.localScale = new Vector3(0.11f, 0.32f, 1);
                        particle.transform.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? 35 : -35);
                    }
                    else if (Mechanic == MapMechanic.CrystalQuake)
                        particle.transform.localScale = new Vector3(0.11f, 0.25f, 1);
                }
            }
        }

        private void ApplyHazard()
        {
            float direction = cycle % 2 == 0 ? 1 : -1;
            if (Mechanic == MapMechanic.CrystalQuake) plank.Body.AddTorque(Mathf.Sin(elapsed*18)*2.5f*Power);
            if (Mechanic == MapMechanic.PropellerBlast) plank.Body.AddTorque(Mathf.Sin(elapsed*6)*1.5f*Power);
            foreach (var player in players)
            {
                if (!player.State.ControlsEnabled || player.State.IsHurt) continue;
                Vector2 local = plank.transform.InverseTransformPoint(player.Body.position);
                switch (Mechanic)
                {
                    case MapMechanic.VineSweep:
                    case MapMechanic.SpiritSweep:
                        float x = zones[0].transform.localPosition.x;
                        float top = Mechanic == MapMechanic.SpiritSweep ? 1.35f : 1.05f;
                        if (Mathf.Abs(local.x-x) < 0.85f && local.y < top && local.y > -0.5f)
                            Hit(player, new Vector2(direction*2.8f,1.5f), Mechanic == MapMechanic.SpiritSweep ? 12 : 8);
                        break;
                    case MapMechanic.IceSlick:
                        player.Movement.SurfaceGrip = 0.22f;
                        break;
                    case MapMechanic.LavaJets:
                        if (Mathf.Min(Mathf.Abs(local.x-2.6f),Mathf.Abs(local.x+2.6f)) < 0.75f && local.y < 2.35f && local.y > -0.4f)
                            Hit(player,new Vector2(Mathf.Sign(local.x)*0.9f,3.2f),16);
                        break;
                    case MapMechanic.Sandstorm:
                        player.Body.AddForce(Vector2.right*direction*5*Power*player.Body.mass);
                        break;
                    case MapMechanic.ElectricGrid:
                        if (player.Ground.IsGrounded && Mathf.Min(Mathf.Abs(local.x-2.6f),Mathf.Abs(local.x+2.6f)) < 1.2f)
                            Hit(player,Vector2.up*2.4f,18);
                        break;
                    case MapMechanic.Updraft:
                        if (Mathf.Min(Mathf.Abs(local.x-2.6f),Mathf.Abs(local.x+2.6f)) < 1.25f && local.y < 4)
                            player.Body.AddForce(Vector2.up*(10.5f+Power)*player.Body.mass);
                        break;
                    case MapMechanic.TidalCurrent:
                        player.Body.AddForce(new Vector2(direction*4.5f*Power,Mathf.Sin(elapsed*2)*1.5f)*player.Body.mass);
                        break;
                    case MapMechanic.PropellerBlast:
                        player.Body.AddForce(new Vector2(direction*6.2f*Power,Mathf.Sin(elapsed*8)*1.6f)*player.Body.mass);
                        break;
                }
            }
        }
        private void Hit(PlayerRig player, Vector2 impulse, int damage)
        {
            if (elapsed < nextHit[player.Index] || player.Health.Invulnerable) return;
            nextHit[player.Index] = elapsed + 0.85f;
            player.Health.ApplyHazardDamage(damage + (int)SessionSettings.Difficulty*2);
            player.Body.AddForce(impulse*Mathf.Min(Power,2),ForceMode2D.Impulse);
        }
        private void OnDestroy()
        {
            if (visualRoot != null) Destroy(visualRoot);
            if (players != null) foreach (var player in players) if (player != null) player.Movement.SurfaceGrip = 1;
        }
    }
}
