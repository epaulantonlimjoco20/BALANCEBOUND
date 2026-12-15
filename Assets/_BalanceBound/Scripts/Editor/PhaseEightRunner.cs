using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace BalanceBound.Editor
{
    /// <summary>Project-local QA requests for an already running Editor. No arbitrary commands.</summary>
    [InitializeOnLoad]
    public static class PhaseEightRunner
    {
        private const string RequestPath = "Documentation/QA/Request.json";
        private const string SessionKey = "BalanceBound.QA.CurrentRequest";
        private static readonly TestRunnerApi Api;
        private static double nextPoll;
        private static System.Diagnostics.Process smokeProcess;
        private static double smokeDeadline;
        private static string smokeReportPath;
        private static double nativeInputCheckTime;

        [Serializable]
        public sealed class Request { public string id, action; public bool continuePipeline; }
        [Serializable]
        public sealed class Result
        {
            public string id, action, status, message;
            public int passed, failed, skipped;
        }

        static PhaseEightRunner()
        {
            Api = ScriptableObject.CreateInstance<TestRunnerApi>();
            Api.hideFlags = HideFlags.HideAndDontSave;
            Api.RegisterCallbacks(new Callbacks());
            EditorApplication.update += Tick;
            Directory.CreateDirectory("Documentation/QA");
            File.WriteAllText("Documentation/QA/EditorReady.txt", DateTime.UtcNow.ToString("O"));
#if UNITY_EDITOR_WIN
            nativeInputCheckTime = EditorApplication.timeSinceStartup + 3;
#endif
        }

        [MenuItem("BalanceBound/QA/Run EditMode suite")]
        public static void EditTests() { Dispatch(new Request { id = "EditMode", action = "edit-tests" }); }
        [MenuItem("BalanceBound/QA/Run PlayMode suite")]
        public static void PlayTests() { Dispatch(new Request { id = "PlayMode", action = "play-tests" }); }

        public static void VerifyNativeInput()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var request = new Request { id = "WindowsEditor", action = "native-input" };
            Write(request, keyboard != null && mouse != null ? "passed" : "failed",
                "Keyboard: " + (keyboard == null ? "missing" : keyboard.displayName)
                + "; mouse: " + (mouse == null ? "missing" : mouse.displayName));
        }

        private static void Tick()
        {
            if (nativeInputCheckTime > 0 && EditorApplication.timeSinceStartup >= nativeInputCheckTime
                && !EditorApplication.isCompiling && !EditorApplication.isUpdating)
            {
                nativeInputCheckTime = 0;
                VerifyNativeInput();
            }
            if (File.Exists(RequestPath) && string.IsNullOrEmpty(SessionState.GetString(SessionKey, "")) && EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                return;
            }
            if (EditorApplication.timeSinceStartup < nextPoll || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            nextPoll = EditorApplication.timeSinceStartup + 0.5;
            if (smokeProcess != null)
            {
                var active = JsonUtility.FromJson<Request>(SessionState.GetString(SessionKey, ""));
                if (smokeProcess.HasExited)
                {
                    int code = smokeProcess.ExitCode;
                    smokeProcess.Dispose(); smokeProcess = null;
                    Finish(active, code == 0 && File.Exists(smokeReportPath) ? "passed" : "failed", "Standalone acceptance process exited with code " + code + ". See " + smokeReportPath + " and its matching log.");
                }
                else if (EditorApplication.timeSinceStartup > smokeDeadline)
                {
                    smokeProcess.Kill(); smokeProcess.Dispose(); smokeProcess = null;
                    Finish(active, "failed", "Standalone acceptance exceeded its 300-second deadline.");
                }
                return;
            }
            const string resetPath = "Documentation/QA/ResetInterrupted.marker";
            if (File.Exists(resetPath) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                File.Delete(resetPath);
                string interrupted = SessionState.GetString(SessionKey, "");
                if (interrupted.Length > 0) Finish(JsonUtility.FromJson<Request>(interrupted), "failed", "Test run was interrupted before returning results.");
            }
            const string refreshPath = "Documentation/QA/Refresh.marker";
            if (File.Exists(refreshPath))
            {
                string marker = File.ReadAllText(refreshPath);
                if (marker != SessionState.GetString("BalanceBound.QA.LastRefresh", ""))
                {
                    SessionState.SetString("BalanceBound.QA.LastRefresh", marker);
                    AssetDatabase.Refresh();
                    return;
                }
            }
            if (!File.Exists(RequestPath) || !string.IsNullOrEmpty(SessionState.GetString(SessionKey, ""))) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Request request;
            try { request = JsonUtility.FromJson<Request>(File.ReadAllText(RequestPath)); File.Delete(RequestPath); }
            catch (IOException) { return; }
            Dispatch(request);
        }

        private static void Dispatch(Request request)
        {
            if (request == null || string.IsNullOrEmpty(request.id) || request.id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || request.id.Contains("..")) return;
            SessionState.SetString(SessionKey, JsonUtility.ToJson(request));
            Write(request, "running", "Editor accepted request.");
            try
            {
                switch (request.action)
                {
                    case "prepare-surfaces": ArenaSurfaceArtTools.Prepare(); Finish(request, "passed", "All eleven arena beams and supports are imported."); break;
                    case "prepare-maps": MapArtTools.Prepare(); Finish(request, "passed", "All eleven map backgrounds are imported."); break;
                    case "scene-previews": ScenePreviewTools.Prepare(); Finish(request, "passed", "Complete menus and arena are visible outside Play mode."); break;
                    case "verify-preview": ScenePreviewTools.VerifyAndCapture(); Finish(request, "passed", "Full scene preview verified and rendered while Play mode is stopped."); break;
                    case "restart-editor":
                        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        {
                            Finish(request, "failed", "Editor restart cancelled while saving scenes.");
                            break;
                        }
                        Finish(request, "passed", "Reopening the project to load its restored native input settings.");
                        EditorApplication.OpenProject(Path.GetFullPath("."), "-executeMethod", "BalanceBound.Editor.PhaseEightRunner.VerifyNativeInput",
                            "-logFile", Path.GetFullPath("Logs/WindowsEditor.log"));
                        break;
                    case "validate": ProjectValidation.ValidateMenu(); Finish(request, "passed", "Unity imported assets and scene references validated."); break;
                    case "rebuild": GeneratedAssetTools.Rebuild(); Finish(request, "passed", "Generated assets rebuilt using Unity APIs."); break;
                    case "theme": MedievalThemeTools.Prepare(); Finish(request, "passed", "Reference-based medieval theme imported and saved."); break;
                    case "refresh-prefabs": GeneratedAssetTools.RefreshPlayerPrefabs(); Finish(request, "passed", "Player prefabs saved with health and feedback components."); break;
                    case "edit-tests":
                    case "play-tests":
                    case "presentation-tests":
                        bool edit = request.action == "edit-tests";
                        Api.Execute(new ExecutionSettings(new Filter
                        {
                            testMode = edit ? TestMode.EditMode : TestMode.PlayMode,
                            assemblyNames = new[] { edit ? "BalanceBound.EditModeTests" : "BalanceBound.PlayModeTests" },
                            testNames = request.action == "presentation-tests" ? new[] { "BalanceBound.Tests.PresentationTests.FontsScreensAndHurtRenderWithoutMissingGlyphs" } : null
                        }));
                        break;
                    case "build-mac": DesktopBuilds.MacOS(); Finish(request, "passed", "macOS build produced."); break;
                    case "build-windows": DesktopBuilds.Windows(); Finish(request, "passed", "Windows build produced."); break;
                    case "smoke-mac":
                    case "smoke-windows":
                        bool windows = request.action == "smoke-windows";
                        string reportName = windows ? "WindowsExecutable" : "MacExecutable";
                        smokeReportPath = "Documentation/QA/" + reportName + ".json";
                        if (File.Exists(smokeReportPath)) File.Delete(smokeReportPath);
                        smokeProcess = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = Path.GetFullPath(windows ? "Builds/Windows/BALANCEBOUND.exe" : "Builds/macOS/BALANCEBOUND.app/Contents/MacOS/BALANCEBOUND"),
                            Arguments = "--balancebound-qa \"" + Path.GetFullPath(smokeReportPath) + "\" -logFile \"" + Path.GetFullPath("Documentation/QA/" + reportName + ".log") + "\"",
                            WorkingDirectory = Path.GetFullPath("."), UseShellExecute = false,
                            CreateNoWindow = true, WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                        });
                        smokeDeadline = EditorApplication.timeSinceStartup + 300;
                        break;
                    default: Finish(request, "failed", "Unknown QA action."); break;
                }
            }
            catch (Exception exception) { Finish(request, "failed", exception.ToString()); }
        }

        private static void Write(Request request, string status, string message, int pass = 0, int fail = 0, int skip = 0)
        {
            Directory.CreateDirectory("Documentation/QA");
            File.WriteAllText("Documentation/QA/" + request.id + "-status.json", JsonUtility.ToJson(new Result
            { id = request.id, action = request.action, status = status, message = message, passed = pass, failed = fail, skipped = skip }, true));
        }

        private static void Finish(Request request, string status, string message)
        {
            Write(request, status, message);
            SessionState.EraseString(SessionKey);
            if (status == "passed") QueueNext(request);
        }

        private static void QueueNext(Request request)
        {
            if (!request.continuePipeline) return;
            string next;
            string id;
            switch (request.action)
            {
                case "theme": next = "validate"; id = "ImportValidation"; break;
                case "refresh-prefabs": next = "validate"; id = "ImportValidation"; break;
                case "validate": next = "edit-tests"; id = "EditMode"; break;
                case "edit-tests": next = "play-tests"; id = "PlayMode"; break;
                case "play-tests":
                case "presentation-tests":
                    bool windows = Application.platform == RuntimePlatform.WindowsEditor;
                    next = windows ? "build-windows" : "build-mac";
                    id = windows ? "WindowsBuild" : "MacBuild";
                    break;
                case "build-mac": next = "smoke-mac"; id = "MacExecutable"; break;
                case "build-windows": next = "smoke-windows"; id = "WindowsExecutable"; break;
                default: return;
            }
            File.WriteAllText(RequestPath, JsonUtility.ToJson(new Request { id = id, action = next, continuePipeline = true }));
        }

        private sealed class Callbacks : IErrorCallbacks
        {
            public void OnError(string message)
            {
                string active = SessionState.GetString(SessionKey, "");
                if (active.Length > 0) Finish(JsonUtility.FromJson<Request>(active), "failed", message);
            }
            public void RunStarted(ITestAdaptor tests) { }
            public void TestStarted(ITestAdaptor test) { File.WriteAllText("Documentation/QA/CurrentTest.txt", test.FullName); }
            public void TestFinished(ITestResultAdaptor result)
            {
                File.AppendAllText("Documentation/QA/TestProgress.txt", DateTime.UtcNow.ToString("O") + " " + result.Test.FullName + " " + result.TestStatus + "\n"
                    + (result.TestStatus == TestStatus.Failed ? result.Message + "\n" + result.StackTrace + "\n" : ""));
            }
            public void RunFinished(ITestResultAdaptor result)
            {
                string active = SessionState.GetString(SessionKey, "");
                if (active.Length == 0) return;
                var request = JsonUtility.FromJson<Request>(active);
                TestRunnerApi.SaveResultToFile(result, "Documentation/QA/" + request.id + ".xml");
                Write(request, result.FailCount == 0 && result.PassCount > 0 ? "passed" : "failed", result.Message,
                    result.PassCount, result.FailCount, result.SkipCount);
                SessionState.EraseString(SessionKey);
                if (result.FailCount == 0 && result.PassCount > 0) QueueNext(request);
            }
        }
    }
}
