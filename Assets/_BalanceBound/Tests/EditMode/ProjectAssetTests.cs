using BalanceBound.Core;
using BalanceBound.Editor;
using NUnit.Framework;

namespace BalanceBound.Tests
{
    public sealed class ProjectAssetTests
    {
        [Test]
        public void AllNativeAssetsImportAndReferencesResolve()
        { Assert.DoesNotThrow(() => ProjectValidation.Validate()); }

        [TestCase(-1, -1, true)]
        [TestCase(-1, 4, true)]
        [TestCase(4, -1, true)]
        [TestCase(4, 5, true)]
        [TestCase(4, 4, false)]
        public void KeyboardCanBeSharedButEachGamepadIsExclusive(int first, int second, bool expected)
        { Assert.That(SessionSettings.CanShareDevices(first, second), Is.EqualTo(expected)); }

        [TestCase(0, "00:00")]
        [TestCase(65.8f, "01:05")]
        [TestCase(600, "10:00")]
        public void TimerFormatsSurvivalDuration(float seconds, string expected)
        { Assert.That(SessionSettings.FormatTime(seconds), Is.EqualTo(expected)); }
    }
}
