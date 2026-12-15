using System.Collections;
using System.Linq;
using BalanceBound.Audio;
using BalanceBound.Core;
using BalanceBound.Gameplay;
using BalanceBound.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BalanceBound.Tests
{
    public sealed class GameModeTests
    {
        private GameMode previous;
        private Difficulty difficulty;
        private int classicRounds, competitiveRounds;
        private float bestClassic, bestCompetitive;
        private bool hadClassic, hadCompetitive;
        [SetUp] public void Setup()
        {
            previous = SessionSettings.Mode; difficulty = SessionSettings.Difficulty;
            classicRounds = SessionSettings.ClassicRounds; competitiveRounds = SessionSettings.CompetitiveRounds;
            hadClassic = PlayerPrefs.HasKey("BalanceBound.Best.Classic"); bestClassic = PlayerPrefs.GetFloat("BalanceBound.Best.Classic");
            hadCompetitive = PlayerPrefs.HasKey("BalanceBound.Best.Competitive"); bestCompetitive = PlayerPrefs.GetFloat("BalanceBound.Best.Competitive");
            SessionSettings.Difficulty = Difficulty.Balanced;
        }
        private static IEnumerator Load(GameMode mode)
        {
            SessionSettings.Mode = mode;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.Gameplay);
            yield return new WaitForSecondsRealtime(3);
            foreach (var player in Object.FindAnyObjectByType<GameManager>().Players) player.Input.SetSimulationInput(0, false, false);
        }
        [UnityTest]
        public IEnumerator DifficultiesScaleRealHazardsAndClearOnRetry()
        {
            SessionSettings.Difficulty = Difficulty.Extreme;
            yield return Load(GameMode.Classic);
            var game = Object.FindAnyObjectByType<GameManager>();
            foreach (var player in game.Players) player.Fall.Armed = false;
            Time.timeScale = 3;
            yield return new WaitForSeconds(4.05f);
            Time.timeScale = 1;
            Assert.That(Object.FindObjectsByType<Rigidbody2D>().Any(b => b.name.StartsWith("Pooled falling pebble")), Is.True);
            Assert.That(Mathf.Abs(game.Dynamic.Wind), Is.GreaterThan(0.1f));
            Assert.That(game.Plank.JointIntact, Is.True);
            float lastWind = 0, lastInterval = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                SessionSettings.Difficulty = (Difficulty)i; game.Dynamic.SetStage(1);
                Assert.That(game.Dynamic.WindStrength, Is.GreaterThan(lastWind));
                Assert.That(game.Dynamic.DropInterval, Is.LessThan(lastInterval));
                lastWind = game.Dynamic.WindStrength; lastInterval = game.Dynamic.DropInterval;
            }
            game.Dynamic.SetStage(5);
            Assert.That(game.Dynamic.WindStrength, Is.GreaterThan(lastWind));
            Assert.That(game.Dynamic.DropInterval, Is.LessThan(lastInterval));
            game.Restart();
            Assert.That(game.Dynamic.Wind, Is.Zero);
            Assert.That(Object.FindObjectsByType<Rigidbody2D>().Any(b => b.name.StartsWith("Pooled falling pebble")), Is.False);
            Assert.That(game.Players.All(p => p.Health.Lives == 3), Is.True);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest]
        public IEnumerator ClassicClearsAtThirtyThenFortyFiveThenSixtyWithoutStoppingPhysics()
        {
            SessionSettings.ClassicRounds = 3;
            yield return Load(GameMode.Classic);
            var game = Object.FindAnyObjectByType<GameManager>();
            var position = game.Players[0].Body.position;
            float intensity = Object.FindAnyObjectByType<AudioManager>().Intensity;
            game.AdvanceRoundClock(29 - game.RoundElapsed);
            Assert.That(game.CurrentRound, Is.EqualTo(1));
            game.AdvanceRoundClock(1);
            Assert.That(game.CurrentRound, Is.EqualTo(2));
            Assert.That(game.CompletedRounds, Is.EqualTo(1));
            Assert.That(game.RoundRemaining, Is.EqualTo(45).Within(0.01));
            Assert.That(game.States.State, Is.EqualTo(RoundState.Playing));
            Assert.That(game.Players[0].Body.position, Is.EqualTo(position));
            Assert.That(game.Players[0].Body.simulated, Is.True);
            Assert.That(game.Announcement, Does.Contain("ROUND 1 CLEAR"));
            Assert.That(Object.FindAnyObjectByType<AudioManager>().Intensity, Is.GreaterThan(intensity));
            game.AdvanceRoundClock(45);
            Assert.That(game.CurrentRound, Is.EqualTo(3));
            Assert.That(game.RoundRemaining, Is.EqualTo(60).Within(0.01));
            Assert.That(game.States.State, Is.EqualTo(RoundState.Playing));
            game.AdvanceRoundClock(60);
            Assert.That(game.CompletedRounds, Is.EqualTo(3));
            Assert.That(game.States.State, Is.EqualTo(RoundState.Victory));
            Assert.That(Object.FindObjectsByType<Text>().Any(t => t.text == "ALL ROUNDS CLEAR!"), Is.True);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest]
        public IEnumerator RecoveryHeartsUseRealTriggersAndWorkInBothModes()
        {
            foreach (var mode in new[] { GameMode.Classic, GameMode.Competitive })
            {
                yield return Load(mode);
                var game = Object.FindAnyObjectByType<GameManager>();
                game.Players[0].Fall.Fall();
                yield return new WaitForSecondsRealtime(1.35f);
                Assert.That(game.Players[0].Health.Lives, Is.EqualTo(2));
                var heart = Object.FindObjectsByType<HeartPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();
                heart.Spawn(game.Players[0].Body.position);
                for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
                Assert.That(game.Players[0].Health.Lives, Is.EqualTo(3));
                Assert.That(game.Pickups.Collected, Is.EqualTo(1));
                Assert.That(heart.gameObject.activeSelf, Is.False);
                Assert.That(game.Players[0].Health.RestoreLife(), Is.False, "Recovery cannot exceed three lives.");
                foreach (var player in game.Players) player.Fall.Armed = false;
                game.Pickups.ResetPickups();
                Time.timeScale = 4;
                yield return new WaitForSeconds(12.2f);
                Time.timeScale = 1;
                Assert.That(Object.FindObjectsByType<HeartPickup>().Length, Is.GreaterThan(0), "A recovery heart must spawn periodically.");
            }
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest]
        public IEnumerator CompetitiveScoresRoundsAutoContinuesAndShowsVictoryAfterTwoWins()
        {
            SessionSettings.CompetitiveRounds = 3;
            yield return Load(GameMode.Competitive);
            var game = Object.FindAnyObjectByType<GameManager>();
            for (int round = 0; round < 2; round++)
            {
                for (int life = 0; life < 3; life++)
                {
                    game.Players[1].Fall.Fall();
                    yield return new WaitForSecondsRealtime(1.4f);
                    if (life < 2)
                    {
                        Assert.That(game.States.State, Is.EqualTo(RoundState.Playing));
                        Assert.That(game.Players[1].Health.Lives, Is.EqualTo(2 - life));
                    }
                }
                Assert.That(game.RoundWins[0], Is.EqualTo(round + 1));
                if (round == 0)
                {
                    Assert.That(game.States.State, Is.EqualTo(RoundState.RoundOver));
                    yield return new WaitForSecondsRealtime(5.1f);
                    Assert.That(game.States.State, Is.EqualTo(RoundState.Playing));
                    Assert.That(game.CurrentRound, Is.EqualTo(2));
                    Assert.That(game.Players.All(p => p.Health.Lives == 3), Is.True);
                }
            }
            Assert.That(game.States.State, Is.EqualTo(RoundState.Victory));
            Assert.That(game.Winner, Is.EqualTo(0));
            Assert.That(Object.FindObjectsByType<Text>().Any(t => t.text == "PLAYER 1 WINS!"), Is.True);
            Assert.That(Object.FindObjectsByType<Button>().Any(b => b.name == "Rematch"), Is.True);
            game.Restart();
            Assert.That(game.RoundWins.Sum(), Is.Zero);
            Assert.That(game.CurrentRound, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest]
        public IEnumerator ModeGuidesCannotStartGamesAndOnlyPlayOpensMatchOptions()
        {
            yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu);
            yield return null;
            var ui = Object.FindAnyObjectByType<UIManager>();
            Assert.That(Object.FindObjectsByType<Button>().Length, Is.EqualTo(5), "Home mode cards must be informational.");
            ui.ShowModes();
            Assert.That(Object.FindObjectsByType<Button>().Length, Is.EqualTo(3));
            ui.ShowModeGuide(GameMode.Classic);
            Assert.That(ui.CurrentScreen, Is.EqualTo("ModeGuide"));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneCatalog.MainMenu));
            Assert.That(Object.FindObjectsByType<Button>().Length, Is.EqualTo(1));
            ui.ShowModeGuide(GameMode.Competitive);
            Assert.That(Object.FindObjectsByType<Text>().Any(t => t.text.Contains("Three lives each")), Is.True);
            ui.ShowMainMenu();
            Object.FindObjectsByType<Button>().Single(b => b.name == "Play").onClick.Invoke();
            Assert.That(ui.CurrentScreen, Is.EqualTo("MatchOptions"));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneCatalog.MainMenu));
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1; SessionSettings.Mode = previous; SessionSettings.Difficulty = difficulty;
            SessionSettings.ClassicRounds = classicRounds; SessionSettings.CompetitiveRounds = competitiveRounds;
            if (hadClassic) PlayerPrefs.SetFloat("BalanceBound.Best.Classic", bestClassic); else PlayerPrefs.DeleteKey("BalanceBound.Best.Classic");
            if (hadCompetitive) PlayerPrefs.SetFloat("BalanceBound.Best.Competitive", bestCompetitive); else PlayerPrefs.DeleteKey("BalanceBound.Best.Competitive");
            yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu);
        }
    }
}