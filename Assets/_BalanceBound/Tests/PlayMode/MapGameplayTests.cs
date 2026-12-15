using System.Collections;
using System.Linq;
using BalanceBound.Audio;
using BalanceBound.Core;
using BalanceBound.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BalanceBound.Tests
{
    public sealed class MapGameplayTests
    {
        private int savedMap, savedRounds;
        private Difficulty savedDifficulty;
        private GameMode savedMode;
        private bool hadBest;
        private float savedBest;

        [SetUp]
        public void SaveSettings()
        {
            savedMap = SessionSettings.SelectedMap; savedRounds = SessionSettings.ClassicRounds;
            savedDifficulty = SessionSettings.Difficulty; savedMode = SessionSettings.Mode;
            hadBest = PlayerPrefs.HasKey("BalanceBound.Best.Classic"); savedBest = PlayerPrefs.GetFloat("BalanceBound.Best.Classic");
            SessionSettings.Mode = GameMode.Classic; SessionSettings.ClassicRounds = 0;
            SessionSettings.Devices[0] = SessionSettings.Devices[1] = -1;
        }

        [UnityTest]
        public IEnumerator SelectingMapsStaysInSetupAndPreservesTheMatchOptions()
        {
            SessionSettings.Difficulty = Difficulty.Volatile;
            SessionSettings.ClassicRounds = 7;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu); yield return null;
            var ui = Object.FindAnyObjectByType<UIManager>(); ui.ShowMapSelection(); yield return null;
            Assert.That(Object.FindObjectsByType<Button>().Count(b => b.name.StartsWith("Map: ")), Is.EqualTo(12));
            foreach (var map in MapCatalog.All)
            {
                Object.FindObjectsByType<Button>().Single(b => b.name == "Map: " + map.Name).onClick.Invoke();
                yield return null;
                Assert.That(MapCatalog.SelectedName, Is.EqualTo(map.Name));
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneCatalog.MainMenu));
                Assert.That(SessionSettings.ClassicRounds, Is.EqualTo(7));
                Assert.That(SessionSettings.Difficulty, Is.EqualTo(Difficulty.Volatile));
                Assert.That(Object.FindObjectsByType<Text>().Any(t => t.text.Contains(map.Music)), Is.False, "Arena selection should show no soundtrack title.");
            }
            Object.FindObjectsByType<Button>().Single(b => b.name == "Map: Random").onClick.Invoke(); yield return null;
            Assert.That(SessionSettings.SelectedMap, Is.EqualTo(MapCatalog.RandomChoice));
            Assert.That(Object.FindObjectsByType<Text>().Any(t => t.text.Contains("Rematch rolls again")), Is.True);
        }

        [UnityTest]
        public IEnumerator IceChangesTractionAndWaterChangesBuoyancyThenResetRestoresCastlePhysics()
        {
            SessionSettings.SelectedMap = 2; SessionSettings.Difficulty = Difficulty.Extreme;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.Gameplay);
            yield return new WaitForSecondsRealtime(2.8f);
            var game = Object.FindAnyObjectByType<GameManager>();
            foreach (var p in game.Players) { p.Fall.Armed = false; p.Input.SetSimulationInput(0,false,false); }
            var hazard = game.Dynamic.MapHazards;
            Time.timeScale = 4;
            float deadline = Time.realtimeSinceStartup + 5;
            while (!hazard.PulseActive && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(hazard.PulseActive, Is.True);
            Assert.That(game.Players.All(p => p.Movement.SurfaceGrip == 0.22f), Is.True);
            game.Pause(); int pulses = hazard.PulsesStarted;
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(hazard.PulsesStarted, Is.EqualTo(pulses));
            Assert.That(hazard.PulseActive, Is.True);
            game.Resume(); Time.timeScale = 4;
            while (hazard.PulseActive && Time.realtimeSinceStartup < deadline + 2) yield return null;
            Assert.That(game.Players.All(p => p.Movement.SurfaceGrip == 1), Is.True);
            Time.timeScale = 1;
            SessionSettings.SelectedMap = 7; game.Restart();
            Assert.That(game.Players.All(p => p.Body.gravityScale == 0.75f && p.Body.linearDamping == 0.85f), Is.True);
            Assert.That(game.GetComponent<MapEnvironment>().CurrentBackground, Is.SameAs(MapCatalog.Background(7)));
            Assert.That(game.GetComponent<AudioManager>().ScoreMap, Is.EqualTo(7));
            Assert.That(game.Plank.transform.Find("Iron-banded timber").GetComponent<SpriteRenderer>().sprite == ArenaSurfaceArt.Beam(7), Is.True, "Restart must switch to the underwater platform.");
            Assert.That(game.Plank.Hinge.connectedBody.transform.Find("Weathered stone support").GetComponent<SpriteRenderer>().sprite == ArenaSurfaceArt.Support(7), Is.True, "Restart must switch to the underwater support.");
            SessionSettings.SelectedMap = 0; game.Restart();
            Assert.That(game.Players.All(p => p.Body.gravityScale == 1 && p.Body.linearDamping == 0.05f && p.Movement.SurfaceGrip == 1), Is.True);
            Assert.That(game.Plank.transform.Find("Iron-banded timber").GetComponent<SpriteRenderer>().sprite == ArenaSurfaceArt.Beam(0), Is.True, "Restart must restore the castle material as well as physics.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RandomStaysOnOneArenaThroughSeamlessClassicRoundClears()
        {
            SessionSettings.SelectedMap = MapCatalog.RandomChoice; SessionSettings.Difficulty = Difficulty.Balanced;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.Gameplay);
            yield return new WaitForSecondsRealtime(2.8f);
            var game = Object.FindAnyObjectByType<GameManager>(); int chosen = SessionSettings.ActiveMap;
            Assert.That(chosen, Is.InRange(0,10));
            game.AdvanceRoundClock(30);
            game.AdvanceRoundClock(45);
            Assert.That(game.CurrentRound, Is.EqualTo(3));
            Assert.That(SessionSettings.ActiveMap, Is.EqualTo(chosen));
            Assert.That(game.GetComponent<MapEnvironment>().CurrentBackground, Is.SameAs(MapCatalog.Background(chosen)));
            Assert.That(game.GetComponent<AudioManager>().ScoreMap, Is.EqualTo(chosen));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            SessionSettings.SelectedMap = savedMap; SessionSettings.ResolveMapForMatch();
            SessionSettings.Difficulty = savedDifficulty; SessionSettings.ClassicRounds = savedRounds; SessionSettings.Mode = savedMode;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu); yield return null;
            if (hadBest) PlayerPrefs.SetFloat("BalanceBound.Best.Classic",savedBest); else PlayerPrefs.DeleteKey("BalanceBound.Best.Classic");
        }
    }
}
