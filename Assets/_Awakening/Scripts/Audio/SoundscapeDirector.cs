using Awakening.Core;
using Awakening.Gameplay;
using Awakening.Gameplay.HorizonSanctuary;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Awakening.Audio
{
    /// <summary>
    /// The game-wide adaptive soundscape. Installs itself in any scene that has a <see cref="ResonanceSystem"/>,
    /// reads the meter, click-out, breath and settings each frame, maps them through the engine-free
    /// <see cref="SoundscapeMixer"/>, and drives the voices:
    ///   BinauralLayer (tone layer), ResonanceDrone (harmonic bed + theme + astral shimmer),
    ///   WorldBed (physical ambience), CueVoice (one-shots), MusicVoice (generative pads and bells from
    ///   <see cref="MusicComposer"/>) and a KnotHum per nearby knot.
    /// Scenes without a Resonance system (title, Akashic review) get music too by calling <see cref="SoundHub.SetScene"/>
    /// with standalone set. Gameplay code asks for cues through <see cref="SoundHub.Play"/> (it cannot see this assembly).
    ///
    /// Game events reach it without scene code: tagged acts, knot releases and paced breaths come from
    /// <see cref="ResonanceModel"/> events, click-out from <see cref="AstralModeController.Toggled"/>.
    ///
    /// API for scenes (safe to call when no soundscape exists):
    ///   <see cref="PlayCue"/>             e.g. Mirror Chamber: PlayCue(SoundCue.Release) when a heavy form dissolves
    ///                                     (a SelfCompassion act already plays the Compassion cue by itself)
    ///   <see cref="SetSceneProfile"/>     override the key and world bed, e.g. a quiet room turning abstract
    ///   <see cref="SetPracticeLevel"/>    0..1 from the Practice Profile, grows the personal theme
    ///   <see cref="SetBedOverride"/>      scale the world bed for a moment (0..1), e.g. while a memory plays
    /// Horizon Sanctuary events (<see cref="SanctuaryEvents"/>) are followed directly: kept memories and the farewell
    /// play the Release cue, and the shoreline wash hushes while a memory forms.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class SoundscapeDirector : MonoBehaviour
    {
        public static SoundscapeDirector Instance { get; private set; }

        static float s_practice01;
        static float s_bedOverride = 1f;
        static bool s_hasProfileOverride;
        static SceneSoundProfile s_profileOverride;

        AudioTuning _tuning;
        BinauralLayer _tone;
        ResonanceDrone _drone;
        WorldBed _bed;
        CueVoice _cues;
        MusicVoice _music;
        MusicComposer _composer;
        readonly System.Collections.Generic.List<MusicNote> _notes = new System.Collections.Generic.List<MusicNote>();
        MusicMood _mood;
        string _sceneName;
        readonly System.Collections.Generic.List<KnotHum> _hums = new System.Collections.Generic.List<KnotHum>();

        SceneSoundProfile _profile;
        ResonanceModel _boundModel;
        AstralModeController _boundAstral;
        int _outputChannels = 2;
        float _knotScanTimer, _lastBandCueAt = -10f, _lastActCueAt = -10f;

        public AudioTuning Tuning => _tuning;
        public SceneSoundProfile Profile => s_hasProfileOverride ? s_profileOverride : _profile;

        // ------------------------------------------------------------------ public API

        /// <summary>Play a one-shot cue in the current scene's key. No-op without a soundscape.</summary>
        public static void PlayCue(SoundCue cue)
        {
            var d = Instance;
            if (d == null || d._cues == null) return;
            d._cues.Play(cue, CueLibrary.LevelFor(cue, d._tuning) * Mathf.Clamp01(SettingsStore.Current.soundscapeVolume), d.Profile.rootHz);
        }

        /// <summary>Override the scene's key and world bed until <see cref="ClearSceneProfile"/> or the next scene load.</summary>
        public static void SetSceneProfile(float rootHz, float worldBed01)
        {
            s_profileOverride = new SceneSoundProfile(SceneManager.GetActiveScene().name, rootHz, worldBed01);
            s_hasProfileOverride = true;
        }

        public static void ClearSceneProfile() => s_hasProfileOverride = false;

        /// <summary>0..1 practice level from the reinforcement system's Practice Profile. Fades in the personal theme.</summary>
        public static void SetPracticeLevel(float practice01) => s_practice01 = Mathf.Clamp01(practice01);

        /// <summary>Temporarily scale the world bed, 0..1 (1 = normal).</summary>
        public static void SetBedOverride(float scale01) => s_bedOverride = Mathf.Clamp01(scale01);

        // ------------------------------------------------------------------ install

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Fast Enter Play Mode (default in 6.7) skips domain reload.
            Instance = null;
            s_practice01 = 0f;
            s_bedOverride = 1f;
            s_hasProfileOverride = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SoundHub.Reset();
            SoundHub.SceneSet += TryInstall;
            SoundHub.CueRequested += PlayCue;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallForFirstScene() => TryInstall();

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) s_hasProfileOverride = false;
            TryInstall();
        }

        static void TryInstall()
        {
            if (Instance != null) return;
            bool standalone = SoundHub.TryGet(SceneManager.GetActiveScene().name, out var hub) && hub.standalone;
            if (ResonanceSystem.Instance == null && !standalone) return;
            if (FindFirstObjectByType<SoundscapeDirector>() != null) return; // placed in the scene by hand
            new GameObject("Soundscape").AddComponent<SoundscapeDirector>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            var asset = Resources.Load<AudioTuningAsset>(AudioTuningAsset.ResourceName);
            // Copy so runtime changes never write back into the asset in the Editor.
            _tuning = asset != null ? JsonUtility.FromJson<AudioTuning>(JsonUtility.ToJson(asset.audio)) : new AudioTuning();
            _profile = _tuning.ProfileFor(gameObject.scene.name);

            _tone = Voice<BinauralLayer>("ToneLayer");
            _drone = Voice<ResonanceDrone>("HarmonicBed");
            _bed = Voice<WorldBed>("WorldBed");
            _cues = Voice<CueVoice>("Cues");
            _cues.SetPolyphony(_tuning.maxConcurrentCueNotes);
            _music = Voice<MusicVoice>("Music");
            _composer = new MusicComposer(System.Environment.TickCount);
            _sceneName = gameObject.scene.name;
            _mood = SoundHub.DefaultMood(_sceneName);
            _music.SetChord(_composer.Chord, _profile.rootHz);
            BreathInput.InhaleStarted += OnInhale;
            BreathInput.ExhaleStarted += OnExhale;
            _drone.themeRatios = _tuning.themeRatios;

            UpdateOutputChannels();
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;

            if (!SettingsStore.Current.listeningPromptSeen) gameObject.AddComponent<ListeningPrompt>();
            ScanKnots();

            // Horizon Sanctuary: a kept memory and the farewell resolve like a released knot.
            // (The SelfCompassion act each one carries already plays the Compassion bell through ActApplied.)
            SanctuaryEvents.EchoKept += OnSanctuaryRelease;
            SanctuaryEvents.FarewellSaid += OnSanctuaryFarewell;
        }

        void OnInhale() => PlayCue(SoundCue.BreathIn);
        void OnExhale() => PlayCue(SoundCue.BreathOut);

        void OnSanctuaryRelease(string echoId) => PlayCue(SoundCue.Release);
        void OnSanctuaryFarewell() => PlayCue(SoundCue.Release);

        T Voice<T>(string name) where T : ProceduralVoice
        {
            var go = new GameObject(name, typeof(AudioSource));
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        void OnAudioConfigurationChanged(bool deviceWasChanged) => UpdateOutputChannels();

        void UpdateOutputChannels() => _outputChannels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            var system = ResonanceSystem.Instance;
            BindEvents(system);

            var astral = AstralModeController.Instance;
            var prefs = SettingsStore.Current;
            var profile = Profile;
            var input = new SoundscapeInput
            {
                band = system != null ? system.Model.Band : ResonanceBand.Settled,
                distortion01 = system != null ? system.AudioDistortion01 : 0f,
                astralBlend = astral != null ? astral.Blend : 0f,
                paused = WorldTime.Paused,
                breathing = system != null && system.Model.Breathing,
                breathPhase01 = BreathInput.PacingPhase01,
                outputChannels = _outputChannels,
                practice01 = s_practice01,
                sceneWorldBed = SceneBed(profile) * s_bedOverride * (1f - _tuning.sanctuaryMemoryBedDuck * SanctuaryEvents.Forming01),
            };
            var mix = SoundscapeMixer.Mix(_tuning, prefs, input);

            _tone.targetBinaural = mix.binauralGain;
            _tone.targetIsochronic = mix.isochronicGain;
            _tone.targetCarrierHz = mix.carrierHz;
            _tone.targetBeatHz = mix.beatHz;
            _tone.beatGlideSeconds = _tuning.beatGlideSeconds;
            _tone.modeCrossfadeSeconds = _tuning.modeCrossfadeSeconds;

            _drone.targetChord = (int)mix.chord;
            _drone.targetGain = mix.droneGain;
            _drone.targetDetuneCents = mix.detuneCents;
            _drone.targetCutoffHz = mix.cutoffHz;
            _drone.targetShimmer = mix.shimmerGain;
            _drone.targetThemeVoices = mix.themeVoices;
            _drone.targetRootHz = profile.rootHz;
            _drone.chordCrossfadeSeconds = _tuning.chordCrossfadeSeconds;
            _drone.themeLevel = _tuning.themeLevel;
            _drone.shimmerRateHz = _tuning.astralShimmerRateHz;

            _bed.targetGain = mix.worldBedGain;
            _bed.targetCutoffHz = mix.worldBedCutoffHz;

            float blend = WorldTime.Paused ? 0f : input.astralBlend;
            float volume = Mathf.Clamp01(prefs.soundscapeVolume);
            foreach (var hum in _hums) hum.Drive(blend, profile.rootHz * 2f, volume);

            UpdateMusic(system, input, prefs, profile);

            _knotScanTimer -= Time.unscaledDeltaTime;
            if (_knotScanTimer <= 0f) ScanKnots();
        }

        float SceneBed(SceneSoundProfile profile) =>
            SoundHub.TryGet(_sceneName, out var hub) && hub.worldBed >= 0f ? hub.worldBed : profile.worldBed;

        void UpdateMusic(ResonanceSystem system, in SoundscapeInput input, PlayerPreferences prefs, SceneSoundProfile profile)
        {
            var mood = SoundHub.TryGet(_sceneName, out var hub) ? hub.mood : SoundHub.DefaultMood(_sceneName);
            var band = system != null ? system.Model.Band : ResonanceBand.Clear;
            _notes.Clear();
            bool changed = _composer.Tick(Time.unscaledDeltaTime, mood, band, input.paused, _notes);
            _mood = mood;
            if (changed) _music.SetChord(_composer.Chord, profile.rootHz);
            foreach (var n in _notes) _music.Ring(n, profile.rootHz);

            float level = Mathf.Clamp01(prefs.musicVolume);
            if (input.paused) level *= _tuning.musicPausedLevel;
            level *= Mathf.Lerp(1f, _tuning.musicAstralLevel, input.astralBlend);
            // Breathing in swells the pad a little, like the drone.
            float swell = input.breathing ? 1f + 0.2f * (2f * BreathEnvelope.Swell(input.breathPhase01, _tuning.breathInhaleFraction) - 1f) : 1f;
            _music.targetPadGain = _tuning.musicPadLevel * level * swell;
            _music.targetMelodyGain = _tuning.musicMelodyLevel * level;
            _music.padCutoffHz = _tuning.musicPadCutoffHz;
            _music.crossfadeSeconds = _tuning.musicChordCrossfadeSeconds;
            _music.echoSeconds = _tuning.musicEchoSeconds;
            _music.echoFeedback = _tuning.musicEchoFeedback;
            _music.echoMix = _tuning.musicEchoMix;
        }

        void ScanKnots()
        {
            _knotScanTimer = 3f;
            for (int i = _hums.Count - 1; i >= 0; i--)
            {
                if (_hums[i] != null && _hums[i].Knot != null) continue;
                if (_hums[i] != null) Destroy(_hums[i].gameObject); // its knot left the scene
                _hums.RemoveAt(i);
            }
            if (_hums.Count >= _tuning.maxKnotVoices) return;
            var knots = FindObjectsByType<Knot>(FindObjectsSortMode.None);
            foreach (var knot in knots)
            {
                if (_hums.Count >= _tuning.maxKnotVoices) break;
                if (knot.Untangled || _hums.Exists(h => h.Knot == knot)) continue;
                _hums.Add(KnotHum.Attach(knot, _tuning, transform));
            }
        }

        // ------------------------------------------------------------------ events -> cues

        void BindEvents(ResonanceSystem system)
        {
            var model = system != null ? system.Model : null;
            if (model != _boundModel)
            {
                if (_boundModel != null)
                {
                    _boundModel.ActApplied -= OnAct;
                    _boundModel.KnotReleased -= OnKnotReleased;
                    _boundModel.BreathCompleted -= OnBreath;
                    _boundModel.BandChanged -= OnBandChanged;
                }
                _boundModel = model;
                if (model != null)
                {
                    model.ActApplied += OnAct;
                    model.KnotReleased += OnKnotReleased;
                    model.BreathCompleted += OnBreath;
                    model.BandChanged += OnBandChanged;
                }
            }

            var astral = AstralModeController.Instance;
            if (astral != _boundAstral)
            {
                if (_boundAstral != null) _boundAstral.Toggled -= OnAstralToggled;
                _boundAstral = astral;
                if (astral != null) astral.Toggled += OnAstralToggled;
            }
        }

        void OnAct(ResonanceAct act)
        {
            if (!CueLibrary.TryCueForAct(act, out var cue)) return;
            _lastActCueAt = Time.unscaledTime;
            PlayCue(cue);
        }

        void OnKnotReleased(string knotId)
        {
            _lastActCueAt = Time.unscaledTime;
            PlayCue(SoundCue.Release);
        }

        void OnBreath(BreathQuality quality)
        {
            if (quality == BreathQuality.Paced) PlayCue(SoundCue.BreathPaced);
        }

        void OnBandChanged(ResonanceBand from, ResonanceBand to)
        {
            float now = Time.unscaledTime;
            // A choice already spoke for this change; and hysteresis aside, never chatter on band edges.
            if (now - _lastActCueAt < 1.5f || now - _lastBandCueAt < 8f) return;
            _lastBandCueAt = now;
            PlayCue(to > from ? SoundCue.BandRise : SoundCue.BandFall);
        }

        void OnAstralToggled(bool on) => PlayCue(on ? SoundCue.ClickOut : SoundCue.ClickIn);

        void OnDestroy()
        {
            SanctuaryEvents.EchoKept -= OnSanctuaryRelease;
            SanctuaryEvents.FarewellSaid -= OnSanctuaryFarewell;
            BreathInput.InhaleStarted -= OnInhale;
            BreathInput.ExhaleStarted -= OnExhale;
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
            BindEventsToNothing();
            if (Instance == this) Instance = null;
        }

        void BindEventsToNothing()
        {
            if (_boundModel != null)
            {
                _boundModel.ActApplied -= OnAct;
                _boundModel.KnotReleased -= OnKnotReleased;
                _boundModel.BreathCompleted -= OnBreath;
                _boundModel.BandChanged -= OnBandChanged;
                _boundModel = null;
            }
            if (_boundAstral != null)
            {
                _boundAstral.Toggled -= OnAstralToggled;
                _boundAstral = null;
            }
        }
    }
}
