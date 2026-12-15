using BalanceBound.Audio;
using BalanceBound.Gameplay;
using BalanceBound.Physics;
using BalanceBound.Player;
using BalanceBound.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BalanceBound.Core
{
    public sealed class GameManager : MonoBehaviour
    {
        private GameResetController reset;
        private AudioManager audioManager;
        private UIManager ui;
        private float stateDeadline, announcementUntil;
        private bool configured, eliminationPending;
        private int lastCountdown;
        private readonly float[] respawnAt = { -1, -1 };
        public readonly int[] RoundWins = new int[2];
        public PlayerRig[] Players { get; private set; }
        public SeesawController Plank { get; private set; }
        public GameStateController States { get; private set; }
        public SurvivalTimer Timer { get; private set; }
        public DynamicBalanceController Dynamic { get; private set; }
        public HeartPickupController Pickups { get; private set; }
        public int FallenPlayer { get; private set; } = -1;
        public int Winner { get; private set; } = -1;
        public int RoundWinner { get; private set; } = -1;
        public int CurrentRound { get; private set; } = 1;
        public int CompletedRounds { get; private set; }
        public float RoundElapsed { get; private set; }
        public float RoundRemaining => Mathf.Max(0, SessionSettings.RoundDuration(CurrentRound) - RoundElapsed);
        public int HazardStage => CurrentRound + (SessionSettings.Mode == GameMode.Competitive ? Mathf.FloorToInt(RoundElapsed / 30) : 0);
        public string Announcement { get; private set; } = "";
        public bool AnnouncementVisible => Time.unscaledTime < announcementUntil;
        public int Countdown => Mathf.Max(1, Mathf.CeilToInt(stateDeadline - Time.unscaledTime));

        public void Configure(PlayerRig[] players, SeesawController plank, AudioManager audio, UIManager interfaceManager, GameContent content)
        {
            Players = players; Plank = plank; audioManager = audio; ui = interfaceManager;
            States = gameObject.AddComponent<GameStateController>();
            reset = gameObject.AddComponent<GameResetController>();
            Timer = gameObject.AddComponent<SurvivalTimer>();
            Dynamic = gameObject.AddComponent<DynamicBalanceController>();
            Dynamic.Configure(players, plank, content.Sphere, this);
            Pickups = gameObject.AddComponent<HeartPickupController>();
            Pickups.Configure(players, this, audio, content.Pixel);
            players[0].Fall.Fell += BlueFell; players[1].Fall.Fell += GreenFell;
            plank.LimitReached += Limit; plank.Creaked += Creak;
            configured = true;
            Restart();
        }

        private void BlueFell() { LifeLost(0); }
        private void GreenFell() { LifeLost(1); }
        private void Limit() { audioManager.Play(SoundEvent.Limit, 0.3f); }
        private void Creak(float intensity) { audioManager.Play(SoundEvent.Creak, 0.15f + intensity * 0.25f, 0.9f + intensity * 0.2f); }

        public void Restart()
        {
            if (!configured) return;
            SessionSettings.ResolveMapForMatch();
            CurrentRound = 1; CompletedRounds = 0;
            RoundWins[0] = RoundWins[1] = 0; Winner = -1;
            Timer.ResetTimer();
            BeginRound(2.4f);
        }

        private void BeginRound(float countdown)
        {
            audioManager.StopEffects(); audioManager.SetPaused(false);
            reset.ResetRound(Plank, Players);
            GetComponent<MapEnvironment>()?.Apply(Plank, Players);
            FallenPlayer = RoundWinner = -1; eliminationPending = false;
            respawnAt[0] = respawnAt[1] = -1;
            lastCountdown = 0; RoundElapsed = 0;
            Dynamic.SetStage(CurrentRound); Dynamic.ResetDisturbances(); Dynamic.FreezeObjects(false);
            Pickups.ResetPickups();
            stateDeadline = Time.unscaledTime + countdown;
            States.Set(RoundState.Countdown);
            Announcement = "ROUND " + CurrentRound; announcementUntil = 0;
            audioManager.SetRoundIntensity(CurrentRound, SessionSettings.Difficulty);
            ui.ShowHUD();
        }

        private void Update()
        {
            if (!configured) return;
            if (States.State == RoundState.Countdown && Countdown != lastCountdown)
            {
                lastCountdown = Countdown;
                audioManager.Play(SoundEvent.Countdown, 0.4f, 1 + (3 - lastCountdown) * 0.12f);
            }
            bool pause = false;
            foreach (var player in Players) pause |= player.Input.ConsumePause();
            if (pause && !ui.IsRebinding && Time.unscaledTime >= ui.InputSuppressedUntil)
            {
                if (States.State == RoundState.Playing) Pause();
                else if (States.State == RoundState.Paused) Resume();
            }
            if (States.State == RoundState.Countdown && Time.unscaledTime >= stateDeadline)
            {
                States.Set(RoundState.Playing);
                audioManager.PlayRoundCue(false);
                reset.SetSimulation(Plank, Players, true);
                foreach (var player in Players) { player.State.ControlsEnabled = true; player.Fall.Armed = true; player.Input.ClearBufferedInput(); }
                Announce("ROUND " + CurrentRound + "  /  " + SessionSettings.Difficulty.ToString().ToUpperInvariant(), 2.5f);
            }
            if (States.State == RoundState.Playing)
            {
                if (eliminationPending) BeginElimination();
                else
                {
                    for (int i = 0; i < 2; i++)
                        if (respawnAt[i] >= 0 && Time.time >= respawnAt[i])
                        { respawnAt[i] = -1; reset.Respawn(Players[i], Plank); audioManager.Play(SoundEvent.Ready, 0.5f, 1.1f, i); }
                    AdvanceRoundClock(Time.deltaTime);
                    Dynamic.SetStage(HazardStage);
                    audioManager.SetRoundIntensity(HazardStage, SessionSettings.Difficulty);
                }
            }
            if (States.State == RoundState.Failing && Time.unscaledTime >= stateDeadline) ResolveElimination();
            if (States.State == RoundState.RoundOver && Time.unscaledTime >= stateDeadline)
            {
                if (RoundWinner >= 0) CurrentRound++;
                BeginRound(1.8f);
            }
        }

        // One clock advances per active gameplay frame. Round clears never pause or reset the physics.
        public void AdvanceRoundClock(float seconds)
        {
            if (States.State != RoundState.Playing || seconds <= 0) return;
            Timer.Tick(seconds); RoundElapsed += seconds;
            if (SessionSettings.Mode != GameMode.Classic) return;
            while (RoundElapsed >= SessionSettings.RoundDuration(CurrentRound))
            {
                RoundElapsed -= SessionSettings.RoundDuration(CurrentRound);
                CompletedRounds = CurrentRound;
                if (SessionSettings.ClassicRounds > 0 && CompletedRounds >= SessionSettings.ClassicRounds)
                { FinishMatch(true); return; }
                int cleared = CurrentRound++;
                Dynamic.SetStage(CurrentRound);
                audioManager.SetRoundIntensity(CurrentRound, SessionSettings.Difficulty);
                audioManager.PlayRoundCue(true);
                Announce("ROUND " + cleared + " CLEAR!\nROUND " + CurrentRound + "  /  " + SessionSettings.RoundDuration(CurrentRound) + " SECONDS", 3.2f);
            }
        }

        private void LifeLost(int player)
        {
            if (States.State != RoundState.Playing) return;
            audioManager.Play(SoundEvent.Fall, 0.65f, 1, player);
            if (Players[player].Health.Lives > 0)
            {
                respawnAt[player] = Time.time + 1.2f;
                Announce((player == 0 ? "BLUE" : "GREEN") + " LOST A LIFE  /  " + Players[player].Health.Lives + " LEFT", 1.6f);
            }
            else { FallenPlayer = player; eliminationPending = true; }
        }

        private void BeginElimination()
        {
            eliminationPending = false;
            RoundWinner = Players[0].Health.Lives == 0 && Players[1].Health.Lives == 0 ? -1 : Players[0].Health.Lives == 0 ? 1 : 0;
            States.Set(RoundState.Failing);
            foreach (var player in Players) { player.State.ControlsEnabled = false; player.Fall.Armed = false; player.Input.ClearBufferedInput(); }
            SessionSettings.SaveBest(Timer.Seconds);
            audioManager.SetPaused(true);
            Time.timeScale = 0.18f;
            stateDeadline = Time.unscaledTime + 1.2f;
        }

        private void ResolveElimination()
        {
            Time.timeScale = 0;
            reset.SetSimulation(Plank, Players, false); Dynamic.FreezeObjects(true);
            if (SessionSettings.Mode == GameMode.Classic) { FinishMatch(false); return; }
            if (RoundWinner >= 0) RoundWins[RoundWinner]++;
            if (RoundWinner >= 0 && RoundWins[RoundWinner] >= SessionSettings.WinsRequired)
            { Winner = RoundWinner; FinishMatch(true); return; }
            States.Set(RoundState.RoundOver);
            audioManager.PlayRoundCue(true);
            stateDeadline = Time.unscaledTime + 3;
            ui.ShowRoundResult();
        }

        private void FinishMatch(bool won)
        {
            States.Set(won ? RoundState.Victory : RoundState.GameOver);
            SessionSettings.SaveBest(Timer.Seconds);
            foreach (var player in Players) { player.State.ControlsEnabled = false; player.Fall.Armed = false; }
            Time.timeScale = 0; reset.SetSimulation(Plank, Players, false);
            Dynamic.FreezeObjects(true); audioManager.SetPaused(true);
            audioManager.Play(won ? SoundEvent.Victory : SoundEvent.GameOver, 0.8f);
            ui.ShowGameOver(won);
        }

        private void Announce(string message, float duration) { Announcement = message; announcementUntil = Time.unscaledTime + duration; }
        public void Pause()
        {
            if (States.State != RoundState.Playing) return;
            States.Set(RoundState.Paused);
            foreach (var player in Players) { player.State.ControlsEnabled = false; player.Input.ClearBufferedInput(); }
            Time.timeScale = 0; audioManager.SetPaused(true); ui.ShowPause();
        }
        public void Resume()
        {
            if (States.State != RoundState.Paused) return;
            Time.timeScale = 1; States.Set(RoundState.Playing);
            foreach (var player in Players) { player.State.ControlsEnabled = !player.State.IsHurt && player.Health.Lives > 0; player.Input.ClearBufferedInput(); }
            audioManager.SetPaused(false); ui.ShowHUD();
        }
        public void MainMenu() { Time.timeScale = 1; SceneManager.LoadSceneAsync(SceneCatalog.MainMenu); }
        public void ReloadBindings() { foreach (var player in Players) { player.Input.ReloadBindings(); player.Input.ClearBufferedInput(); } }
        private void OnDestroy()
        {
            Time.timeScale = 1;
            if (!configured) return;
            if (Players[0] != null) Players[0].Fall.Fell -= BlueFell;
            if (Players[1] != null) Players[1].Fall.Fell -= GreenFell;
            if (Plank != null) { Plank.LimitReached -= Limit; Plank.Creaked -= Creak; }
        }
    }
}
