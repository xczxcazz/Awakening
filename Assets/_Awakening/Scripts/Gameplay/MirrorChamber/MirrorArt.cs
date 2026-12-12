using UnityEngine;
using UnityEngine.Rendering;

namespace Awakening.Gameplay.MirrorChamber
{
    /// <summary>
    /// Greybox art for the Mirror Chamber, generated at runtime so the repo ships no textures or meshes yet:
    /// small CPU textures made once (glow disc, ring, flower of life, monolith gradient, night window),
    /// a subdivided quad for vertex-lit walls, lumpy thought meshes and line meshes.
    /// Everything is unlit or Simple Lit, alpha or additive; nothing needs depth or opaque textures (iGPU tier).
    /// </summary>
    public static class MirrorArt
    {
        public static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        static Texture2D s_Glow, s_Ring, s_Flower, s_Monolith, s_Disc;
        static Mesh s_Grid;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Glow = s_Ring = s_Flower = s_Monolith = s_Disc = null;
            s_Grid = null;
            s_Opaque = s_Alpha = s_Additive = null;
        }

        // ------------------------------------------------------------------ materials

        /// <summary>
        /// Transparent URP Unlit / Particles Unlit setup shared by the editor bootstrap and the runtime fallback.
        /// Additive is double-sided so quads (monoliths, glows, overlays) read from both sides.
        /// </summary>
        public static void ConfigureTransparent(Material mat, bool additive)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_ZWrite", 0f);
            if (additive) mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_BaseColor", Color.white);
        }

        static Material s_Opaque, s_Alpha, s_Additive;

        public static Material OrOpaque(Material m) => m != null ? m : s_Opaque ??= Make("Universal Render Pipeline/Simple Lit", false, false);
        public static Material OrAlpha(Material m) => m != null ? m : s_Alpha ??= Make("Universal Render Pipeline/Unlit", true, false);
        public static Material OrAdditive(Material m) => m != null ? m : s_Additive ??= Make("Universal Render Pipeline/Particles/Unlit", true, true);

        static Material Make(string shaderName, bool transparent, bool additive)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[Awakening] Shader '{shaderName}' not found. Run Awakening > Set Up Project so materials exist and ship in builds.");
                shader = Shader.Find("Sprites/Default");
            }
            var mat = new Material(shader) { name = "Fallback_" + shaderName };
            if (transparent) ConfigureTransparent(mat, additive);
            return mat;
        }

        /// <summary>Tint (and optionally texture) a renderer through a property block, so shared materials stay shared.</summary>
        public static void Tint(Renderer r, Color c, Texture tex = null, MaterialPropertyBlock block = null)
        {
            block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColor, c);
            if (tex != null) block.SetTexture(BaseMap, tex);
            r.SetPropertyBlock(block);
        }

        public static Color Rgb(uint rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);

        // ------------------------------------------------------------------ textures

        /// <summary>Soft radial glow (white, alpha falls off), for the bindu, lamp shade, candle and motes.</summary>
        public static Texture2D Glow => s_Glow ??= Radial(64, d => d < 0.25f ? Mathf.Lerp(1f, 0.65f, d / 0.25f) : Mathf.Lerp(0.65f, 0f, (d - 0.25f) / 0.75f));

        /// <summary>Solid soft-edged disc for the breath ring's "you" marker.</summary>
        public static Texture2D Disc => s_Disc ??= Radial(64, d => Mathf.Clamp01((1f - d) * 12f));

        /// <summary>Thin ring for the breath guide.</summary>
        public static Texture2D Ring => s_Ring ??= Radial(128, d => Mathf.Clamp01(1f - Mathf.Abs(d - 0.92f) * 22f));

        static Texture2D Radial(int n, System.Func<float, float> alpha)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "MirrorArt_Radial" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(d > 1f ? 0f : alpha(d)) * 255f));
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        /// <summary>Flower-of-life line pattern that fades in on the walls as thoughts dissolve (prototype overlay).</summary>
        public static Texture2D FlowerOfLife
        {
            get
            {
                if (s_Flower != null) return s_Flower;
                const int n = 256;
                const float r = 28f;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "MirrorArt_Flower" };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float best = 99f;
                    for (int j = -6; j <= 6; j++)
                    for (int i = -6; i <= 6; i++)
                    {
                        float cx = 128f + i * r + (j & 1) * r * 0.5f, cy = 128f + j * r * 0.866f;
                        float d = Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r);
                        if (d < best) best = d;
                    }
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(1.2f - best) * 230f));
                }
                t.SetPixels32(px);
                t.Apply(true, true);
                return s_Flower = t;
            }
        }

        /// <summary>Monolith face: bright base fading up, with bright edges (prototype gradTex).</summary>
        public static Texture2D Monolith
        {
            get
            {
                if (s_Monolith != null) return s_Monolith;
                const int w = 16, h = 128;
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "MirrorArt_Monolith" };
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = y / (h - 1f);
                    float a = v < 0.5f ? Mathf.Lerp(0.9f, 0.25f, v * 2f) : Mathf.Lerp(0.25f, 0f, (v - 0.5f) * 2f);
                    if (x == 0 || x == w - 1) a = Mathf.Max(a, 1f - v * 0.6f);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
                t.SetPixels32(px);
                t.Apply(false, true);
                return s_Monolith = t;
            }
        }

        /// <summary>Night city through the window. More stars with each visit, and an aurora from visit 4 (prototype drawWindow).</summary>
        public static Texture2D NightWindow(int visit)
        {
            const int w = 128, h = 96;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "MirrorArt_Window" };
            var px = new Color[w * h];
            var top = new Color(0.02f, 0.024f, 0.1f);
            var bottom = visit >= 4 ? new Color(0.11f, 0.16f, 0.29f) : new Color(0.07f, 0.08f, 0.19f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = Color.Lerp(bottom, top, y / (h - 1f));
                if (visit >= 4)
                {
                    float band = Mathf.Sin(x * 0.05f) * 10f + 58f;
                    float k = Mathf.Clamp01(1f - Mathf.Abs(y - band) / 9f) * 0.35f;
                    c = Color.Lerp(c, Color.Lerp(new Color(0.25f, 0.88f, 0.63f), new Color(0.54f, 0.42f, 1f), x / (float)w), k);
                }
                px[y * w + x] = c;
            }
            var rng = new System.Random(7);
            int stars = 25 + visit * 35;
            for (int i = 0; i < stars; i++)
            {
                int x = rng.Next(w), y = rng.Next(20, h);
                float b = (float)rng.NextDouble();
                px[y * w + x] = Color.Lerp(px[y * w + x], new Color(1f, 0.95f, 0.85f), 0.4f + b * 0.6f);
            }
            // Crescent moon.
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d1 = Mathf.Sqrt((x - 98f) * (x - 98f) + (y - 74f) * (y - 74f));
                float d2 = Mathf.Sqrt((x - 101.5f) * (x - 101.5f) + (y - 76f) * (y - 76f));
                if (d1 < 7f && d2 > 6f) px[y * w + x] = new Color(0.96f, 0.93f, 0.82f);
            }
            // Skyline with a few lit windows.
            for (int i = 0; i < 14; i++)
            {
                int bx = i * 10, bh = 14 + (i * 37 % 15);
                for (int y = 0; y < bh; y++)
                for (int x = bx; x < Mathf.Min(w, bx + 8); x++)
                    px[y * w + x] = new Color(0.04f, 0.04f, 0.09f);
                if (i % 2 == 0) px[(bh - 4) * w + bx + 3] = new Color(1f, 0.83f, 0.48f);
            }
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }

        // ------------------------------------------------------------------ meshes

        /// <summary>
        /// 1 x 1 quad facing local -Z, subdivided 8 x 8 so the desk lamp's per-vertex lighting (iGPU tier) still
        /// shades walls smoothly.
        /// </summary>
        public static Mesh Grid
        {
            get
            {
                if (s_Grid != null) return s_Grid;
                const int n = 8;
                var verts = new Vector3[(n + 1) * (n + 1)];
                var uvs = new Vector2[verts.Length];
                var normals = new Vector3[verts.Length];
                for (int y = 0; y <= n; y++)
                for (int x = 0; x <= n; x++)
                {
                    int i = y * (n + 1) + x;
                    verts[i] = new Vector3(x / (float)n - 0.5f, y / (float)n - 0.5f, 0f);
                    uvs[i] = new Vector2(x / (float)n, y / (float)n);
                    normals[i] = Vector3.back;
                }
                var tris = new int[n * n * 6];
                int k = 0;
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int a = y * (n + 1) + x, b = a + 1, c = a + n + 1, d = c + 1;
                    tris[k++] = a; tris[k++] = c; tris[k++] = b;
                    tris[k++] = b; tris[k++] = c; tris[k++] = d;
                }
                s_Grid = new Mesh { name = "MirrorArt_Grid", vertices = verts, uv = uvs, normals = normals, triangles = tris };
                s_Grid.RecalculateBounds();
                return s_Grid;
            }
        }

        /// <summary>A heavy, lumpy form: the built-in sphere with each vertex pushed in or out by a seeded hash (prototype lumpGeo).</summary>
        public static Mesh Lump(Mesh sphere, int seed)
        {
            var verts = sphere.vertices;
            var lookup = new System.Collections.Generic.Dictionary<Vector3Int, float>();
            var rng = new System.Random(seed * 9301 + 49297);
            for (int i = 0; i < verts.Length; i++)
            {
                var key = Vector3Int.RoundToInt(verts[i] * 1000f);
                if (!lookup.TryGetValue(key, out float f))
                {
                    f = 0.7f + (float)rng.NextDouble() * 0.65f;
                    lookup[key] = f;
                }
                verts[i] = new Vector3(verts[i].x * f, verts[i].y * f * 1.1f, verts[i].z * f);
            }
            var m = new Mesh { name = "Thought_" + seed, vertices = verts, uv = sphere.uv, triangles = sphere.triangles };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Line-topology mesh from point pairs. One-pixel lines: the cheapest way to draw the grid, rings and threads.</summary>
        public static Mesh Lines(System.Collections.Generic.List<Vector3> pairs, string name)
        {
            var idx = new int[pairs.Count];
            for (int i = 0; i < idx.Length; i++) idx[i] = i;
            var m = new Mesh { name = name };
            if (pairs.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(pairs);
            m.SetIndices(idx, MeshTopology.Lines, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Add a circle (as line pairs) around <paramref name="center"/> in the plane spanned by <paramref name="u"/> and <paramref name="v"/>.</summary>
        public static void Circle(System.Collections.Generic.List<Vector3> pairs, Vector3 center, Vector3 u, Vector3 v, float radius, int segments)
        {
            for (int k = 0; k < segments; k++)
            {
                float a = k / (float)segments * Mathf.PI * 2f, b = (k + 1) / (float)segments * Mathf.PI * 2f;
                pairs.Add(center + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius);
                pairs.Add(center + (u * Mathf.Cos(b) + v * Mathf.Sin(b)) * radius);
            }
        }
    }
}
