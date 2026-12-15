using UnityEngine;
using BalanceBound.Core;

namespace BalanceBound.Audio
{
    public enum SoundEvent { Menu, Jump, Land, Hurt, Fall, Limit, GameOver, Victory, Restart, Step, Bump, WoodBump, Creak, Ready, Countdown, Go, TaskComplete, TaskRetry, Damage, Disconnect }

    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioClip[] eventClips = new AudioClip[20];
        [SerializeField] private AudioClip rollingClip;
        [SerializeField] private AudioClip musicClip;
        private readonly AudioSource[] voices = new AudioSource[16];
        private readonly AudioSource[] rolling = new AudioSource[2];
        private readonly float[,] lastPlayed = new float[20, 3];
        private readonly AudioClip[] stepVariants = new AudioClip[3];
        private AudioSource music;
        private int voice;
        private float sfxVolume, musicVolume;
        private bool paused;
        private readonly AudioSource[] scoreLayers = new AudioSource[3];
        private bool roundScore;
        private int scoreMap = -1;
        private float intensity, scorePitch = 1;
        public float Intensity => intensity;
        public int ScoreMap => scoreMap;
        public string TrackTitle => scoreMap < 0 ? "BalanceLoop" : MapCatalog.All[scoreMap].Music;
        public float MasterVolume => PlayerPrefs.GetFloat("BB.Master", 0.8f);
        public float MusicVolume => PlayerPrefs.GetFloat("BB.Music", 0.28f);
        public float SfxVolume => PlayerPrefs.GetFloat("BB.SFX", 0.7f);
        private void OnEnable()
        {
            // Unity can restore runtime components after an Editor script reload
            // without invoking Awake again; reconnect to the existing sources.
            if (voices[0] == null) Awake();
        }

        private void Awake()
        {
            if (eventClips.Length != 20) System.Array.Resize(ref eventClips, 20);
            for (int i = 0; i < eventClips.Length; i++)
            {
                if (eventClips[i] == null) eventClips[i] = Resources.Load<AudioClip>("SFX/" + (SoundEvent)i);
                for (int emitter = 0; emitter < 3; emitter++) lastPlayed[i, emitter] = -10;
            }
            stepVariants[0] = eventClips[(int)SoundEvent.Step];
            stepVariants[1] = Resources.Load<AudioClip>("SFX/StepSoft");
            stepVariants[2] = Resources.Load<AudioClip>("SFX/StepTap");
            if (rollingClip == null) rollingClip = Resources.Load<AudioClip>("SFX/Rolling");
            if (musicClip == null) musicClip = Resources.Load<AudioClip>("Music/BalanceLoop");
            for (int i = 0; i < voices.Length; i++) voices[i] = Source("SFX voice " + i, false);
            for (int i = 0; i < 2; i++) { rolling[i] = Source("Bubble rolling " + i, true); rolling[i].clip = rollingClip; rolling[i].volume = 0; }
            music = Source("Music", true);
            music.clip = musicClip;
            ApplyVolumes(MasterVolume, MusicVolume, SfxVolume);
            if (music.clip != null) music.Play();
        }

        private AudioSource Source(string label, bool loop)
        {
            var existing = transform.Find(label);
            var child = existing != null ? existing.gameObject : new GameObject(label);
            child.transform.SetParent(transform, false);
            var source = child.GetComponent<AudioSource>();
            if (source == null) source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.loop = loop;
            source.ignoreListenerPause = true;
            return source;
        }

        public void Play(SoundEvent sound, float gain = 1, float pitch = 1, int emitter = 2)
        {
            int index = (int)sound;
            emitter = Mathf.Clamp(emitter, 0, 2);
            float cooldown = sound == SoundEvent.Creak ? 0.45f : sound == SoundEvent.Bump || sound == SoundEvent.WoodBump ? 0.12f : 0.06f;
            if (index >= eventClips.Length || eventClips[index] == null || Time.unscaledTime - lastPlayed[index, emitter] < cooldown) return;
            lastPlayed[index, emitter] = Time.unscaledTime;
            OneShot(eventClips[index], gain, sound == SoundEvent.Land ? pitch * (0.9f + Mathf.Clamp01(gain) * 0.15f) : pitch, emitter);
        }

        private void OneShot(AudioClip clip, float gain, float pitch, int emitter)
        {
            AudioSource source = voices[voice++ % voices.Length];
            source.Stop();
            source.clip = clip;
            source.volume = Mathf.Clamp01(gain) * sfxVolume;
            source.panStereo = emitter == 0 ? -0.28f : emitter == 1 ? 0.28f : 0;
            source.pitch = Mathf.Clamp(pitch, 0.65f, 1.6f);
            source.Play();
        }

        public void Step(int player, int footstep, float speed)
        {
            if (Time.unscaledTime - lastPlayed[(int)SoundEvent.Step, player] < 0.1f) return;
            lastPlayed[(int)SoundEvent.Step, player] = Time.unscaledTime;
            AudioClip clip = stepVariants[(footstep + player) % stepVariants.Length];
            if (clip != null) OneShot(clip, 0.22f + speed * 0.18f, (player == 0 ? 1.04f : 0.96f) + (footstep % 2) * 0.025f, player);
        }

        public void Roll(int player, float speed, bool grounded)
        {
            var source = rolling[player];
            if (source == null) return;
            float target = grounded && !paused ? Mathf.Clamp01(speed / 4f) * sfxVolume * 0.16f : 0;
            source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * 0.8f);
            source.pitch = 0.8f + Mathf.Clamp01(speed / 4) * 0.5f;
            if (!paused && source.volume > 0.001f && source.clip != null && !source.isPlaying) source.Play();
            else if ((paused || source.volume <= 0.001f) && source.isPlaying) source.Stop();
        }

        public void SetPaused(bool value)
        {
            paused = value;
            if (music != null) music.volume = musicVolume * (value ? 0.45f : 1);
            if (value) foreach (var source in rolling) if (source != null) source.Stop();
        }

        public void ApplyVolumes(float master, float musicLevel, float sfx)
        {
            AudioListener.volume = Mathf.Clamp01(master);
            musicVolume = Mathf.Clamp01(musicLevel);
            sfxVolume = Mathf.Clamp01(sfx);
            if (music != null) music.volume = musicVolume * (paused ? 0.45f : 1);
            PlayerPrefs.SetFloat("BB.Master", master);
            PlayerPrefs.SetFloat("BB.Music", musicLevel);
            PlayerPrefs.SetFloat("BB.SFX", sfx);
        }

        public void StopEffects()
        {
            foreach (var source in voices) if (source != null) source.Stop();
            foreach (var source in rolling) if (source != null) { source.Stop(); source.volume = 0; }
        }

        public void SetRoundIntensity(int round, Difficulty difficulty)
        {
            if (!roundScore || scoreMap != SessionSettings.ActiveMap)
            {
                roundScore = true;
                scoreMap = SessionSettings.ActiveMap;
                music.Stop(); music.clip = MapScore.Loop(scoreMap, 0);
                for (int i = 0; i < scoreLayers.Length; i++) MapScore.Loop(scoreMap, i + 1);
                double begin = AudioSettings.dspTime + 0.15;
                music.PlayScheduled(begin);
                for (int i = 0; i < scoreLayers.Length; i++)
                {
                    scoreLayers[i] = Source("Round score layer " + i, true);
                    scoreLayers[i].Stop(); scoreLayers[i].clip = MapScore.Loop(scoreMap, i + 1);
                    scoreLayers[i].volume = 0; scoreLayers[i].PlayScheduled(begin);
                }
            }
            intensity = Mathf.Clamp01(((int)difficulty + (round - 1) * 0.55f) / 5);
            scorePitch = 1 + Mathf.Min(0.2f, (round - 1) * 0.025f + (int)difficulty * 0.02f);
        }
        private void Update()
        {
            if (!roundScore || music == null) return;
            float fade = paused ? 0.3f : 1;
            music.pitch = scorePitch; music.volume = musicVolume * 0.8f * fade;
            for (int i = 0; i < scoreLayers.Length; i++)
            {
                if (scoreLayers[i] == null) continue;
                float level = i == 0 ? 0.35f + intensity * 0.6f : i == 1 ? 0.12f + intensity * 0.85f : 0.04f + intensity * 0.4f;
                scoreLayers[i].pitch = scorePitch;
                scoreLayers[i].volume = Mathf.MoveTowards(scoreLayers[i].volume, level * musicVolume * fade, Time.unscaledDeltaTime * 0.25f);
            }
        }
        public void PlayRoundCue(bool cleared) { OneShot(RoundScore.Cue(cleared), 0.8f, 1, 2); }
        public void PlayPickup() { OneShot(RoundScore.Pickup(), 0.8f, 1, 2); }
    }
}
