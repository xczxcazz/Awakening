using Awakening.Core.Journey;
using Awakening.Gameplay.Journey;
using UnityEngine;

namespace Awakening.Gameplay.Marketplace
{
    /// <summary>
    /// Life 1's chapter in the Lantern Market, when played as part of a journey: Kai's bike waits at the edge of the square,
    /// and riding home as evening falls closes the chapter (and with it the life: Kai's later years follow as a passage).
    ///
    /// The bike is ready once Teo's knot is untangled, or after a while either way: a life can end with little learned
    /// (story arc, "no fail state"), and the Akashic review shows what rippled. Only installed when a journey runs, so the
    /// Marketplace opened on its own plays exactly as before.
    /// </summary>
    [DefaultExecutionOrder(50)] // after TeoEncounter, which clears the prompt line each frame
    public sealed class MarketplaceChapter : MonoBehaviour
    {
        static readonly Vector3 BikeSpot = new Vector3(-2.2f, 0f, 24f);
        const float RideDistance = 2.6f;
        /// <summary>Real seconds in the square before the bike is ready even if Teo's knot is still tight.</summary>
        const float OpenAfterSeconds = 240f;

        TeoEncounter _teo;
        Transform _bike, _glow;
        float _time;
        bool _ready, _announced, _riding;

        // On every load of the Marketplace while a journey is in Life 1's chapter, including coming back from the shore.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            var j = JourneyDirector.Instance;
            if (mode != UnityEngine.SceneManagement.LoadSceneMode.Single || j == null || scene.name != GameScenes.Marketplace) return;
            var chapter = JourneyFlow.CurrentChapter(j.Save);
            if (chapter == null || chapter.Scene != GameScenes.Marketplace) return;
            if (FindFirstObjectByType<MarketplaceChapter>() == null) new GameObject("MarketplaceChapter", typeof(MarketplaceChapter));
        }

        void Start()
        {
            _teo = FindFirstObjectByType<TeoEncounter>();
            BuildBike();
        }

        void BuildBike()
        {
            _bike = new GameObject("KaisBike").transform;
            _bike.position = BikeSpot;
            _bike.rotation = Quaternion.Euler(0f, 70f, 0f);
            var art = ShellArt.Get();
            var mat = MirrorChamber.MirrorArt.OrOpaque(art != null ? art.greybox : null);
            var frame = new Color(0.16f, 0.55f, 0.5f);
            Part(PrimitiveType.Cylinder, mat, new Color(0.12f, 0.12f, 0.14f), new Vector3(-0.55f, 0.35f, 0f), new Vector3(0.7f, 0.03f, 0.7f), Quaternion.Euler(90f, 0f, 0f));
            Part(PrimitiveType.Cylinder, mat, new Color(0.12f, 0.12f, 0.14f), new Vector3(0.55f, 0.35f, 0f), new Vector3(0.7f, 0.03f, 0.7f), Quaternion.Euler(90f, 0f, 0f));
            Part(PrimitiveType.Cube, mat, frame, new Vector3(0f, 0.6f, 0f), new Vector3(1.1f, 0.06f, 0.06f), Quaternion.Euler(0f, 0f, -12f));
            Part(PrimitiveType.Cube, mat, frame, new Vector3(-0.2f, 0.75f, 0f), new Vector3(0.06f, 0.5f, 0.06f), Quaternion.identity);
            Part(PrimitiveType.Cube, mat, new Color(0.85f, 0.6f, 0.3f), new Vector3(-0.55f, 0.72f, 0f), new Vector3(0.4f, 0.3f, 0.36f), Quaternion.identity); // parcel crate
            Part(PrimitiveType.Cube, mat, frame, new Vector3(0.45f, 0.9f, 0f), new Vector3(0.06f, 0.06f, 0.5f), Quaternion.identity);

            // A small warm glow over the bike once it is time to go (the evening lamp).
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            _glow = q.transform;
            _glow.SetParent(_bike, false);
            _glow.localPosition = new Vector3(0f, 1.8f, 0f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = MirrorChamber.MirrorArt.OrAdditive(art != null ? art.additive : null);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MirrorChamber.MirrorArt.Tint(r, new Color(1f, 0.8f, 0.5f, 0.7f), MirrorChamber.MirrorArt.Glow);
            _glow.gameObject.SetActive(false);
        }

        void Part(PrimitiveType type, Material mat, Color color, Vector3 pos, Vector3 scale, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_bike, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            MirrorChamber.MirrorArt.Tint(r, color);
        }

        void Update()
        {
            if (_riding || WorldTime.Paused || PassageOverlay.Covering) return;
            _time += Time.unscaledDeltaTime;
            var ui = DialogueOverlay.Instance;
            bool resolved = _teo != null && _teo.Resolved;

            if (!_ready && (resolved || _time >= OpenAfterSeconds))
            {
                _ready = true;
                _glow.gameObject.SetActive(true);
            }
            if (_ready && !_announced && ui != null && !ui.IsOpen)
            {
                _announced = true;
                // Let the "threads run gold" moment breathe before the next line.
                ui.Toast(resolved
                    ? "When you are ready, your bike waits at the edge of the square."
                    : "The light is getting long. Your bike waits at the edge of the square.", 7f);
            }
            if (_glow != null && _glow.gameObject.activeSelf && Camera.main != null)
            {
                _glow.rotation = Quaternion.LookRotation(_glow.position - Camera.main.transform.position);
                _glow.localScale = Vector3.one * (1.1f + 0.15f * Mathf.Sin(_time * 1.2f));
            }

            var player = _teo != null ? _teo.Player : null;
            if (!_ready || player == null || ui == null || ui.IsOpen) return;
            bool astral = AstralModeController.Instance != null && AstralModeController.Instance.IsAstral;
            bool near = !astral && Vector3.Distance(player.position, _bike.position) < RideDistance;
            if (!near) return;
            ui.Prompt("E  Ride home as evening falls");
            if (InputBridge.InteractPressed)
            {
                ui.Open("Kai's bike", resolved
                        ? "The square is quieter now. Somewhere behind you, Teo is laughing at something."
                        : "The square is still loud. Whatever Teo is carrying, he is still carrying it.",
                    new DialogueOverlay.Option("Ride home. (This closes Kai's day, and Kai's life goes on into old age.)", Ride),
                    new DialogueOverlay.Option("Not yet.", null));
            }
        }

        void Ride()
        {
            _riding = true;
            DialogueOverlay.Instance?.Prompt(null);
            JourneyDirector.CompleteStep();
        }
    }
}
