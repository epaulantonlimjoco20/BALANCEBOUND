using System.Collections;
using System.Linq;
using BalanceBound.Core;
using BalanceBound.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BalanceBound.Tests
{
    public sealed class GameFlowTests
    {
        private UnityEngine.InputSystem.Keyboard temporaryKeyboard;
        private UnityEngine.InputSystem.Keyboard previousKeyboard;
        private UnityEngine.InputSystem.InputSettings.BackgroundBehavior previousBackground;
#if UNITY_EDITOR
        private UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
#endif
        private string savedBlueBindings, savedGreenBindings;
        private float savedBest;
        private bool hadBest;
        private GameMode previousMode;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousMode = SessionSettings.Mode;
            SessionSettings.Mode = GameMode.Classic;
            SessionSettings.Difficulty = Difficulty.Balanced;
            SessionSettings.ClassicRounds = 5;
            savedBlueBindings = PlayerPrefs.GetString("BalanceBound.Bindings.0", "");
            savedGreenBindings = PlayerPrefs.GetString("BalanceBound.Bindings.1", "");
            hadBest = PlayerPrefs.HasKey(SessionSettings.BestKey);
            savedBest = SessionSettings.Best;
            PlayerPrefs.DeleteKey("BalanceBound.Bindings.0");
            PlayerPrefs.DeleteKey("BalanceBound.Bindings.1");
            SessionSettings.Devices[0] = SessionSettings.Devices[1] = -1;
            var settings = UnityEngine.InputSystem.InputSystem.settings;
            previousBackground = settings.backgroundBehavior;
            settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            previousEditorInput = settings.editorInputBehaviorInPlayMode;
            settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            previousKeyboard = UnityEngine.InputSystem.Keyboard.current;
            temporaryKeyboard = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
            UnityEngine.InputSystem.InputSystem.EnableDevice(temporaryKeyboard);
            temporaryKeyboard.MakeCurrent();
            yield return null;
        }

        [UnityTest]
        public IEnumerator MenusReadySetupAndStartCreateARealTwoPlayerRound()
        {
            yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu);
            yield return null;
            Click("Play");
            yield return null;
            Assert.That(Object.FindAnyObjectByType<UIManager>().CurrentScreen, Is.EqualTo("MatchOptions"));
            Click("Continue");
            yield return null;
            Assert.That(Object.FindAnyObjectByType<UIManager>().CurrentScreen, Is.EqualTo("MapSelection"));
            Click("Continue");
            yield return WaitFor(SceneCatalog.PlayerSetup);
            var ready = Object.FindObjectsByType<Button>().Where(b => b.name == "Ready up").ToArray();
            Assert.That(ready.Length, Is.EqualTo(2));
            ready[0].onClick.Invoke();
            yield return null;
            Object.FindObjectsByType<Button>().Single(b => b.name == "Ready up").onClick.Invoke();
            yield return null;
            var start = Object.FindObjectsByType<Button>().Single(b => b.name == "Start game");
            Assert.That(start.interactable, Is.True);
            start.onClick.Invoke();
            yield return WaitFor(SceneCatalog.Gameplay);
            Assert.That(Object.FindAnyObjectByType<GameManager>(), Is.Not.Null);
            Assert.That(Object.FindObjectsByType<Canvas>().Length, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator G_FallPlaysHurtBeforeGameOverAndJ_RestartsClearEveryBody()
        {
            SessionSettings.Mode = GameMode.Classic;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.Gameplay);
            yield return null;
            var game = Object.FindAnyObjectByType<GameManager>();
            yield return Playing(game);
            foreach (var player in game.Players)
                Assert.That(Mathf.Abs(player.Body.position.x - player.Spawn.x), Is.LessThan(0.15f), "Round activation must preserve opposite spawn positions.");
            Assert.That(game.Players[0].Ground.IsGrounded, Is.True);
            Assert.That(game.Players[1].Ground.IsGrounded, Is.True);
            Assert.That(game.Players[0].GetComponentInChildren<Animator>().GetComponent<SpriteRenderer>().flipX, Is.False);
            Assert.That(game.Players[1].GetComponentInChildren<Animator>().GetComponent<SpriteRenderer>().flipX, Is.True, "Player 2 must face the center at the start.");
            float timer = game.Timer.Seconds;
            game.Pause();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(game.Timer.Seconds, Is.EqualTo(timer));
            game.Resume();
            game.Players[0].Input.SetSimulationInput(0, true, true);
            yield return new WaitForSeconds(0.12f);
            Assert.That(game.Players[0].Body.linearVelocity.y, Is.GreaterThan(1));
            Assert.That(game.Players[0].State.IsHurt, Is.False, "Normal jumping must not hurt.");
            game.Players[0].Input.SetSimulationInput(0, false, false);
            game.Players[0].Body.position = new Vector2(-3.2f, -3.4f);
            yield return new WaitForSecondsRealtime(0.16f);
            Assert.That(game.States.State, Is.EqualTo(RoundState.Playing));
            Assert.That(game.Players[0].Health.Lives, Is.EqualTo(2));
            Assert.That(game.Players[0].State.IsHurt, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            var animator = game.Players[0].GetComponentInChildren<Animator>();
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Hurt"), Is.True);
            yield return new WaitForSecondsRealtime(1.25f);
            Assert.That(game.States.State, Is.EqualTo(RoundState.Playing));
            Assert.That(game.Players[0].State.IsHurt, Is.False);
            Assert.That(game.Players[0].Health.Current, Is.EqualTo(100));
            game.Players[0].Fall.Fall();
            Assert.That(game.Players[0].Health.Lives, Is.EqualTo(1));
            yield return new WaitForSecondsRealtime(1.3f);
            game.Players[0].Fall.Fall();
            yield return new WaitForSecondsRealtime(1.4f);
            Assert.That(game.States.State, Is.EqualTo(RoundState.GameOver));
            Assert.That(game.FallenPlayer, Is.EqualTo(0));
            Assert.That(game.Players[0].Health.Lives, Is.Zero);
            for (int retry = 0; retry < 5; retry++)
            {
                game.Plank.Body.simulated = true;
                game.Plank.Body.linearVelocity = new Vector2(5, 4);
                game.Plank.Body.angularVelocity = 120;
                game.Plank.Body.AddForce(Vector2.one * 500);
                game.Plank.Body.AddTorque(500);
                game.Restart();
                Assert.That(Time.timeScale, Is.EqualTo(1));
                Assert.That(game.Plank.Body.position, Is.EqualTo(Vector2.zero));
                Assert.That(game.Plank.Body.rotation, Is.EqualTo(0));
                Assert.That(game.Plank.Body.linearVelocity, Is.EqualTo(Vector2.zero));
                Assert.That(game.Plank.Body.angularVelocity, Is.EqualTo(0));
                Assert.That(game.Plank.Body.totalForce, Is.EqualTo(Vector2.zero));
                Assert.That(game.Plank.Body.totalTorque, Is.EqualTo(0));
                foreach (var player in game.Players)
                {
                    Assert.That(player.Body.position, Is.EqualTo(player.Spawn));
                    Assert.That(player.Body.linearVelocity, Is.EqualTo(Vector2.zero));
                    Assert.That(player.Body.angularVelocity, Is.EqualTo(0));
                    Assert.That(player.State.IsHurt, Is.False);
                    Assert.That(player.GetComponentInChildren<Animator>().GetComponent<SpriteRenderer>().flipX, Is.EqualTo(player.Index == 1), "Restart must restore inward-facing characters.");
                }
                yield return Playing(game);
                foreach (var player in game.Players)
                {
                    Assert.That(Mathf.Abs(player.Body.position.x - player.Spawn.x), Is.LessThan(0.15f), "Enabling simulation must preserve the reset pose.");
                    Assert.That(player.Ground.IsGrounded, Is.True);
                }
            }
            game.Players[0].Input.ClearSimulationInput();
            yield return Playing(game);
            Assert.That(game.Players.All(p => p.State.ControlsEnabled), Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        private static void Click(string name)
        { Object.FindObjectsByType<Button>().Single(b => b.name == name).onClick.Invoke(); }
        private static IEnumerator Playing(GameManager game)
        {
            float deadline = Time.realtimeSinceStartup + 5;
            while (game.States.State != RoundState.Playing && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(game.States.State, Is.EqualTo(RoundState.Playing));
            for (int i = 0; i < 8; i++) yield return new WaitForFixedUpdate();
        }
        private static IEnumerator WaitFor(string scene)
        {
            float deadline = Time.realtimeSinceStartup + 10;
            while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(scene));
            yield return null; yield return null;
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu);
            yield return null;
            if (temporaryKeyboard != null) UnityEngine.InputSystem.InputSystem.RemoveDevice(temporaryKeyboard);
            temporaryKeyboard = null;
            if (previousKeyboard != null && previousKeyboard.added) previousKeyboard.MakeCurrent();
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
            UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
#endif
            PlayerPrefs.SetString("BalanceBound.Bindings.0", savedBlueBindings);
            PlayerPrefs.SetString("BalanceBound.Bindings.1", savedGreenBindings);
            if (hadBest) PlayerPrefs.SetFloat(SessionSettings.BestKey, savedBest); else PlayerPrefs.DeleteKey(SessionSettings.BestKey);
            SessionSettings.Mode = previousMode;
        }
    }
}
