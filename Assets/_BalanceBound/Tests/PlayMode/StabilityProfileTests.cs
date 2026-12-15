using System;
using System.Collections;
using System.IO;
using BalanceBound.Core;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BalanceBound.Tests
{
    public sealed class StabilityProfileTests
    {
        [Serializable]
        private sealed class Profile
        {
            public string environment = "Unity Editor with Test Runner; this is not a desktop-build FPS certification.";
            public int frames;
            public float averageFps, worstFrameMs, maximumPivotDrift;
            public long averageGcBytesPerFrame;
        }

        [UnityTest]
        public IEnumerator SustainedRoundKeepsJointStableAndRecordsFrameCosts()
        {
            SessionSettings.Mode = GameMode.Classic;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.Gameplay);
            yield return new WaitForSecondsRealtime(3);
            var game = Object.FindAnyObjectByType<GameManager>();
            foreach (var player in game.Players) player.Input.SetSimulationInput(0, false, false);
            for (int i = 0; i < 30; i++) yield return null;
            var profile = new Profile { frames = 240 };
            float total = 0;
            long gc = 0;
            using (var recorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                for (int i = 0; i < profile.frames; i++)
                {
                    yield return null;
                    total += Time.unscaledDeltaTime;
                    profile.worstFrameMs = Mathf.Max(profile.worstFrameMs, Time.unscaledDeltaTime * 1000);
                    profile.maximumPivotDrift = Mathf.Max(profile.maximumPivotDrift, game.Plank.Body.position.magnitude);
                    if (recorder.Valid) gc += recorder.LastValue;
                    Assert.That(game.Plank.JointIntact, Is.True);
                    Assert.That(game.States.State, Is.EqualTo(RoundState.Playing));
                }
            }
            profile.averageFps = profile.frames / Mathf.Max(0.001f, total);
            profile.averageGcBytesPerFrame = gc / profile.frames;
            Directory.CreateDirectory("Documentation/QA");
            File.WriteAllText("Documentation/QA/EditorProfile.json", JsonUtility.ToJson(profile, true));
            Assert.That(profile.maximumPivotDrift, Is.LessThan(0.04f));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu);
        }
    }
}
