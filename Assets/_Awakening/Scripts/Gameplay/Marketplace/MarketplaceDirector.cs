using UnityEngine;

namespace Awakening.Gameplay.Marketplace
{
    /// <summary>
    /// Builds a greybox Marketplace (GDD Scene 1) at runtime from primitives so the scene file stays empty
    /// and merge-friendly until real art lands. Layout and the Teo encounter are ported from the browser prototype.
    ///
    /// iGPU budget: one directional light with hard shadows, flat ambient, linear fog, simple-lit materials,
    /// no realtime GI, no post stack by default. Replace pieces with prefabs as art arrives.
    /// Materials are assigned by the editor bootstrap (Awakening > Set Up Project) so shaders are included in builds.
    /// </summary>
    public sealed class MarketplaceDirector : MonoBehaviour
    {
        [Header("Materials (assigned by the project bootstrap)")]
        [SerializeField] Material groundMaterial;
        [SerializeField] Material stallMaterial;
        [SerializeField] Material buildingMaterial;
        [SerializeField] Material personMaterial;
        [SerializeField] Material playerMaterial;
        [SerializeField] Material vendorMaterial;
        [SerializeField] Material threadMaterial;
        [SerializeField] Material knotMaterial;

        [Header("Tuning")]
        [SerializeField] ResonanceTuningAsset tuning;
        [SerializeField] int commuterCount = 9;
        [SerializeField] int seed = 7;

        static readonly float[] StallAngles = { -2.6f, -1.95f, -1.25f, -0.55f, 0.2f, 2.35f, 3.0f };
        const int VendorStall = 2;

        static readonly string[] InnerStates =
        {
            "Late for a shift again", "Rehearsing a hard phone call", "Missing someone", "Worried about rent",
            "Quietly happy today", "Replaying an argument", "First week in this city", "Tired, carrying it well",
            "Looking for a gift",
        };

        const string TeoRoot =
            "This morning Teo opened a letter: the market won't renew his stall lease. Twelve years on this corner. " +
            "He hasn't told his family yet. The crates are the one thing he can still keep in order, so a stranger " +
            "brushing past them felt like one more thing taken.";

        void Awake()
        {
            Random.InitState(seed);
            var systems = EnsureSystems();
            BuildEnvironment();
            var player = BuildPlayer(out var playerKnot, out var visual);
            var rig = BuildCamera(player.transform);
            var motor = player.AddComponent<PlayerMotor>();
            motor.Bind(rig, visual);
            systems.Bind(motor, rig);
            var (teo, teoKnot) = BuildTeo();
            BuildCrowd();

            var field = new GameObject("SharedField").transform;
            field.SetParent(transform, false);
            field.position = new Vector3(0f, 9f, 0f);
            var web = new GameObject("ThreadWeb").AddComponent<ThreadWeb>();
            web.transform.SetParent(transform, false);
            web.Configure(threadMaterial != null ? threadMaterial : FallbackMaterial("Universal Render Pipeline/Particles/Unlit", true), field);

            var encounter = gameObject.AddComponent<TeoEncounter>();
            encounter.Bind(teo, teoKnot, playerKnot, player.transform);
        }

        AstralModeController EnsureSystems()
        {
            if (ResonanceSystem.Instance == null)
            {
                var go = new GameObject("ResonanceSystem");
                go.SetActive(false);
                // Inactive until tuned, so Awake reads the tuning asset.
                go.AddComponent<ResonanceSystem>().SetTuning(tuning);
                go.SetActive(true);
            }
            var systems = new GameObject("Systems");
            var astral = systems.AddComponent<AstralModeController>();
            systems.AddComponent<BreathInput>();
            systems.AddComponent<DialogueOverlay>();
            systems.AddComponent<AstralLabels>();
            systems.AddComponent<PauseMenu>();
            return astral;
        }

        void BuildEnvironment()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.52f, 0.5f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 90f;
            RenderSettings.fogColor = new Color(0.82f, 0.78f, 0.72f);

            if (FindFirstObjectByType<Light>() == null)
            {
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.1f;
                sun.color = new Color(1f, 0.95f, 0.86f);
                sun.shadows = LightShadows.Hard;
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(transform, false);
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            Paint(ground, groundMaterial, new Color(0.78f, 0.72f, 0.62f));

            var stalls = new GameObject("Stalls").transform;
            stalls.SetParent(transform, false);
            foreach (float a in StallAngles)
            {
                var g = new GameObject("Stall").transform;
                g.SetParent(stalls, false);
                g.position = new Vector3(Mathf.Cos(a) * 18f, 0f, Mathf.Sin(a) * 18f);
                g.rotation = Quaternion.Euler(0f, (-a - Mathf.PI / 2f) * Mathf.Rad2Deg, 0f);
                Box(g, stallMaterial, new Color(0.48f, 0.35f, 0.23f), new Vector3(0f, 0.5f, 0f), new Vector3(3.2f, 1f, 1.2f));
                Box(g, stallMaterial, new Color(0.8f, 0.45f, 0.3f), new Vector3(0f, 2.5f, 0f), new Vector3(3.6f, 0.1f, 1.9f));
            }

            var buildings = new GameObject("Buildings").transform;
            buildings.SetParent(transform, false);
            for (int i = 0; i < 20; i++)
            {
                float a = i / 20f * Mathf.PI * 2f, r = 40f + (i % 3) * 2f, h = 7f + (i * 7) % 9;
                var b = Box(buildings, buildingMaterial, new Color(0.85f, 0.71f, 0.54f),
                    new Vector3(Mathf.Cos(a) * r, h / 2f, Mathf.Sin(a) * r), new Vector3(9f, h, 6f));
                b.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
        }

        GameObject BuildPlayer(out Knot playerKnot, out Transform visual)
        {
            var root = new GameObject("Player");
            root.transform.position = new Vector3(0f, 0f, 13f);
            var cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1f, 0f);
            cc.height = 2f;
            cc.radius = 0.35f;
            visual = Person(root.transform, playerMaterial, new Color(0.16f, 0.62f, 0.56f));
            var being = root.AddComponent<Being>();
            being.Configure("player", "You", null, 0f);
            playerKnot = MakeKnot(root.transform, "knot/player", "Your own knot", null, 1.35f);
            return root;
        }

        CameraRig BuildCamera(Transform target)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.fieldOfView = 60f;
            cam.transform.position = target.position + new Vector3(0f, 4f, 7f);
            var rig = cam.GetComponent<CameraRig>();
            if (rig == null) rig = cam.gameObject.AddComponent<CameraRig>();
            rig.SetTarget(target);
            return rig;
        }

        (Being, Knot) BuildTeo()
        {
            float a = StallAngles[VendorStall];
            var root = new GameObject("Teo");
            root.transform.position = new Vector3(Mathf.Cos(a) * 15.2f, 0f, Mathf.Sin(a) * 15.2f);
            root.transform.rotation = Quaternion.LookRotation(-new Vector3(root.transform.position.x, 0f, root.transform.position.z));
            Person(root.transform, vendorMaterial, new Color(0.64f, 0.23f, 0.16f));
            var being = root.AddComponent<Being>();
            being.Configure("teo", "Teo, fruit seller", "Holding everything in order", 0.8f);
            var col = root.AddComponent<CapsuleCollider>();
            col.center = Vector3.up;
            col.height = 2f;
            col.radius = 0.35f;
            var knot = MakeKnot(root.transform, "knot/teo", "Beneath the knot", TeoRoot, 1.35f);
            return (being, knot);
        }

        void BuildCrowd()
        {
            var crowd = new GameObject("Crowd").transform;
            crowd.SetParent(transform, false);
            for (int i = 0; i < commuterCount; i++)
            {
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(8f, 22f);
                var p = new GameObject("Commuter_" + i);
                p.transform.SetParent(crowd, false);
                p.transform.position = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                Person(p.transform, personMaterial, Color.HSVToRGB(Random.value, 0.35f, 0.6f));
                var being = p.AddComponent<Being>();
                being.Configure("commuter-" + i, "Passer-by", InnerStates[i % InnerStates.Length], Random.Range(0f, 0.4f));
                var col = p.AddComponent<CapsuleCollider>();
                col.center = Vector3.up;
                col.height = 2f;
                col.radius = 0.3f;
                p.AddComponent<Commuter>();
            }
        }

        Knot MakeKnot(Transform parent, string id, string title, string distress, float height)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Knot";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            go.GetComponent<Renderer>().sharedMaterial = knotMaterial != null ? knotMaterial : FallbackMaterial("Universal Render Pipeline/Particles/Unlit", true);
            var only = go.AddComponent<AstralOnly>();
            only.Color = new Color(0.16f, 0.08f, 0.2f, 0.95f);
            var knot = go.AddComponent<Knot>();
            knot.Configure(id, title, distress);
            return knot;
        }

        Transform Person(Transform parent, Material mat, Color color)
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(parent, false);
            visual.localPosition = Vector3.up;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(visual, false);
            Paint(body, mat, color);
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(visual, false);
            head.transform.localPosition = new Vector3(0f, 0.9f, 0.15f);
            head.transform.localScale = Vector3.one * 0.25f;
            Paint(head, mat, new Color(0.85f, 0.65f, 0.5f));
            return visual;
        }

        GameObject Box(Transform parent, Material mat, Color color, Vector3 localPos, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.transform.SetParent(parent, false);
            b.transform.localPosition = localPos;
            b.transform.localScale = size;
            Paint(b, mat, color);
            return b;
        }

        static MaterialPropertyBlock s_Block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Paint(GameObject go, Material mat, Color color)
        {
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat != null ? mat : FallbackMaterial("Universal Render Pipeline/Simple Lit", false);
            // Per-object tint on one shared greybox material. Property blocks opt these renderers out of the
            // SRP Batcher, which is fine at greybox object counts; real art uses per-asset materials.
            s_Block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(s_Block);
            s_Block.SetColor(BaseColor, color);
            r.SetPropertyBlock(s_Block);
        }

        static Material s_Opaque, s_Transparent;

        static Material FallbackMaterial(string shaderName, bool transparent)
        {
            var cached = transparent ? s_Transparent : s_Opaque;
            if (cached != null) return cached;
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[Awakening] Shader '{shaderName}' not found. Run Awakening > Set Up Project so materials exist and ship in builds.");
                shader = Shader.Find("Sprites/Default");
            }
            var made = new Material(shader) { name = "Fallback_" + shaderName };
            if (transparent) s_Transparent = made; else s_Opaque = made;
            return made;
        }

    }
}
