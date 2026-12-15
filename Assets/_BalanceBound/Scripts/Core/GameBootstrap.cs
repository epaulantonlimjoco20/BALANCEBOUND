using BalanceBound.Audio;
using BalanceBound.Gameplay;
using BalanceBound.Input;
using BalanceBound.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BalanceBound.Core
{
    /// <summary>Composition root. Components communicate through explicit references.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private void Start()
        {
            Time.timeScale = 1;
            var content = new GameContent();
            var audio = gameObject.AddComponent<AudioManager>();
            var pairing = gameObject.AddComponent<DevicePairingManager>();
            var remapper = gameObject.AddComponent<InputRebindingManager>();
            var ui = gameObject.AddComponent<UIManager>();
            ui.Configure(content, pairing, audio, remapper);
            string scene = SceneManager.GetActiveScene().name;
            if (scene == SceneCatalog.Gameplay)
            {
                gameObject.AddComponent<MapEnvironment>();
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    if (root.name.StartsWith("Player1 -") || root.name.StartsWith("Player2 -") || root.name.StartsWith("SeesawPlank -")
                        || root.name == "Plank top edge" || root.name == "Pivot center marker") root.SetActive(false);
                }
                if (!SessionSettings.CanShareDevices(SessionSettings.Devices[0], SessionSettings.Devices[1])) SessionSettings.Devices[1] = -1;
                var plank = ArenaFactory.CreateSeesaw(content);
                var players = new[] { ArenaFactory.CreatePlayer(0, content, pairing, audio), ArenaFactory.CreatePlayer(1, content, pairing, audio) };
                var round = gameObject.AddComponent<GameManager>();
                ui.SetGame(round);
                round.Configure(players, plank, audio, ui, content);
                pairing.PlayerDisconnected += ignored => { audio.Play(SoundEvent.Disconnect, 0.5f); round.Pause(); };
            }
            else if (scene == SceneCatalog.PlayerSetup)
            {
                SessionSettings.Ready[0] = SessionSettings.Ready[1] = false;
                ui.ShowSetup();
            }
            else ui.ShowMainMenu();
        }
    }
}
