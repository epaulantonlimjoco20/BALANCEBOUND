using System;
using BalanceBound.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BalanceBound.Input
{
    public sealed class DevicePairingManager : MonoBehaviour
    {
        public event Action DevicesChanged;
        public event Action<int> PlayerDisconnected;
        public string LastNotice { get; private set; } = "Both players can share the keyboard.";
        private void OnEnable() { InputSystem.onDeviceChange += DeviceChanged; }
        private void OnDisable() { InputSystem.onDeviceChange -= DeviceChanged; }

        public InputDevice Resolve(int player)
        {
            int selected = SessionSettings.Devices[player];
            if (selected >= 0)
                foreach (var pad in Gamepad.all) if (pad.deviceId == selected && pad.enabled) return pad;
            return Keyboard.current != null && Keyboard.current.enabled ? Keyboard.current : null;
        }

        public string DeviceName(int player)
        {
            InputDevice device = Resolve(player);
            if (device is Gamepad) return device.displayName;
            return device == null ? "No keyboard connected" : "Keyboard " + (player == 0 ? "A / D / W" : "ARROWS");
        }

        public string JumpPrompt(int player)
        {
            var device = Resolve(player);
            if (!(device is Gamepad)) return player == 0 ? "W / SPACE" : "UP / RIGHT CTRL";
            string label = ((Gamepad)device).buttonSouth.displayName;
            return string.IsNullOrWhiteSpace(label) ? "SOUTH BUTTON" : label.ToUpperInvariant();
        }

        public void Cycle(int player, int direction)
        {
            int current = SessionSettings.Devices[player];
            int currentIndex = -1;
            for (int i = 0; i < Gamepad.all.Count; i++) if (Gamepad.all[i].deviceId == current) currentIndex = i;
            int count = Gamepad.all.Count + 1;
            for (int offset = 1; offset <= count; offset++)
            {
                int index = ((currentIndex + 1 + direction * offset) % count + count) % count;
                int candidate = index == 0 ? -1 : Gamepad.all[index - 1].deviceId;
                if (index > 0 && !Gamepad.all[index - 1].enabled) continue;
                int other = SessionSettings.Devices[1 - player];
                if (!SessionSettings.CanShareDevices(candidate, other)) continue;
                SessionSettings.Devices[player] = candidate;
                SessionSettings.Ready[player] = false;
                DevicesChanged?.Invoke();
                break;
            }
        }

        private void DeviceChanged(InputDevice device, InputDeviceChange change)
        {
            if (device is Gamepad && (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected))
                LastNotice = "Controller connected. Select it with CHANGE DEVICE.";
            if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected || change == InputDeviceChange.Disabled)
            {
                for (int i = 0; i < 2; i++)
                    if (SessionSettings.Devices[i] == device.deviceId)
                    {
                        SessionSettings.Devices[i] = -1;
                        SessionSettings.Ready[i] = false;
                        LastNotice = "Player " + (i + 1) + " disconnected — keyboard fallback enabled.";
                        PlayerDisconnected?.Invoke(i);
                    }
            }
            DevicesChanged?.Invoke();
        }
    }
}
