using BalanceBound.Core;
using BalanceBound.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace BalanceBound.Tests
{
    public sealed class DeviceInputTests
    {
        private GameObject root;
        private Keyboard keyboard, previousKeyboard;
        private Gamepad first, second;
        private PlayerInputHandler blue, green;
        private InputSettings.UpdateMode previousMode;
        private InputSettings.BackgroundBehavior previousBackground;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
#endif
        private string savedBlueBindings, savedGreenBindings;

        private void Create(bool bluePad, bool greenPad)
        {
            previousMode = InputSystem.settings.updateMode;
            // Synthetic input must reach the game even when screenshots or the
            // test runner take focus. Restore the real settings in TearDown.
            previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            savedBlueBindings = PlayerPrefs.GetString(InputRebindingManager.PreferenceKey(0), "");
            savedGreenBindings = PlayerPrefs.GetString(InputRebindingManager.PreferenceKey(1), "");
            PlayerPrefs.DeleteKey(InputRebindingManager.PreferenceKey(0));
            PlayerPrefs.DeleteKey(InputRebindingManager.PreferenceKey(1));
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            previousKeyboard = Keyboard.current;
            keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            first = InputSystem.AddDevice<Gamepad>();
            second = InputSystem.AddDevice<Gamepad>();
            InputSystem.EnableDevice(keyboard); InputSystem.EnableDevice(first); InputSystem.EnableDevice(second);
            SessionSettings.Devices[0] = bluePad ? first.deviceId : -1;
            SessionSettings.Devices[1] = greenPad ? (bluePad ? second.deviceId : first.deviceId) : -1;
            root = new GameObject("Virtual device test");
            var pairing = root.AddComponent<DevicePairingManager>();
            var a = new GameObject("Blue input"); a.transform.SetParent(root.transform);
            var b = new GameObject("Green input"); b.transform.SetParent(root.transform);
            blue = a.AddComponent<PlayerInputHandler>();
            green = b.AddComponent<PlayerInputHandler>();
            var source = Resources.Load<InputActionAsset>("BalanceBound");
            blue.Configure(0, source, pairing);
            green.Configure(1, source, pairing);
        }

        [Test]
        public void H_TwoControllersDriveSeparatePlayers()
        {
            Create(true, true);
            InputSystem.QueueStateEvent(first, new GamepadState { leftStick = Vector2.right * 0.8f });
            InputSystem.QueueStateEvent(second, new GamepadState { leftStick = Vector2.left * 0.7f });
            InputSystem.Update();
            Assert.That(blue.Move, Is.GreaterThan(0.4f));
            Assert.That(green.Move, Is.LessThan(-0.35f));
            Assert.That(blue.PairedDeviceId, Is.Not.EqualTo(green.PairedDeviceId));
            InputSystem.QueueStateEvent(first, new GamepadState().WithButton(GamepadButton.South));
            InputSystem.Update();
            Assert.That(blue.ConsumeJump(), Is.True);
            Assert.That(green.ConsumeJump(), Is.False);
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void I_MixedKeyboardAndControllerInputRemainsIndependent(bool bluePad, bool greenPad)
        {
            Create(bluePad, greenPad);
            InputSystem.QueueStateEvent(first, new GamepadState { leftStick = Vector2.left * 0.9f });
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.RightArrow));
            InputSystem.Update();
            Assert.That(bluePad ? blue.Move : green.Move, Is.LessThan(-0.4f));
            Assert.That(bluePad ? green.Move : blue.Move, Is.GreaterThan(0.9f));
        }

        [Test]
        public void SharedKeyboardUsesDisjointMovementAndJumpBindings()
        {
            Create(false, false);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A, Key.RightArrow, Key.W));
            InputSystem.Update();
            Assert.That(blue.Move, Is.EqualTo(-1).Within(0.001f));
            Assert.That(green.Move, Is.EqualTo(1).Within(0.001f));
            Assert.That(blue.ConsumeJump(), Is.True);
            Assert.That(green.ConsumeJump(), Is.False);
        }

        [Test]
        public void ControllerDisconnectFallsBackToItsPlayersKeyboard()
        {
            Create(true, true);
            InputSystem.RemoveDevice(first);
            first = null;
            Assert.That(blue.PairedDeviceId, Is.EqualTo(keyboard.deviceId));
            Assert.That(green.PairedDeviceId, Is.EqualTo(second.deviceId));
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
            if (first != null && first.added) InputSystem.RemoveDevice(first);
            if (second != null && second.added) InputSystem.RemoveDevice(second);
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (previousKeyboard != null && previousKeyboard.added) previousKeyboard.MakeCurrent();
            InputSystem.settings.updateMode = previousMode;
            InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
#endif
            SessionSettings.Devices[0] = SessionSettings.Devices[1] = -1;
            PlayerPrefs.SetString(InputRebindingManager.PreferenceKey(0), savedBlueBindings);
            PlayerPrefs.SetString(InputRebindingManager.PreferenceKey(1), savedGreenBindings);
        }
    }
}
