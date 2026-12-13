using System.Collections.Generic;
using Awakening.Core;
using Awakening.Core.Journey;
using Awakening.Gameplay.MirrorChamber;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Awakening.Gameplay.Journey
{
    /// <summary>
    /// The Akashic life review between lives (greybox): a slow ring of memory spheres around the light of the life just
    /// lived, each joined to it by a thread. Look into a sphere to see a moment again, often through someone else's eyes
    /// (<see cref="AkashicReview"/>). Nothing is scored and nothing is required; go on to the shore whenever ready.
    ///
    /// Installs itself in the AkashicRecord scene, which stays empty. Opened on its own (no journey) it shows a sample
    /// Life 1 review. Budget: about fifty additive quads and a few line renderers; no lights needed.
    /// </summary>
    public sealed class AkashicReviewDirector : MonoBehaviour
    {
        const float RingRadius = 4.2f, CameraDistance = 10.5f, LineGap = 2.4f;

        ReviewMoment[] _moments;
        readonly List<Transform> _spheres = new List<Transform>();
        readonly List<Renderer> _sphereGlows = new List<Renderer>();
        readonly List<LineRenderer> _threads = new List<LineRenderer>();
        bool[] _seen;
        Transform _ring, _core;
        Transform[] _motes;
        int _selected, _open = -1, _shown;
        float _t, _ringAngle, _lineT, _lastMoveX;
        Camera _cam;
        MaterialPropertyBlock _block;
        bool _standalone;
        GUIStyle _title, _sub, _line, _box, _button, _hint;

        // ------------------------------------------------------------------ install

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallForFirstScene() => Install(SceneManager.GetActiveScene());

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Install(scene);
        }

        static void Install(Scene scene)
        {
            if (scene.name == GameScenes.AkashicRecord && FindFirstObjectByType<AkashicReviewDirector>() == null)
                new GameObject("AkashicReview", typeof(AkashicReviewDirector));
        }

        // ------------------------------------------------------------------ build

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _block = new MaterialPropertyBlock();

            var j = JourneyDirector.Instance;
            _standalone = j == null;
            _moments = AkashicReview.For(_standalone ? SampleSave() : j.Save);
            _seen = new bool[_moments.Length];
            Build();
            SoundHub.SetScene(gameObject.scene.name, MusicMood.Open, 0f, standalone: true);
        }

        /// <summary>What the review shows when the scene is opened on its own in the Editor.</summary>
        static GameSave SampleSave()
        {
            var s = new GameSave { step = JourneyStep.Review };
            var r = new LifeRecord { life = 1, knotsUntangled = 1, maturityDelta = 2 };
            r.flags.Add(PassageText.Flags.TeoUntangled);
            r.flags.Add(PassageText.Flags.VisitedSanctuary);
            s.records.Add(r);
            return s;
        }

        void Build()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                _cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.04f, 0.03f, 0.09f);
            _cam.fieldOfView = 50f;
            _cam.nearClipPlane = 0.1f;
            _cam.farClipPlane = 80f;
            RenderSettings.fog = false;

            var art = ShellArt.Get();
            var mat = MirrorArt.OrAdditive(art != null ? art.additive : null);

            _core = Glow(transform, mat, new Color(1f, 0.95f, 0.85f, 0.85f), Vector3.zero, 1.6f).transform;
            Glow(_core, mat, new Color(1f, 0.75f, 0.45f, 0.3f), Vector3.zero, 3.2f);

            _ring = new GameObject("Ring").transform;
            _ring.SetParent(transform, false);
            for (int i = 0; i < _moments.Length; i++)
            {
                float a = i * Mathf.PI * 2f / _moments.Length;
                var pos = new Vector3(Mathf.Sin(a) * RingRadius, 0.6f * Mathf.Sin(a * 2f), -Mathf.Cos(a) * RingRadius);
                var sphere = new GameObject("Memory_" + _moments[i].Id).transform;
                sphere.SetParent(_ring, false);
                sphere.localPosition = pos;
                _sphereGlows.Add(Glow(sphere, mat, new Color(0.7f, 0.75f, 1f, 0.7f), Vector3.zero, 1.1f));
                _spheres.Add(sphere);

                var lr = new GameObject("Thread").AddComponent<LineRenderer>();
                lr.transform.SetParent(transform, false);
                lr.sharedMaterial = mat;
                lr.positionCount = 2;
                lr.widthMultiplier = 0.035f;
                lr.useWorldSpace = true;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                _threads.Add(lr);
            }

            // Far constellation: the other lives' lights, not yet lit.
            _motes = new Transform[44];
            var rng = new System.Random(23);
            for (int i = 0; i < _motes.Length; i++)
            {
                var p = new Vector3((float)rng.NextDouble() * 50f - 25f, (float)rng.NextDouble() * 26f - 13f, 14f + (float)rng.NextDouble() * 20f);
                float warm = (float)rng.NextDouble();
                _motes[i] = Glow(transform, mat, Color.Lerp(new Color(0.55f, 0.6f, 1f, 0.35f), new Color(1f, 0.85f, 0.6f, 0.35f), warm), p, 0.25f + 0.35f * warm).transform;
            }
        }

        Renderer Glow(Transform parent, Material mat, Color color, Vector3 localPos, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = localPos;
            q.transform.localScale = Vector3.one * size;
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            MirrorArt.Tint(r, color, MirrorArt.Glow, _block);
            return r;
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _t += dt;
            if (_spheres.Count == 0) return;

            if (_open < 0) HandleBrowse();
            else HandleOpen(dt);

            // Turn the ring so the chosen memory drifts to the front.
            float target = _selected * 360f / _spheres.Count;
            _ringAngle = Mathf.LerpAngle(_ringAngle, target, 1f - Mathf.Exp(-dt * 2.2f));
            _ring.localRotation = Quaternion.Euler(0f, _ringAngle + Mathf.Sin(_t * 0.15f) * 3f, 0f);
            _cam.transform.position = new Vector3(Mathf.Sin(_t * 0.07f) * 0.6f, 1.2f + Mathf.Sin(_t * 0.11f) * 0.3f, -CameraDistance);
            _cam.transform.LookAt(new Vector3(0f, 0.1f, -RingRadius * 0.4f));

            float breath = 0.5f + 0.5f * Mathf.Sin(_t * Mathf.PI * 2f / 10.9f);
            _core.localScale = Vector3.one * (1.5f + 0.25f * breath);
            Face(_core);
            for (int i = 0; i < _spheres.Count; i++)
            {
                bool sel = i == _selected;
                float pulse = _seen[i] ? 1f : 0.85f + 0.15f * Mathf.Sin(_t * 2f + i);
                _spheres[i].localScale = Vector3.one * (sel ? 1.35f : 1f) * pulse;
                Face(_sphereGlows[i].transform);
                var c = _seen[i] ? new Color(1f, 0.82f, 0.5f, 0.85f) : new Color(0.7f, 0.75f, 1f, sel ? 0.85f : 0.55f);
                MirrorArt.Tint(_sphereGlows[i], c, MirrorArt.Glow, _block);
                var lr = _threads[i];
                lr.SetPosition(0, _core.position);
                lr.SetPosition(1, _spheres[i].position);
                var tc = _seen[i] ? new Color(1f, 0.8f, 0.45f, 0.6f) : new Color(0.6f, 0.65f, 1f, 0.2f);
                lr.startColor = lr.endColor = tc;
            }
            foreach (var m in _motes) Face(m);
        }

        void Face(Transform t)
        {
            if (_cam != null) t.rotation = Quaternion.LookRotation(t.position - _cam.transform.position);
        }

        void HandleBrowse()
        {
            float x = InputBridge.Move.x;
            if (Mathf.Abs(x) > 0.6f && Mathf.Abs(_lastMoveX) <= 0.6f) Select(_selected + (x > 0f ? 1 : -1));
            _lastMoveX = x;
            if (InputBridge.NextPressed) Select(_selected + 1);
            if (InputBridge.InteractPressed) OpenMoment(_selected);
        }

        void HandleOpen(float dt)
        {
            _lineT += dt;
            var lines = _moments[_open].Lines;
            bool pressed = InputBridge.InteractPressed || InputBridge.ChoicePressed == 1;
            if (_shown < lines.Length && (_lineT >= LineGap || (pressed && _lineT > 0.25f)))
            {
                _shown++;
                _lineT = 0f;
            }
            else if (_shown >= lines.Length && pressed && _lineT > 0.4f) CloseMoment();
            if (InputBridge.PausePressed) CloseMoment();
        }

        void Select(int i) => _selected = (i % _spheres.Count + _spheres.Count) % _spheres.Count;

        void OpenMoment(int i)
        {
            Select(i);
            _open = i;
            _shown = 1;
            _lineT = 0f;
        }

        void CloseMoment()
        {
            if (_open >= 0) _seen[_open] = true;
            _open = -1;
        }

        bool AllSeen()
        {
            foreach (bool s in _seen) if (!s) return false;
            return true;
        }

        // ------------------------------------------------------------------ GUI

        void Styles()
        {
            int u = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 42f), 14, 28);
            _title ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _sub ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Italic };
            _line ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true };
            _hint ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _box ??= new GUIStyle(GUI.skin.box) { padding = new RectOffset(24, 24, 18, 18) };
            _button ??= new GUIStyle(GUI.skin.button);
            _title.fontSize = Mathf.RoundToInt(u * 1.1f);
            _sub.fontSize = Mathf.RoundToInt(u * 0.75f);
            _line.fontSize = u;
            _hint.fontSize = Mathf.RoundToInt(u * 0.7f);
            _button.fontSize = Mathf.RoundToInt(u * 0.8f);
            var pale = new Color(0.95f, 0.91f, 0.84f);
            _title.normal.textColor = _line.normal.textColor = pale;
            _sub.normal.textColor = _hint.normal.textColor = new Color(pale.r, pale.g, pale.b, 0.65f);
        }

        void OnGUI()
        {
            if (PassageOverlay.Covering) return;
            Styles();
            float w = Screen.width, h = Screen.height;

            GUI.Label(new Rect(0f, h * 0.05f, w, _title.fontSize * 2f), "The Akashic Record", _title);

            if (_open < 0)
            {
                var m = _moments[_selected];
                GUI.Label(new Rect(w * 0.2f, h * 0.68f, w * 0.6f, _title.fontSize * 1.8f), m.Title, _title);
                GUI.Label(new Rect(w * 0.2f, h * 0.68f + _title.fontSize * 1.8f, w * 0.6f, _sub.fontSize * 1.8f), m.Viewpoint, _sub);
                GUI.Label(new Rect(w * 0.15f, h * 0.8f, w * 0.7f, _hint.fontSize * 2f),
                    "A / D or Tab  choose a memory      E or click  look into it", _hint);

                // Click a sphere to open it.
                for (int i = 0; i < _spheres.Count; i++)
                {
                    var sp = _cam.WorldToScreenPoint(_spheres[i].position);
                    if (sp.z <= 0f) continue;
                    float s = Mathf.Clamp(h * 0.09f, 40f, 110f);
                    if (GUI.Button(new Rect(sp.x - s * 0.5f, h - sp.y - s * 0.5f, s, s), GUIContent.none, GUIStyle.none)) OpenMoment(i);
                }

                var go = new Rect(w - Mathf.Min(360f, w * 0.4f) - 30f, h - _button.fontSize * 3.6f, Mathf.Min(360f, w * 0.4f), _button.fontSize * 2.4f);
                if (_standalone)
                    GUI.Label(go, "Sample review. Start from the Title scene to travel on.", _hint);
                else if (GUI.Button(go, AllSeen() ? "Go on to the shore" : "Go on to the shore (memories stay here)", _button))
                    JourneyDirector.CompleteStep();
                return;
            }

            var mo = _moments[_open];
            float bw = Mathf.Min(760f, w * 0.8f), bh = Mathf.Min(h * 0.5f, 420f);
            GUILayout.BeginArea(new Rect((w - bw) * 0.5f, h * 0.5f - bh * 0.35f, bw, bh), _box);
            GUILayout.Label(mo.Title, _title);
            GUILayout.Label(mo.Viewpoint, _sub);
            GUILayout.Space(10f);
            for (int i = 0; i < _shown && i < mo.Lines.Length; i++)
            {
                var prev = GUI.color;
                if (i == _shown - 1) GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_lineT / 1.1f));
                GUILayout.Label(mo.Lines[i], _line);
                GUI.color = prev;
            }
            GUILayout.FlexibleSpace();
            if (_shown >= mo.Lines.Length)
            {
                if (GUILayout.Button("Let the memory rest  (E)", _button)) CloseMoment();
            }
            else GUILayout.Label("E  to go on", _hint);
            GUILayout.EndArea();
        }
    }
}
