using System.Collections;
using System.Collections.Generic;
using System.IO;
using BalanceBound.Core;
using BalanceBound.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BalanceBound.Tests
{
    public sealed class PresentationTests
    {
        private GameMode previousMode;
        private float savedBest;
        private bool hadBest;

        [UnityTest]
        public IEnumerator FontsScreensAndHurtRenderWithoutMissingGlyphs()
        {
            previousMode = SessionSettings.Mode;
            SessionSettings.Mode = GameMode.Classic;
            hadBest = PlayerPrefs.HasKey(SessionSettings.BestKey);
            savedBest = SessionSettings.Best;
#if UNITY_EDITOR
            var gameViewType = typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView");
            var view = UnityEditor.EditorWindow.GetWindow(gameViewType);
            view.Show(); view.Focus();
#endif
            Directory.CreateDirectory("Documentation/QA/Screenshots");
            yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu);
            yield return null;
            var ui = Object.FindAnyObjectByType<UIManager>();
            yield return Snapshot("01-MainMenu");
            ui.ShowModes(); yield return Snapshot("09-ModeLibrary");
            ui.ShowModeGuide(GameMode.Classic); yield return Snapshot("10-ClassicGuide");
            ui.ShowModeGuide(GameMode.Competitive); yield return Snapshot("11-CompetitiveGuide");
            ui.ShowMatchOptions(); yield return Snapshot("12-MatchOptions");
            ui.ShowMapSelection(); yield return Snapshot("13-MapSelection");
            ui.ShowControls(); yield return Snapshot("02-Controls");
            ui.ShowSettings("MainMenu"); yield return Snapshot("03-Settings");
            ui.ShowSetup(); yield return Snapshot("04-PlayerSetup");
            yield return SceneManager.LoadSceneAsync(SceneCatalog.Gameplay);
            yield return new WaitForSecondsRealtime(3);
            var game = Object.FindAnyObjectByType<GameManager>();
            Assert.That(game.States.State, Is.EqualTo(RoundState.Playing));
            yield return Snapshot("05-Gameplay");
            game.Pause(); yield return Snapshot("06-Pause");
            game.Resume();
            game.Players[0].Body.position = new Vector2(-3.2f, -2.9f);
            game.Players[0].Body.linearVelocity = Vector2.down * 3;
            yield return new WaitForSecondsRealtime(0.35f);
            Assert.That(game.Players[0].State.IsHurt, Is.True);
            yield return Snapshot("07-Hurt");
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(game.Players[0].Health.Lives, Is.EqualTo(2));
            game.Players[0].Fall.Fall(); yield return new WaitForSecondsRealtime(1.3f);
            game.Players[0].Fall.Fall(); yield return new WaitForSecondsRealtime(1.5f);
            yield return Snapshot("08-GameOver");
        }

        private static IEnumerator Snapshot(string name)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            foreach (var label in Object.FindObjectsByType<Text>())
            {
                Assert.That(label.font, Is.Not.Null, name + ": missing font");
                Assert.That(label.font.name == "BalanceText" || label.font.name == "BalancePixel", Is.True, name + ": fallback font used");
                foreach (char character in label.text)
                    if (!char.IsWhiteSpace(character)) Assert.That(label.font.HasCharacter(character), Is.True, name + ": unsupported glyph " + character);
                Assert.That(label.rectTransform.rect.width, Is.GreaterThan(0));
                Assert.That(label.rectTransform.rect.height, Is.GreaterThan(0));
                if (label.text.Length > 0)
                    Assert.That(label.cachedTextGenerator.vertexCount, Is.GreaterThan(0), name + ": no rendered text geometry for " + label.text);
            }
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes("Documentation/QA/Screenshots/" + name + ".png", image.EncodeToPNG());
            Object.Destroy(image);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (hadBest) PlayerPrefs.SetFloat("BalanceBound.Best.Classic", savedBest); else PlayerPrefs.DeleteKey("BalanceBound.Best.Classic");
            SessionSettings.Mode = previousMode;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu);
        }
    }
}
