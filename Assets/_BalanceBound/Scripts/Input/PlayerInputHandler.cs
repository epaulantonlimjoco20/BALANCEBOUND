using BalanceBound.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

namespace BalanceBound.Input
{
    public sealed class PlayerInputHandler : MonoBehaviour
    {
        private InputActionAsset actions;
        private InputActionMap map;
        private InputAction moveAction, jumpAction, pauseAction;
        private DevicePairingManager pairing;
        private InputUser user;
        private int index;
        private bool jumpPending, pausePending, externalInput;
        private float externalMove;
        private bool externalHeld;
        private string scheme;
        public float Move => externalInput ? externalMove : moveAction != null && moveAction.enabled ? moveAction.ReadValue<float>() : 0;
        public bool JumpHeld => externalInput ? externalHeld : jumpAction != null && jumpAction.enabled && jumpAction.IsPressed();
        public int PairedDeviceId { get; private set; } = -1;
        public string JumpDisplay
        {
            get
            {
                if (jumpAction == null || string.IsNullOrEmpty(scheme)) return "NO DEVICE";
                string result = "";
                for (int i = 0; i < jumpAction.bindings.Count; i++)
                {
                    if (!jumpAction.bindings[i].groups.Contains(scheme)) continue;
                    if (result.Length > 0) result += " / ";
                    result += jumpAction.GetBindingDisplayString(i);
                }
                return result;
            }
        }

        public void Configure(int player, InputActionAsset source, DevicePairingManager devices)
        {
            index = player;
            pairing = devices;
            actions = Instantiate(source);
            actions.name = "Player " + (player + 1) + " private actions";
            actions.Disable();
            map = actions.FindActionMap("Player" + (player + 1), true);
            moveAction = map.FindAction("Move", true);
            jumpAction = map.FindAction("Jump", true);
            pauseAction = map.FindAction("Pause", true);
            jumpAction.performed += Jump;
            pauseAction.performed += Pause;
            ReloadBindings();
            pairing.DevicesChanged += Pair;
            Pair();
        }

        private void Jump(InputAction.CallbackContext context) { jumpPending = true; }
        private void Pause(InputAction.CallbackContext context) { pausePending = true; }
        public bool ConsumeJump() { bool value = jumpPending; jumpPending = false; return value; }
        public bool ConsumePause() { bool value = pausePending; pausePending = false; return value; }
        public void ClearBufferedInput() { jumpPending = pausePending = false; }

        public void ReloadBindings()
        {
            if (actions == null) return;
            bool wasEnabled = map.enabled;
            map.Disable();
            actions.RemoveAllBindingOverrides();
            string json = PlayerPrefs.GetString(InputRebindingManager.PreferenceKey(index), "");
            if (!string.IsNullOrEmpty(json)) actions.LoadBindingOverridesFromJson(json);
            if (wasEnabled) map.Enable();
        }

        private void Pair()
        {
            if (actions == null) return;
            map.Disable();
            if (user.valid) user.UnpairDevicesAndRemoveUser();
            InputDevice device = pairing.Resolve(index);
            if (device == null) { PairedDeviceId = -1; scheme = null; return; }
            user = InputUser.CreateUserWithoutPairedDevices();
            user = InputUser.PerformPairingWithDevice(device, user);
            user.AssociateActionsWithUser(actions);
            scheme = device is Gamepad ? "Gamepad" : "KeyboardP" + (index + 1);
            user.ActivateControlScheme(scheme);
            actions.devices = new[] { device };
            actions.bindingMask = InputBinding.MaskByGroup(scheme);
            PairedDeviceId = device.deviceId;
            ClearBufferedInput();
            map.Enable();
        }

        /// <summary>Used by physics regression tests and future scripted tutorials.</summary>
        public void SetSimulationInput(float axis, bool jump, bool held)
        { externalInput = true; externalMove = Mathf.Clamp(axis, -1, 1); jumpPending |= jump; externalHeld = held; }
        public void ClearSimulationInput() { externalInput = false; ClearBufferedInput(); }

        private void OnDestroy()
        {
            if (pairing != null) pairing.DevicesChanged -= Pair;
            if (actions != null)
            {
                actions.Disable();
                jumpAction.performed -= Jump;
                pauseAction.performed -= Pause;
                Destroy(actions);
            }
            if (user.valid) user.UnpairDevicesAndRemoveUser();
        }
    }
}
