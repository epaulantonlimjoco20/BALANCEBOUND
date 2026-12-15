using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BalanceBound.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using BalanceBound.Gameplay;

namespace BalanceBound.Core
{
    /// <summary>Opt-in executable acceptance run; never attached during ordinary play.</summary>
    public sealed class DesktopSmokeTest : MonoBehaviour
    {
        [Serializable]
        private sealed class Report
        {
            public string status, platform, architecture, checkpoint;
            public string graphicsDevice;
            public int frames, checks;
            public int mapsVerified;
            public float averageFps, worstFrameMs, maximumPivotDrift;
            public string[] errors;
        }

        private readonly Report report = new Report();
        private readonly List<string> errors = new List<string>();
        private string output;
        private bool hadBest;
        private float savedBest;
        private bool hadCompetitiveBest;
        private float competitiveBest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "--balancebound-qa");
            if (index < 0 || index + 1 >= arguments.Length) return;
            var root = new GameObject("Opt-in desktop acceptance run");
            DontDestroyOnLoad(root);
            root.AddComponent<DesktopSmokeTest>().output = Path.GetFullPath(arguments[index + 1]);
        }

        private IEnumerator Start()
        {
            report.platform = Application.platform.ToString();
            report.architecture = SystemInfo.processorType;
            report.graphicsDevice = SystemInfo.graphicsDeviceName + " / " + SystemInfo.graphicsDeviceType;
            hadBest = PlayerPrefs.HasKey("BalanceBound.Best.Classic");
            savedBest = PlayerPrefs.GetFloat("BalanceBound.Best.Classic");
            hadCompetitiveBest = PlayerPrefs.HasKey("BalanceBound.Best.Competitive");
            competitiveBest = PlayerPrefs.GetFloat("BalanceBound.Best.Competitive");
            Application.logMessageReceived += Log;
            IEnumerator run = Run();
            while (true)
            {
                bool next;
                try { next = run.MoveNext(); }
                catch (Exception exception) { errors.Add(exception.ToString()); Finish(false); yield break; }
                if (!next) break;
                yield return run.Current;
            }
            Finish(errors.Count == 0);
        }

        private IEnumerator Run()
        {
            report.checkpoint = "menu and bundled content";
            yield return null;
            Check(SceneManager.GetActiveScene().name == SceneCatalog.MainMenu, "Executable must boot at MainMenu.");
            Check(FindAnyObjectByType<UIManager>().CurrentScreen == "MainMenu", "Main menu did not initialize.");
            Check(Resources.Load<Material>("BalanceBoundUI").shader.isSupported, "UI shader is missing from the executable.");
            foreach (var label in FindObjectsByType<Text>())
            {
                Check(label.font != null && (label.font.name == "BalanceText" || label.font.name == "BalancePixel"), "Bundled menu font missing.");
                Check(label.material.shader.isSupported && !label.material.shader.name.Contains("InternalErrorShader"), "Text shader is missing from the executable.");
                foreach (char glyph in label.text)
                    if (!char.IsWhiteSpace(glyph)) Check(label.font.HasCharacter(glyph), "Missing font glyph: " + glyph);
            }
            Check(Resources.LoadAll<AudioClip>("SFX").Length == 23, "Sound effect resources missing.");
            Check(Resources.Load<AudioClip>("Music/BalanceLoop") != null, "Music resource missing.");
            yield return new WaitForEndOfFrame();
            CaptureAndCheck("MainMenu.png");
            var ui = FindAnyObjectByType<UIManager>();
            Check(FindObjectsByType<Button>().Length == 5, "Home mode cards must not be clickable.");
            ui.ShowModes(); yield return new WaitForEndOfFrame(); CaptureAndCheck("ModeLibrary.png");
            Check(FindObjectsByType<Button>().Length == 3, "Only Classic and Competitive guides should be listed.");
            ui.ShowModeGuide(GameMode.Classic); yield return new WaitForEndOfFrame(); CaptureAndCheck("ClassicGuide.png");
            ui.ShowModeGuide(GameMode.Competitive); yield return new WaitForEndOfFrame(); CaptureAndCheck("CompetitiveGuide.png");
            Check(SceneManager.GetActiveScene().name == SceneCatalog.MainMenu, "Reading a guide must not start a game.");
            ui.ShowControls(); yield return new WaitForEndOfFrame(); CaptureAndCheck("Controls.png");
            ui.ShowMainMenu();
            SessionSettings.Mode = GameMode.Classic;
            SessionSettings.SelectedMap = 0;
            SessionSettings.Difficulty = Difficulty.Balanced;
            SessionSettings.ClassicRounds = 3;
            SessionSettings.Devices[0] = SessionSettings.Devices[1] = -1;
            Click("Play");
            yield return null;
            Check(ui.CurrentScreen == "MatchOptions", "Play must open match options.");
            yield return new WaitForEndOfFrame(); CaptureAndCheck("MatchOptions.png");
            Click("Continue");
            yield return null;
            Check(ui.CurrentScreen == "MapSelection", "Match options must lead to map selection.");
            Check(FindObjectsByType<Button>().Count(b => b.name.StartsWith("Map: ")) == 12, "Map selection must contain eleven maps and Random.");
            yield return new WaitForEndOfFrame(); CaptureAndCheck("MapSelection.png");
            Click("Continue");
            float deadline = Time.realtimeSinceStartup + 10;
            while (SceneManager.GetActiveScene().name != SceneCatalog.PlayerSetup && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
            Check(SceneManager.GetActiveScene().name == SceneCatalog.PlayerSetup, "Setup navigation failed.");
            FindObjectsByType<Button>().First(b => b.name == "Ready up").onClick.Invoke();
            yield return null;
            FindObjectsByType<Button>().Single(b => b.name == "Ready up").onClick.Invoke();
            yield return null;
            Check(FindObjectsByType<Button>().Single(b => b.name == "Start game").interactable, "Ready players cannot start.");
            Click("Start game");
            deadline = Time.realtimeSinceStartup + 10;
            while (SceneManager.GetActiveScene().name != SceneCatalog.Gameplay && Time.realtimeSinceStartup < deadline) yield return null;
            yield return new WaitForSecondsRealtime(3);
            var game = FindAnyObjectByType<GameManager>();
            Check(game != null && game.States.State == RoundState.Playing, "Round did not start.");
            foreach (var player in game.Players)
            {
                player.Input.SetSimulationInput(0, false, false);
                Check(Mathf.Abs(player.Body.position.x - player.Spawn.x) < 0.15f && player.Ground.IsGrounded, "Invalid initial player placement.");
                Check(player.Health.Current == 100, "Round did not start at full HP.");
            }
            report.checkpoint = "movement and real jump";
            float blueX = game.Players[0].Body.position.x, greenX = game.Players[1].Body.position.x;
            game.Players[0].Input.SetSimulationInput(-0.5f, false, false);
            game.Players[1].Input.SetSimulationInput(0.5f, false, false);
            yield return new WaitForSeconds(0.3f);
            Check(game.Players[0].Body.position.x < blueX - 0.08f && game.Players[1].Body.position.x > greenX + 0.08f, "Independent movement failed.");
            foreach (var player in game.Players) player.Input.SetSimulationInput(0, false, false);
            game.Restart();
            yield return new WaitForSecondsRealtime(2.8f);
            game.Players[0].Input.SetSimulationInput(0, true, true);
            yield return new WaitForSeconds(0.12f);
            Check(game.Players[0].Body.linearVelocity.y > 1 && !game.Players[0].State.IsHurt, "Jump did not produce an upward physical impulse.");
            game.Players[0].Input.SetSimulationInput(0, false, false);
            game.Restart();
            yield return new WaitForSecondsRealtime(3);
            game.Pause();
            float timer = game.Timer.Seconds;
            yield return new WaitForSecondsRealtime(0.2f);
            Check(game.Timer.Seconds == timer && Time.timeScale == 0, "Pause failed to freeze round time.");
            game.Resume();
            report.checkpoint = "600 frame executable stability profile";
            float elapsed = 0;
            report.frames = 600;
            for (int frame = 0; frame < report.frames; frame++)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                report.worstFrameMs = Mathf.Max(report.worstFrameMs, Time.unscaledDeltaTime * 1000);
                report.maximumPivotDrift = Mathf.Max(report.maximumPivotDrift, game.Plank.Body.position.magnitude);
                Check(game.Plank.JointIntact && game.Plank.Body.position.magnitude < 0.04f, "Hinge detached or drifted.");
                Check(game.States.State == RoundState.Playing, "Idle round failed during profile.");
            }
            report.averageFps = report.frames / Mathf.Max(0.001f, elapsed);
            report.checkpoint = "responsive HUD at 4:3 and 16:9";
            Screen.SetResolution(960, 720, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.6f);
            ValidateCorners();
            yield return new WaitForEndOfFrame();
            CaptureAndCheck("Gameplay-4x3.png");
            yield return new WaitForSecondsRealtime(0.2f);
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.6f);
            ValidateCorners();
            yield return new WaitForEndOfFrame();
            CaptureAndCheck("Gameplay-16x9.png");
            yield return new WaitForSecondsRealtime(0.2f);
            report.checkpoint = "fall, complete hurt and retry";
            game.Players[0].Body.position = new Vector2(-3.2f, -3.4f);
            yield return new WaitForSecondsRealtime(0.16f);
            Check(game.States.State == RoundState.Playing && game.Players[0].State.IsHurt, "The first fall must keep the match running.");
            Check(game.Players[0].Health.Lives == 2, "A fall must remove exactly one life.");
            Check(game.Players[0].Health.Current == 0, "Fallen player retained HP.");
            yield return new WaitForSecondsRealtime(1.3f);
            Check(!game.Players[0].State.IsHurt && game.Players[0].Health.Current == 100, "A surviving player must respawn.");
            game.Players[0].Fall.Fall(); yield return new WaitForSecondsRealtime(1.35f);
            game.Players[0].Fall.Fall(); yield return new WaitForSecondsRealtime(1.5f);
            Check(game.States.State == RoundState.GameOver && game.FallenPlayer == 0, "Fall did not reach game over.");
            Check(game.Players[0].GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime >= 1, "Hurt was interrupted.");
            game.Restart();
            yield return new WaitForSecondsRealtime(2.8f);
            Check(game.States.State == RoundState.Playing && Time.timeScale == 1, "Retry did not resume.");
            foreach (var player in game.Players)
                Check(Mathf.Abs(player.Body.position.x - player.Spawn.x) < 0.15f && player.Ground.IsGrounded && !player.State.IsHurt, "Retry did not restore a grounded player.");
            Check(game.Players.All(player => player.Health.Current == 100), "Retry did not restore HP.");
            Check(game.Players.All(player => player.Health.Lives == 3), "Retry did not restore three lives.");
            report.checkpoint = "recovery pickup and seamless Classic round clears";
            game.Players[0].Fall.Fall(); yield return new WaitForSecondsRealtime(1.35f);
            var recovery = FindObjectsByType<HeartPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();
            recovery.Spawn(game.Players[0].Body.position);
            for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
            Check(game.Players[0].Health.Lives == 3 && game.Pickups.Collected == 1, "A real pickup trigger must restore one life.");
            game.AdvanceRoundClock(Mathf.Max(0, 30 - game.RoundElapsed));
            Check(game.CurrentRound == 2 && game.States.State == RoundState.Playing && game.Plank.Body.simulated, "Round 1 must clear without stopping gameplay.");
            yield return new WaitForSecondsRealtime(0.15f);
            yield return new WaitForEndOfFrame(); CaptureAndCheck("Classic-RoundClear.png");
            game.AdvanceRoundClock(45);
            Check(game.CurrentRound == 3, "Round 2 must last 45 seconds.");
            game.AdvanceRoundClock(60);
            Check(game.States.State == RoundState.Victory && game.CompletedRounds == 3, "The chosen Classic run must finish after all rounds clear.");
            yield return new WaitForEndOfFrame(); CaptureAndCheck("Classic-Victory.png");
            report.checkpoint = "Competitive victory and rematch";
            SessionSettings.Mode = GameMode.Competitive; SessionSettings.CompetitiveRounds = 1;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.Gameplay);
            yield return new WaitForSecondsRealtime(3);
            game = FindAnyObjectByType<GameManager>();
            foreach (var player in game.Players) player.Input.SetSimulationInput(0, false, false);
            for (int life = 0; life < 3; life++) { game.Players[1].Fall.Fall(); yield return new WaitForSecondsRealtime(1.4f); }
            Check(game.States.State == RoundState.Victory && game.Winner == 0 && game.RoundWins[0] == 1, "Competitive must award the match to the surviving player.");
            Check(FindObjectsByType<Text>().Any(t => t.text == "PLAYER 1 WINS!"), "Competitive needs a clear winner announcement.");
            yield return new WaitForEndOfFrame(); CaptureAndCheck("Competitive-Victory.png");
            Click("Rematch");
            Check(game.RoundWins.Sum() == 0 && game.Players.All(p => p.Health.Lives == 3), "Rematch must clear scores and restore lives.");
            report.checkpoint = "eleven rendered arenas, unique music and live hazard pulses";
            SessionSettings.Mode = GameMode.Classic; SessionSettings.ClassicRounds = 0;
            SessionSettings.Difficulty = Difficulty.Extreme;
            var audio = game.GetComponent<BalanceBound.Audio.AudioManager>();
            var clips = new HashSet<AudioClip>();
            for (int map = 0; map < MapCatalog.Count; map++)
            {
                SessionSettings.SelectedMap = map; game.Restart();
                yield return new WaitForSecondsRealtime(2.8f);
                Check(SessionSettings.ActiveMap == map, "Wrong resolved arena " + map);
                Check(game.GetComponent<MapEnvironment>().CurrentBackground == MapCatalog.Background(map), "Background did not change " + map);
                Check(audio.ScoreMap == map && audio.TrackTitle == MapCatalog.All[map].Music, "Wrong arena soundtrack " + map);
                Check(game.Plank.transform.Find("Iron-banded timber").GetComponent<SpriteRenderer>().sprite == ArenaSurfaceArt.Beam(map), "Wrong arena platform " + map);
                Check(game.Plank.Hinge.connectedBody.transform.Find("Weathered stone support").GetComponent<SpriteRenderer>().sprite == ArenaSurfaceArt.Support(map), "Wrong arena support " + map);
                Check(!FindObjectsByType<Text>().Any(t => t.text.Contains(MapCatalog.All[map].Music)), "Soundtrack titles should not appear in the arena HUD " + map);
                Check(clips.Add(BalanceBound.Audio.MapScore.Loop(map,0)), "Arena reuses another soundtrack " + map);
                Check(game.States.State == RoundState.Playing, "Arena did not start " + map);
                Check(!game.Players[0].GetComponentInChildren<Animator>().GetComponent<SpriteRenderer>().flipX, "Player 1 must start facing right.");
                Check(game.Players[1].GetComponentInChildren<Animator>().GetComponent<SpriteRenderer>().flipX, "Player 2 must start facing left.");
                foreach (var player in game.Players) { player.Fall.Armed = false; player.Input.SetSimulationInput(0,false,false); }
                yield return new WaitForEndOfFrame(); CaptureAndCheck("Map-" + MapCatalog.All[map].Key + ".png");
                if (map > 0)
                {
                    Time.timeScale = 4;
                    deadline = Time.realtimeSinceStartup + 5;
                    while (!game.Dynamic.MapHazards.Warning && Time.realtimeSinceStartup < deadline) yield return null;
                    Check(game.Dynamic.MapHazards.Warning, "Arena has no visible warning phase " + map);
                    yield return new WaitForSecondsRealtime(0.12f);
                    yield return new WaitForEndOfFrame(); CaptureAndCheck("Warning-" + MapCatalog.All[map].Key + ".png");
                    while (!game.Dynamic.MapHazards.PulseActive && Time.realtimeSinceStartup < deadline) yield return null;
                    Check(game.Dynamic.MapHazards.PulseActive, "Arena hazard never activated " + map);
                    Check(game.Dynamic.MapHazards.PulsesStarted > 0 && game.Dynamic.MapHazards.Notice.Length > 0, "Arena hazard has no warning or behavior " + map);
                    yield return new WaitForSecondsRealtime(0.12f);
                    yield return new WaitForEndOfFrame(); CaptureAndCheck("Hazard-" + MapCatalog.All[map].Key + ".png");
                    game.Pause(); int pulses = game.Dynamic.MapHazards.PulsesStarted;
                    yield return new WaitForSecondsRealtime(0.1f);
                    Check(game.Dynamic.MapHazards.PulsesStarted == pulses, "Arena hazards continued during pause " + map);
                }
                else
                {
                    Time.timeScale = 4;
                    deadline = Time.realtimeSinceStartup + 5;
                    while (!game.Dynamic.DropWarning && Time.realtimeSinceStartup < deadline) yield return null;
                    Check(game.Dynamic.DropWarning, "Falling objects need a visible warning.");
                    yield return new WaitForSecondsRealtime(0.12f);
                    yield return new WaitForEndOfFrame(); CaptureAndCheck("FallingHazard-Warning.png");
                    while (game.Dynamic.DropWarning && Time.realtimeSinceStartup < deadline) yield return null;
                    Time.timeScale = 1;
                    yield return new WaitForSecondsRealtime(0.55f);
                    var rim = FindObjectsByType<SpriteRenderer>().FirstOrDefault(r => r.name == "Hazard bright rim");
                    Check(rim != null && rim.sharedMaterial.shader.isSupported, "Falling hazard silhouette shader is missing.");
                    Check(rim.sortingOrder > 8 && rim.color.a > 0.9f, "Falling hazards need an opaque foreground rim.");
                    yield return new WaitForEndOfFrame(); CaptureAndCheck("FallingHazard-Visible.png");
                }
                Time.timeScale = 1; report.mapsVerified++;
            }
            SessionSettings.SelectedMap = MapCatalog.RandomChoice; game.Restart();
            yield return new WaitForSecondsRealtime(2.8f);
            int randomMap = SessionSettings.ActiveMap;
            Check(randomMap >= 0 && randomMap < 11, "Random chose an invalid arena.");
            game.AdvanceRoundClock(30); game.AdvanceRoundClock(45);
            Check(SessionSettings.ActiveMap == randomMap && game.CurrentRound == 3, "Random arena changed between Classic rounds.");
            Check(game.GetComponent<MapEnvironment>().CurrentBackground == MapCatalog.Background(randomMap), "Random did not apply its arena.");
            report.checkpoint = "complete";
        }

        private static void Click(string name) { FindObjectsByType<Button>().Single(b => b.name == name).onClick.Invoke(); }
        private void ValidateCorners()
        {
            var corners = new Vector3[4];
            foreach (var image in FindObjectsByType<Image>().Where(i => i.name.EndsWith("status card")))
            {
                image.rectTransform.GetWorldCorners(corners);
                Check(corners[0].x >= 0 && corners[2].x <= Screen.width && corners[0].y >= 0 && corners[2].y <= Screen.height, "Corner HUD extends outside the resized window.");
            }
        }
        private void CaptureAndCheck(string filename)
        {
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            var pixels = texture.GetPixels32();
            int magenta = 0;
            for (int i = 0; i < pixels.Length; i += 4)
                if (pixels[i].r == 255 && pixels[i].g == 0 && pixels[i].b == 255) magenta++;
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(output), filename), texture.EncodeToPNG());
            Destroy(texture);
            Check(magenta < 20, "Screenshot contains missing-shader magenta pixels: " + filename);
        }
        private void Check(bool passed, string message)
        {
            report.checks++;
            if (!passed) throw new InvalidOperationException(message);
        }
        private void Log(string message, string trace, LogType type)
        { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message + "\n" + trace); }
        private void Finish(bool passed)
        {
            Application.logMessageReceived -= Log;
            if (hadBest) PlayerPrefs.SetFloat("BalanceBound.Best.Classic", savedBest); else PlayerPrefs.DeleteKey("BalanceBound.Best.Classic");
            if (hadCompetitiveBest) PlayerPrefs.SetFloat("BalanceBound.Best.Competitive", competitiveBest); else PlayerPrefs.DeleteKey("BalanceBound.Best.Competitive");
            Time.timeScale = 1;
            report.status = passed ? "passed" : "failed";
            report.errors = errors.ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output, JsonUtility.ToJson(report, true));
            Application.Quit(passed ? 0 : 1);
        }
    }
}
