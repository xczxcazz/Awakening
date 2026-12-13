using Awakening.Core;
using Awakening.Core.Journey;
using Awakening.Gameplay.MirrorChamber;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Awakening.Gameplay.Journey
{
    /// <summary>
    /// The title screen: Continue, New journey, Settings, Quit, over a slow bindu-light (soft white core, warm gold edge,
    /// motes drifting in). Installs itself in the Title scene, which the shell setup creates empty, so there is no
    /// hand-wired scene content. Everything is a handful of additive quads: cheap on integrated graphics.
    /// </summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        const int MoteCount = 36;

        enum Panel { Main, ConfirmNew, Settings }

        Panel _panel;
        GameSave _save;
        string _continueLabel;
        Transform _bindu;
        Renderer _core, _halo;
        Transform[] _motes;
        Vector3[] _moteSeeds;
        float _t;
        GUIStyle _title, _subtitle, _button, _label, _small, _box, _buttonRich, _labelRich, _version;

        // ------------------------------------------------------------------ install

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // sceneLoaded does not fire for the scene open when Play starts under Fast Enter Play Mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallForFirstScene() => Install(SceneManager.GetActiveScene());

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Install(scene);
        }

        static void Install(Scene scene)
        {
            if (scene.name == GameScenes.Title && FindFirstObjectByType<TitleScreen>() == null)
                new GameObject("TitleScreen", typeof(TitleScreen));
        }

        // ------------------------------------------------------------------ build

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (WorldTime.Paused) WorldTime.SetPaused(false);
            _save = SaveStore.Load();
            _continueLabel = _save != null ? JourneyFlow.Describe(_save) : null;
            BuildBackdrop();
            // Music and the tone layer on the title too (it was silent before Dec 13).
            SoundHub.SetScene(gameObject.scene.name, MusicMood.Open, 0f, standalone: true);
        }

        void BuildBackdrop()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.04f, 0.1f);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
            cam.fieldOfView = 50f;
            RenderSettings.fog = false;

            var art = ShellArt.Get();
            var mat = MirrorArt.OrAdditive(art != null ? art.additive : null);
            var glow = MirrorArt.Glow;

            _bindu = new GameObject("Bindu").transform;
            _bindu.SetParent(transform, false);
            _bindu.localPosition = new Vector3(2.6f, 0.3f, 0f);
            _halo = Quad(_bindu, mat, glow, new Color(1f, 0.78f, 0.45f, 0.35f), 6f);
            _core = Quad(_bindu, mat, glow, new Color(1f, 0.97f, 0.92f, 0.9f), 2.2f);

            _motes = new Transform[MoteCount];
            _moteSeeds = new Vector3[MoteCount];
            var rng = new System.Random(17);
            for (int i = 0; i < MoteCount; i++)
            {
                _moteSeeds[i] = new Vector3((float)rng.NextDouble() * Mathf.PI * 2f, 2.5f + (float)rng.NextDouble() * 6f, (float)rng.NextDouble());
                var c = Color.Lerp(new Color(1f, 0.85f, 0.6f, 0.5f), new Color(0.7f, 0.8f, 1f, 0.4f), _moteSeeds[i].z);
                _motes[i] = Quad(_bindu, mat, glow, c, 0.18f + 0.25f * _moteSeeds[i].z).transform;
            }
        }

        static Renderer Quad(Transform parent, Material mat, Texture tex, Color color, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localScale = Vector3.one * size;
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            MirrorArt.Tint(r, color, tex);
            return r;
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_bindu == null) return;
            // Breathing at about 5.5 breaths a minute, the same pace the game teaches.
            float breath = 0.5f + 0.5f * Mathf.Sin(_t * Mathf.PI * 2f / 10.9f);
            _core.transform.localScale = Vector3.one * (2f + 0.35f * breath);
            _halo.transform.localScale = Vector3.one * (5.4f + 1.4f * breath);
            for (int i = 0; i < _motes.Length; i++)
            {
                var s = _moteSeeds[i];
                // Each mote spirals slowly inward and is reborn at the edge.
                float life = Mathf.Repeat(_t * (0.025f + 0.02f * s.z) + s.z, 1f);
                float r = Mathf.Lerp(s.y, 0.3f, life);
                float a = s.x + _t * (0.08f + 0.05f * s.z) + life * 2f;
                _motes[i].localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.6f, 0.1f);
            }

            if (InputBridge.PausePressed && _panel != Panel.Main) ClosePanel();
        }

        void ClosePanel()
        {
            if (_panel == Panel.Settings)
            {
                SettingsStore.Current.listeningPromptSeen = true;
                SettingsStore.Save();
            }
            _panel = Panel.Main;
        }

        // ------------------------------------------------------------------ menu

        void Styles()
        {
            int u = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 40f), 14, 30);
            _title ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerLeft };
            _subtitle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            _button ??= new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 16, 8, 8), wordWrap = true };
            _label ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
            _small ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
            _box ??= new GUIStyle(GUI.skin.box) { padding = new RectOffset(20, 20, 16, 16) };
            _title.fontSize = u * 3;
            _subtitle.fontSize = Mathf.RoundToInt(u * 0.95f);
            _button.fontSize = u;
            _label.fontSize = Mathf.RoundToInt(u * 0.8f);
            _small.fontSize = Mathf.RoundToInt(u * 0.65f);
            _buttonRich ??= new GUIStyle(_button) { richText = true };
            _labelRich ??= new GUIStyle(_label) { richText = true };
            _version ??= new GUIStyle(_small) { alignment = TextAnchor.LowerRight };
            _buttonRich.fontSize = _button.fontSize;
            _labelRich.fontSize = _label.fontSize;
            _version.fontSize = _small.fontSize;
            var pale = new Color(0.95f, 0.91f, 0.84f);
            _title.normal.textColor = _subtitle.normal.textColor = pale;
            _small.normal.textColor = _version.normal.textColor = new Color(pale.r, pale.g, pale.b, 0.6f);
        }

        void OnGUI()
        {
            if (PassageOverlay.Covering && JourneyDirector.Active) return;
            Styles();
            float w = Screen.width, h = Screen.height;
            float x = w * 0.09f, colW = Mathf.Min(w * 0.36f, 560f);

            GUI.Label(new Rect(x, h * 0.14f, colW * 1.5f, _title.fontSize * 1.4f), "Awakening", _title);
            GUI.Label(new Rect(x + 4f, h * 0.14f + _title.fontSize * 1.45f, colW, _subtitle.fontSize * 3f), "A journey of seven lives.", _subtitle);

            float bh = _button.fontSize * 2.4f, gap = _button.fontSize * 0.6f;
            var area = new Rect(x, h * 0.42f, colW, h * 0.5f);

            switch (_panel)
            {
                case Panel.Main:
                    GUILayout.BeginArea(area);
                    if (_save != null)
                    {
                        if (GUILayout.Button("Continue\n<size=" + _small.fontSize + ">" + _continueLabel + "</size>", _buttonRich, GUILayout.Height(bh * 1.25f)))
                            JourneyDirector.Continue();
                        GUILayout.Space(gap);
                    }
                    if (GUILayout.Button("New journey", _button, GUILayout.Height(bh)))
                    {
                        if (_save != null) _panel = Panel.ConfirmNew;
                        else JourneyDirector.StartNew();
                    }
                    GUILayout.Space(gap);
                    if (GUILayout.Button("Settings", _button, GUILayout.Height(bh))) _panel = Panel.Settings;
                    GUILayout.Space(gap);
                    if (GUILayout.Button("Quit", _button, GUILayout.Height(bh))) PauseMenu.QuitGame();
                    GUILayout.EndArea();
                    break;

                case Panel.ConfirmNew:
                    GUILayout.BeginArea(area, _box);
                    GUILayout.Label("Begin a new journey from Life 1? Your saved journey will be replaced.", _label);
                    GUILayout.Space(gap);
                    if (GUILayout.Button("Begin again", _button, GUILayout.Height(bh))) JourneyDirector.StartNew();
                    if (GUILayout.Button("Keep my journey", _button, GUILayout.Height(bh))) _panel = Panel.Main;
                    GUILayout.EndArea();
                    break;

                case Panel.Settings:
                    var settingsArea = new Rect(x, h * 0.3f, Mathf.Min(520f, w - 2f * x), Mathf.Min(620f, h * 0.66f));
                    GUILayout.BeginArea(settingsArea, _box);
                    GUILayout.Label("<b>Settings</b>", _labelRich);
                    SettingsPanel.Draw(SettingsStore.Current, _label);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Done", _button, GUILayout.Height(bh))) ClosePanel();
                    GUILayout.EndArea();
                    break;
            }

            GUI.Label(new Rect(x, h - _small.fontSize * 3.2f, w * 0.6f, _small.fontSize * 2.4f),
                "Best with headphones. A gentle tone layer plays by default; you can change or turn it off in Settings.", _small);
            GUI.Label(new Rect(w - 220f, h - _small.fontSize * 2.2f, 200f, _small.fontSize * 1.6f), "v" + Application.version, _version);
        }
    }
}
