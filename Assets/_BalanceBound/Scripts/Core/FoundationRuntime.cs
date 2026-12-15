using System;
using UnityEngine;

namespace BalanceBound.Core
{
    /// <summary>Only application defaults; gameplay simulation belongs to later phases.</summary>
    [DisallowMultipleComponent]
    public sealed class FoundationRuntime : MonoBehaviour
    {
        [SerializeField, Min(30)] private int targetFrameRate = 60;
        private static bool displayConfigured;

        private void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            Application.runInBackground = true;
            Time.timeScale = 1f;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (!displayConfigured)
            {
                displayConfigured = true;
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "--balancebound-qa") < 0)
                {
                    int width = Display.main.systemWidth;
                    int height = Display.main.systemHeight;
                    if (width > 0 && height > 0)
                        Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
                    else
                        Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                }
            }
#endif
        }
    }
}
