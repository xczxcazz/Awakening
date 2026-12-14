# Awakening (Project Bindu)

A contemplative 3D exploration game for PC, VR later. You live a life, click out of your body into an astral layer to see the threads between beings, and grow through compassion instead of combat. Progress is a felt state (Resonance), never a number.

**Engine:** Unity 6.7 LTS (`6000.7.0f1`, released Dec 9, 2026) with the Universal Render Pipeline (URP 17.7).
**Minimum PC:** a ~5-year-old laptop with integrated graphics, e.g. Intel Iris Xe G7 (i5-1135G7) or AMD Radeon Vega 7 (Ryzen 5 5500U), 8 GB dual-channel RAM, 1080p at 30 fps on low.
**VR:** later (late 2027 to 2028) through OpenXR on standalone headsets. Not set up yet; nothing here blocks it.

## Project rules

These hold everywhere in the game and in every pull request.

1. No physical violence anywhere. Harm and conflict are verbal or emotional only. No input strikes, shoves or injures any being.
2. Never show the Resonance meter as a number. Use the bindu-light, the world's look and its sound.
3. The binaural / isochronic ambient layer is on by default, with an opt-out in settings. It plays inside generative music (soft pads and bells per scene mood, `Core/Music.cs` + `Audio/MusicVoice.cs`, own volume slider) and the scene's ambience, never alone. Each breath in and out (hold B) plays a soft tone, never a breathing sound.
4. The flat PC game must run on integrated graphics. Every feature is budgeted against the "Integrated GPU" quality tier first.

**New computer, or Sneezy is gone?** See [RECOVERY.md](RECOVERY.md): download the game from Releases, or rebuild it from this repo.

## First-time setup (Windows or macOS)

1. **Install Git LFS** before cloning, once per machine: `git lfs install`. Art, audio and models are stored in LFS (see `.gitattributes`).
2. **Clone:** `git clone https://github.com/xczxcazz/Awakening.git`
3. **Install Unity Hub** from [unity.com/download](https://unity.com/download) and sign in (a free Personal licence is fine to start).
4. In Unity Hub, go to **Installs > Install Editor** and pick **Unity 6.7 LTS (6000.7.0f1)**. Add the module for your platform's build support and, if you want it, Visual Studio Community. (VS Code or Rider also work.)
5. In Unity Hub, go to **Projects > Add > Add project from disk** and pick the cloned folder.
6. **First open takes a while** (5 to 15 minutes). Unity downloads packages and builds the `Library/` folder, which is never committed.
   - If Unity asks to **enable the new Input System backends and restart**, choose **Yes**.
   - If the Package Manager reports a version mismatch on URP or another Unity package, open **Window > Package Manager**, select it, and click **Update** to the version it suggests. The manifest pins the versions current on Dec 12, 2026.
7. On first open the **project bootstrap runs automatically** and creates the URP assets, the two quality tiers, materials and all scenes. You can re-run it any time from the menu **Awakening > Set Up Project**; it only creates what is missing.
8. Open `Assets/_Awakening/Scenes/Marketplace.unity` and press **Play**.
9. The generated assets are already committed. If Unity creates new ones (for example after a bootstrap change), **commit them**: the `.meta` files, `Assets/_Awakening/Settings/`, `Assets/_Awakening/Scenes/`, `Assets/_Awakening/Art/Materials/`, `ProjectSettings/` and `Packages/packages-lock.json`. Never commit `Library/`, `Temp/`, `Logs/` or `UserSettings/` (already ignored).

## Play the whole game

Open `Assets/_Awakening/Scenes/Title.unity` and press **Play**. The title screen offers **Continue** (when a journey is saved), **New journey**, **Settings** and **Quit**. A journey runs life by life: an opening card, the life's scenes, its later years, a calm release into light, the Akashic review, the Horizon Sanctuary, then the next life. Every scene still plays on its own when opened directly, as before.

Progress saves when each step begins, every two minutes, from the pause menu (**Esc > Save and return to title**) and when the game quits. The save is one JSON file: `%USERPROFILE%\AppData\LocalLow\Awakening\Awakening\journey.json` on Windows. Delete it to start clean.

**Life 1 (Kai, Root)** plays start to end: the Lantern Market and Teo, then Kai's bike at the edge of the square (ready once Teo's knot is untangled, or after a few minutes either way: a life can end with little learned). Riding home closes the day; Kai's later years follow Teo's outcome, then a calm release into light, the **Akashic review** (memory spheres, including Teo's view of the morning; A / D or Tab to choose, E or click to look; nothing is scored), the **Horizon Sanctuary** with Nani (hold Q or walk to the Lantern to go on), and **Life 2 (Mira, Sacral)** opens in the Mirror Chamber. In the journey, reaching the warm light beyond the mirror once offers "Carry this light with you", which closes Mira's chapter: Mira's later years, release, the review (including Dov's view),, then the Horizon Sanctuary with Pella, the neighbour upstairs. Opened on its own, the Mirror Chamber still offers new visits without end, for practice.

**Lives 3 to 7** play on one greybox **Stage** scene (`Scenes/Stage.unity`, made by **Awakening > Set Up Game Shell**), which builds each chapter's set at runtime: **Lena** (Solar plexus) at the observatory, the council chamber and the dome years later (the Two Stories: rest your eyes on one of two lights), **Sol** (Heart) caring for old Dov, **Ama** (Throat) in Echo Square and on air, **the banyan** (Third eye; you are the tree, so only awareness moves), and **Nani** (Crown) in the garden. The same verbs throughout: walk to the soft light, E to speak, Space to click out, E on a knot while clicked out, hold B to breathe, pick a reply. Later chapters remember earlier lives (the banyan knows what Ama said). Sol, Ama and Nani meet loved ones on the shore (Dov, Bea, and everyone you have been); Lena and the banyan go straight on. After Nani, the **Bindu Singularity**: breathe to light the seven lives and drift into the bindu at the heart of a yantra, then the Lantern reveal and the ending. Continue after the ending opens the Bindu again to rest in. Opened on its own, the Stage offers a chapter chooser and the Bindu plays its finale without saving.

Chapters are data in `Core/Story/StoryChapters.cs`, run by the engine-free `ChapterRunner` (`Core/Story/ChapterScript.cs`), tested in `Tests/EditMode/StoryChapterTests.cs` (every chapter plays to its end whatever is chosen; writing rules). `Gameplay/Story/StoryStageDirector` turns each step into play; `Gameplay/Story/BinduDirector` is the finale.

The flow rules are engine-free in `Core/Journey/` (`JourneyFlow`, `LifeCatalog`, `PassageText`, the save format and a Resonance snapshot) with tests in `Tests/EditMode/JourneyTests.cs`. `Gameplay/Journey/JourneyDirector` runs them; scenes report progress with `JourneyDirector.SetFlag` and `JourneyDirector.CompleteStep`, which do nothing when no journey is running.

## Build for Windows (play without Unity)

- **From Unity:** **Awakening > Build Windows Player**. The build lands in `Builds/Windows/`; double-click `Awakening.exe`. Keep the folder together (the exe needs `Awakening_Data` and `UnityPlayer.dll` beside it).
- **From a terminal, Unity closed:** `.\tools\build-windows.ps1` (PowerShell, repo root). Same build, plus `Builds/Awakening-Windows-<version>.zip` to copy to another PC. Pass `-Unity "<path to Unity.exe>"` if Unity is not in the default Hub folder.
- Needs the **Windows Build Support (Mono)** module, which the Windows editor installs by default. Mono scripting, 64-bit, no C++ toolchain needed.
- The first build compiles every shader variant and takes longer; later builds are quicker. `Builds/` is never committed.
- The player opens borderless full screen at the desktop resolution. Settings has a 1280 x 720 window option. Unity's log is at `%USERPROFILE%\AppData\LocalLow\Awakening\Awakening\Player.log`.

## Controls (Marketplace greybox)

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move | WASD | Left stick |
| Look | Hold right mouse and drag | Right stick |
| Click out / back in | Space | Y / Triangle |
| Speak, look into a knot | E | A / Cross |
| Choose a reply | 1 to 4, or click | (mouse for now) |
| Breathe (hold in, release out) | Hold B | Right trigger |
| Rise / sink (astral) | R / F | Right / left shoulder |
| Sprint | Left Shift | Left stick click |
| Pause and settings | Esc | Start |
| Visit the Horizon Sanctuary (while clicked out) | Hold H | Hold D-pad up |
| Leave the Horizon Sanctuary | Hold Q | Hold B / Circle |

Try this: walk toward the fruit stall, get snapped at by Teo, click out, drift to him and look into the dark knot, return to your body, and answer him with what you saw. Breathing slowly with B (about 5.5 breaths a minute) while standing still settles the bindu-light.

### Mirror Chamber (Scene 2)

Open `Assets/_Awakening/Scenes/MirrorChamber.unity` and press **Play**. Same controls, plus **Tab** (D-pad right) to pick the next thought.

Critical thoughts orbit you as dark, heavy forms and slow you down. Walk to the mirror on the far wall and press E to meet one. You can agree with it (it gets heavier), push it away (it drifts back after a while), or answer it kindly. A thought you answered kindly dissolves into light over two slow breaths (hold B as the ring grows, release as it shrinks). Click out (Space) and sink (F) to follow a thought's thread down to the memory where it began; answering it from there takes one breath. When the room is clear and you have settled, the mirror opens into a hall of glass. Three breaths on the dais reach the warm white light. Each visit is remembered: new thoughts, a new colour (seven in all), keepsakes in the room and more of the hall.

## Layout

```
Assets/_Awakening/
  Scenes/            Marketplace, MirrorChamber, HorizonSanctuary, BinduSingularity, AkashicRecord (made by the bootstrap)
  Scripts/
    Core/            Awakening.Core: engine-free rules (Resonance model, gates, life review, Mirror Chamber session). No UnityEngine references.
    Gameplay/        Awakening.Gameplay: ResonanceSystem, click-out, player, breath, beings, knots, threads, Marketplace, MirrorChamber
    Audio/           Awakening.Audio: the adaptive soundscape (tone layer, harmonic bed, world bed, cues, knot hums)
    Presentation/    Awakening.Presentation: world feedback, bindu-light indicator, quality tier and render scale, mirror reflection
    Editor/          Awakening.Editor: project bootstrap (URP, quality, scenes)
  Tests/EditMode/    Awakening.Tests.EditMode: Resonance and Mirror Chamber rules tests
  Settings/          URP assets, post profile, Resonance tuning asset (made by the bootstrap)
  Art/ Audio/ Prefabs/
tools/ResonanceTests/  Runs the Core tests outside Unity with `dotnet test`
```

Assembly dependencies flow one way: `Core <- Gameplay <- Audio, Presentation <- Editor`. Core has no engine references, so the rules can be tested and reused anywhere.

## How the core systems work

**Resonance** (`Core/ResonanceModel.cs`) follows the Resonance Meter spec v0.1: `R = clamp(C - D, 0, 100)`, where Coherence (C) is slow and earned and Ego Distortion (D) is fast and reactive. Compassionate choices are the big gains; stillness and paced breathing are steady but capped at C 70. Coherence never decays from idling. D decays with an 8 s half-life (4 s while breathing, 1.5x faster while clicked out). Six bands drive everything the player sees and hears, with 3 points of hysteresis. Every number lives in `ResonanceTuning`, exposed as the `ResonanceTuning` asset under `Settings/Resonance/`.

**Click-out** (`Gameplay/AstralModeController.cs`) is never gated. The body sits in a meditative hold, awareness flies free, and the world runs at 0.15x (it slows, it never freezes). `WorldTime` is the only code that writes `Time.timeScale`. The meter ticks on real time.

**Breath** is keyboard or controller only (mic and wearables wait for VR). Settings offer hold, tap-per-breath and auto-pace modes, so nobody has to hold their breath to play.

**Audio** (`Audio/SoundscapeDirector.cs`, rules in `Core/Soundscape.cs`) is synthesized at runtime, so there are no audio files to ship yet. It installs itself in any scene with a `ResonanceSystem` and is one of the meter's aesthetic indicators:
- **Tone layer**, on by default with an opt-out in the pause menu. Headphones: 200 Hz in the left ear, 200 Hz plus the beat in the right. Speakers or a mono device: isochronic pulses at the beat instead. The beat starts around 10 Hz when the player is unsettled and settles toward 4.5 Hz as Resonance rises (6 Hz at Clear, like the browser prototype); click-out drifts it 1.5 Hz deeper. A one-time card on first launch asks "headphones or speakers".
- **Harmonic bed**: a semitone cluster when Fractured, a minor triad when Clouded, an open fifth when Settled, an open major chord when Clear, the harmonic series when Luminous and one just-intonation chord at Radiant. Ego Distortion detunes and muffles it. Paced breathing swells it with the breath. A personal theme fades in with practice (hook ready for the Practice Profile).
- **Click-out**: the bed opens up and gains a slow stereo shimmer, the world bed (Marketplace crowd) ducks and darkens, and knots hum where you can perceive them, resolving to a fifth when untangled.
- **Cues** play on their own from `ResonanceModel` events (compassion, reactive words, knot released, paced breath, band changes) and from click-out. Scenes can add more with `SoundscapeDirector.PlayCue`.
- Every number lives in `Core/AudioTuning.cs`, exposed as `Settings/Audio/Resources/AudioTuning.asset` (made by **Awakening > Set Up Audio**, which also runs on first open).

**Mirror Chamber** (`Core/Mirror/`, `Gameplay/MirrorChamber/`) runs its rules in an engine-free `MirrorChamberSession`. Meter changes use the spec's tags only: agreeing with a thought is Reactive (self-judgment), pushing it away is Neutral, a dissolved thought is SelfCompassion (InformedSelfCompassion after seeing its origin, 1.5x, once per form), seeing an origin gives nothing by itself, and reaching the light is the scene objective (UntangleKnot). The mirror opens on the spec's Mirror deep-layer gate (R 60 held 5 s). Visits are practice: they change what the next visit brings and never move the meter. The mirror is one reflection camera at 256 px tall on the iGPU tier (512 on Standard), off while clicked out; the hall's glass floor is faked with upside-down copies, no second pass.

**Graphics tiers.** "Integrated GPU" (default): 0.85 render scale with bilinear upscale, no MSAA, no HDR, no post-processing, one 1024 shadow map at 25 m, per-vertex extra lights. "Standard": full scale, 2x MSAA, HDR, soft shadows, and a post volume for saturation, vignette and grain. On Auto, the game picks the tier from the GPU and drops render scale (to 0.6 at the lowest) if the frame rate stays under 40 fps.

## Tests

- In Unity: **Window > General > Test Runner > EditMode > Run All**.
- Without Unity: `dotnet test tools/ResonanceTests` (needs the .NET 8 SDK). GitHub Actions runs this on every push that touches Core or the tests.

## Horizon Sanctuary (Scene 3)

Open `Assets/_Awakening/Scenes/HorizonSanctuary.unity` and press **Play**, or from any other scene click out (Space) and hold **H**. It is never gated by the meter.

A calm shoreline at night under a nebula. Nani, the grandparent from Life 1, waits by the water. Walk together along the shore: Nani leads at your pace, waits if you fall behind and comes back if you wander. Four shared memories wait as warm marks on the sand. Stand with one together and it builds itself out of light, line by line (breathing with B helps it form sooner; stepping away lets it fade back slowly, never at once). Press **E** beside Nani to walk on, sit together, or say goodbye whenever you are ready; every goodbye is a good one, and Nani rises into the stars as light. A small warm light up the dunes (the Lantern, your future self) walks you back. **Hold Q at any moment** to leave with a soft fade. There is no failure, no timer and no way into the water.

Rules are engine-free in `Core/Sanctuary/` (`SanctuarySession`, tuning, content) with tests in `Tests/EditMode/HorizonSanctuaryTests.cs`. Each kept memory and the farewell are SelfCompassion acts (once per life); nothing here adds Ego Distortion. The scene is built at runtime by `Gameplay/HorizonSanctuary/HorizonSanctuaryDirector.cs` and wired by **Awakening > Set Up Horizon Sanctuary** (runs by itself on first open). Budget: fog off, one moonlight with hard shadows, two per-vertex point lights, a textured sky dome and one star mesh, an unlit sea with an additive glitter path and foam, 80 motes.

## Not done yet

- Real art, the bindu-light's final look (white, warm, enveloping), and UI Toolkit screens to replace the IMGUI placeholders.
- Lives 3 to 7 and the Bindu are greybox: primitives, toasts and dialog panels, no art or voice yet. The Bindu's yantra is a stand-in until the Sri Yantra work (PR 11) lands. Visiting the shore mid-chapter restarts that chapter on return.
- OpenXR and a VR camera rig (late 2027 to 2028).
