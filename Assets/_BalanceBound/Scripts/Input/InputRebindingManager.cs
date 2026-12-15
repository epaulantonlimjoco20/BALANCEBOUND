using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BalanceBound.Input
{
    public sealed class InputRebindingManager : MonoBehaviour
    {
        private InputActionAsset temporary;
        private InputActionRebindingExtensions.RebindingOperation operation;
        private Action<string> finished;
        public bool IsRebinding => operation != null;
        public static string PreferenceKey(int player) => "BalanceBound.Bindings." + player;

        public void Begin(InputActionAsset source, int player, string actionName, string part, Action<string> callback)
        {
            Cancel();
            temporary = Instantiate(source);
            temporary.Disable();
            for (int i = 0; i < 2; i++)
            {
                string previous = PlayerPrefs.GetString(PreferenceKey(i), "");
                if (!string.IsNullOrEmpty(previous)) temporary.LoadBindingOverridesFromJson(previous, false);
            }
            InputAction action = temporary.FindAction("Player" + (player + 1) + "/" + actionName, true);
            int bindingIndex = -1;
            for (int i = 0; i < action.bindings.Count; i++)
                if (action.bindings[i].groups.Contains("KeyboardP" + (player + 1)) &&
                    !action.bindings[i].isComposite && (string.IsNullOrEmpty(part) || action.bindings[i].name == part))
                { bindingIndex = i; break; }
            if (bindingIndex < 0) { Destroy(temporary); callback("Binding not found"); return; }
            finished = callback;
            operation = action.PerformInteractiveRebinding(bindingIndex)
                .WithControlsHavingToMatchPath("<Keyboard>/*")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f)
                .OnComplete(op =>
                {
                    string chosen = action.bindings[bindingIndex].effectivePath;
                    bool conflict = chosen == "<Keyboard>/escape";
                    foreach (var map in temporary.actionMaps)
                        foreach (var candidate in map.actions)
                            for (int b = 0; b < candidate.bindings.Count; b++)
                                if (!(candidate == action && b == bindingIndex) && candidate.bindings[b].effectivePath == chosen)
                                    conflict = true;
                    if (!conflict)
                    {
                        PlayerPrefs.SetString(PreferenceKey(player), action.actionMap.SaveBindingOverridesAsJson());
                        PlayerPrefs.Save();
                    }
                    Complete(conflict ? "Key already assigned — previous binding kept" : "Saved " + chosen.Replace("<Keyboard>/", ""));
                })
                .OnCancel(op => Complete("Rebind cancelled"));
            operation.Start();
        }

        public void ResetBindings()
        {
            Cancel();
            for (int i = 0; i < 2; i++) PlayerPrefs.DeleteKey(PreferenceKey(i));
            PlayerPrefs.Save();
        }

        private void Complete(string message)
        {
            operation?.Dispose();
            operation = null;
            if (temporary != null) Destroy(temporary);
            temporary = null;
            var callback = finished;
            finished = null;
            callback?.Invoke(message);
        }

        public void Cancel() { if (operation != null) operation.Cancel(); }
        private void OnDisable() { Cancel(); }
    }
}
