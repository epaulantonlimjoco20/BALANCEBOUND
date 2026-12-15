using System.Collections;
using System.Linq;
using BalanceBound.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BalanceBound.Tests
{
    public sealed class FeedbackAndHealthTests
    {
        private GameManager game;
        private GameMode mode;
        private bool hadBest;
        private float best;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            mode = SessionSettings.Mode;
            SessionSettings.Mode = GameMode.Classic;
            SessionSettings.Difficulty = Difficulty.Balanced;
            hadBest = PlayerPrefs.HasKey(SessionSettings.BestKey); best = SessionSettings.Best;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.Gameplay);
            yield return new WaitForSecondsRealtime(3);
            game = Object.FindAnyObjectByType<GameManager>();
            foreach (var player in game.Players) player.Input.SetSimulationInput(0, false, false);
        }

        [UnityTest]
        public IEnumerator RealHardLandingDamagesHPAndRetryRestoresIt()
        {
            var player = game.Players[0];
            player.Health.ApplyImpact(7.4f);
            Assert.That(player.Health.Current, Is.EqualTo(100), "Light contacts and ordinary jumps must be harmless.");
            player.Body.position = new Vector2(-3.2f, 1.8f);
            player.Body.linearVelocity = Vector2.down * 11;
            for (int i = 0; i < 12; i++) yield return new WaitForFixedUpdate();
            Assert.That(player.Health.Current, Is.LessThan(100), "A real high-speed landing must damage the bubble.");
            Assert.That(player.Health.Current, Is.GreaterThan(0));
            Assert.That(Object.FindObjectsByType<AudioSource>().Any(s => s.clip != null && s.clip.name == "Damage"), Is.True);
            int afterImpact = player.Health.Current;
            player.Health.ApplyImpact(11);
            Assert.That(player.Health.Current, Is.EqualTo(afterImpact), "One collision manifold must not drain HP repeatedly.");
            game.Restart();
            Assert.That(game.Players.All(p => p.Health.Current == 100), Is.True);
            yield return new WaitForSecondsRealtime(2.8f);
            player.Health.ApplyImpact(30);
            yield return null;
            Assert.That(player.Health.Current, Is.Zero);
            Assert.That(player.Health.DepletedByImpact, Is.True);
            Assert.That(player.State.IsHurt, Is.True);
            Assert.That(player.Health.Lives, Is.EqualTo(2));
            Assert.That(game.States.State, Is.EqualTo(RoundState.Playing));
            Assert.That(game.Players[1].State.ControlsEnabled, Is.True);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(player.State.IsHurt, Is.False);
            Assert.That(player.Health.Current, Is.EqualTo(100));
            Assert.That(player.Health.Lives, Is.EqualTo(2));
            Assert.That(player.Health.Invulnerable, Is.True);
            player.Health.ApplyImpact(30);
            Assert.That(player.Health.Current, Is.EqualTo(100), "Respawn protection must prevent immediate impact damage.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator StepsAndBubbleContactsUseDifferentSoundsAndHUDTracksLiveVitals()
        {
            game.Players[0].Input.SetSimulationInput(1, false, false);
            game.Players[1].Input.SetSimulationInput(-1, false, false);
            yield return new WaitForSeconds(0.5f);
            Assert.That(Object.FindObjectsByType<AudioSource>().Any(s => s.clip != null && s.clip.name.StartsWith("Step")), Is.True);
            foreach (var player in game.Players) player.Input.SetSimulationInput(0, false, false);
            game.Players[0].Body.position = new Vector2(-0.8f, 0.76f);
            game.Players[1].Body.position = new Vector2(0.8f, 0.76f);
            game.Players[0].Body.linearVelocity = Vector2.right * 3;
            game.Players[1].Body.linearVelocity = Vector2.left * 3;
            yield return new WaitForSeconds(0.18f);
            Assert.That(Object.FindObjectsByType<AudioSource>().Any(s => s.clip != null && s.clip.name == "Bump"), Is.True);
            var labels = Object.FindObjectsByType<Text>();
            Assert.That(labels.Count(t => t.text.StartsWith("LIVES ") && t.text.Contains("BUBBLE")), Is.EqualTo(2));
            Assert.That(labels.Any(t => t.text == "PLAYER 1 / BLUE"), Is.True);
            Assert.That(labels.Any(t => t.text == "PLAYER 2 / GREEN"), Is.True);
            var left = Object.FindObjectsByType<Image>().Single(i => i.name == "Blue status card").rectTransform;
            var right = Object.FindObjectsByType<Image>().Single(i => i.name == "Green status card").rectTransform;
            Assert.That(left.anchorMin, Is.EqualTo(new Vector2(0, 1)));
            Assert.That(right.anchorMin, Is.EqualTo(Vector2.one));
            Assert.That(game.Players.All(p => p.Health.Current == 100), Is.True, "Normal bubble bumps must be harmless.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (hadBest) PlayerPrefs.SetFloat("BalanceBound.Best.Classic", best); else PlayerPrefs.DeleteKey("BalanceBound.Best.Classic");
            SessionSettings.Mode = mode;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu);
        }
    }
}
