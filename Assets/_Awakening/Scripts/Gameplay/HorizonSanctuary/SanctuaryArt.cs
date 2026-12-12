using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Awakening.Gameplay.HorizonSanctuary
{
    /// <summary>
    /// Procedural art for the Horizon Sanctuary greybox: the shore's height field, the sky dome and its nebula texture,
    /// a star mesh, the sea gradient, the moon-path glitter, foam and soft glow textures.
    /// Everything is generated once on load (about 30 ms of CPU on a UHD 620 laptop, no GPU work),
    /// so the sky and sea cost a few unlit draw calls a frame and no shader time beyond a texture fetch.
    /// </summary>
    public static class SanctuaryArt
    {
        // ------------------------------------------------------------------ palette (sRGB)

        public static readonly Color Zenith = new Color(0.02f, 0.02f, 0.07f);
        public static readonly Color Horizon = new Color(0.17f, 0.12f, 0.27f);
        public static readonly Color Warm = new Color(1f, 0.78f, 0.5f);
        public static readonly Color Magenta = new Color(0.55f, 0.22f, 0.58f);
        public static readonly Color Teal = new Color(0.16f, 0.46f, 0.58f);
        public static readonly Color SeaNear = new Color(0.07f, 0.09f, 0.2f);
        public static readonly Color Sand = new Color(0.66f, 0.6f, 0.62f);
        public static readonly Color MemoryLight = new Color(1f, 0.86f, 0.62f);

        // ------------------------------------------------------------------ shore shape

        /// <summary>Water starts at z = 0 (north, +z). Sand rises gently inland, with low dunes past z = -14.</summary>
        public static float HeightAt(float x, float z)
        {
            float h = z > 0f ? -z * 0.15f : -z * 0.06f;
            float dune = Mathf.Clamp01((-z - 14f) / 10f);
            dune = dune * dune * (3f - 2f * dune);
            h += (Mathf.Sin(x * 0.13f) + Mathf.Sin(x * 0.071f + 1.3f)) * 0.6f * dune + dune * 1.2f;
            h += 0.05f * Mathf.Sin(x * 0.7f + z * 0.3f);
            return h;
        }

        public static Vector3 OnGround(float x, float z) => new Vector3(x, HeightAt(x, z), z);

        public static Mesh Beach(float x0, float x1, float z0, float z1, float step)
        {
            int nx = Mathf.CeilToInt((x1 - x0) / step) + 1, nz = Mathf.CeilToInt((z1 - z0) / step) + 1;
            var verts = new Vector3[nx * nz];
            for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                float x = x0 + i * step, z = z0 + j * step;
                verts[j * nx + i] = new Vector3(x, HeightAt(x, z), z);
            }
            var tris = new int[(nx - 1) * (nz - 1) * 6];
            int t = 0;
            for (int j = 0; j < nz - 1; j++)
            for (int i = 0; i < nx - 1; i++)
            {
                int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1;
                tris[t++] = a; tris[t++] = c; tris[t++] = d;
                tris[t++] = a; tris[t++] = d; tris[t++] = b;
            }
            var mesh = new Mesh { name = "Beach", indexFormat = verts.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A flat quad on the XZ plane, facing up, centred on the origin, with UVs 0..1 (u along x, v along z).</summary>
        public static Mesh FlatQuad(float width, float depth, string name)
        {
            float w = width * 0.5f, d = depth * 0.5f;
            var mesh = new Mesh { name = name };
            mesh.vertices = new[] { new Vector3(-w, 0f, -d), new Vector3(w, 0f, -d), new Vector3(-w, 0f, d), new Vector3(w, 0f, d) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.triangles = new[] { 0, 2, 3, 0, 3, 1 };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ sky

        /// <summary>Inward-facing UV sphere with equirectangular UVs (u = azimuth from +z toward +x, v = elevation).</summary>
        public static Mesh SkyDome(float radius, int cols = 48, int rows = 24)
        {
            var verts = new List<Vector3>((cols + 1) * (rows + 1));
            var uvs = new List<Vector2>(verts.Capacity);
            for (int j = 0; j <= rows; j++)
            {
                float v = j / (float)rows;
                float elev = Mathf.Lerp(-90f, 90f, v) * Mathf.Deg2Rad;
                for (int i = 0; i <= cols; i++)
                {
                    float u = i / (float)cols;
                    float az = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(elev) * Mathf.Sin(az), Mathf.Sin(elev), Mathf.Cos(elev) * Mathf.Cos(az)) * radius);
                    uvs.Add(new Vector2(u, v));
                }
            }
            var tris = new List<int>(cols * rows * 6);
            for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
            {
                int a = j * (cols + 1) + i, b = a + 1, c = a + cols + 1, d = c + 1;
                // Clockwise as seen from inside.
                tris.Add(a); tris.Add(c); tris.Add(d);
                tris.Add(a); tris.Add(d); tris.Add(b);
            }
            var mesh = new Mesh { name = "SkyDome" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Night sky over the sea: deep indigo zenith, violet horizon, a warm glow low over the water (the Bindu's light,
        /// far away), and a soft nebula band of magenta and teal. Equirectangular, generated once.
        /// </summary>
        public static Texture2D Nebula(int width = 512, int height = 256, int seed = 11)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, true) { name = "SanctuaryNebula", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[width * height];
            var rnd = new System.Random(seed);
            float ox = (float)rnd.NextDouble() * 100f, oy = (float)rnd.NextDouble() * 100f;
            for (int y = 0; y < height; y++)
            {
                float elev = ((y + 0.5f) / height) * 180f - 90f;
                for (int x = 0; x < width; x++)
                {
                    float az = (x + 0.5f) / width * Mathf.PI * 2f;
                    Color c;
                    if (elev < 0f)
                    {
                        c = Color.Lerp(Horizon, SeaNear, Mathf.SmoothStep(0f, 1f, -elev / 12f));
                    }
                    else
                    {
                        c = Color.Lerp(Horizon, Zenith, Mathf.SmoothStep(0f, 1f, elev / 50f));
                        // Wrapped coordinates so the azimuth seam is invisible.
                        float cx = Mathf.Cos(az) * 2.4f, cz = Mathf.Sin(az) * 2.4f;
                        float bandElev = 38f + 22f * Mathf.Sin(az + 0.6f);
                        float dist = (elev - bandElev) / 20f;
                        float band = Mathf.Exp(-dist * dist);
                        float n = Fbm(cx + ox + elev * 0.03f, cz + oy + elev * 0.05f, 4);
                        float hue = Fbm(cx * 0.6f + 40f, cz * 0.6f + elev * 0.02f, 2);
                        float cloud = Mathf.SmoothStep(0.38f, 0.82f, n) * band;
                        c += Color.Lerp(Magenta, Teal, Mathf.SmoothStep(0.35f, 0.65f, hue)) * cloud * 0.55f;
                        float dust = Mathf.SmoothStep(0.55f, 0.75f, Fbm(cx * 1.7f + 9f, cz * 1.7f + elev * 0.08f, 3)) * band;
                        c *= 1f - dust * 0.35f;
                    }
                    // Warm glow low over the sea (+z, azimuth 0).
                    float facing = Mathf.Pow((Mathf.Cos(az) + 1f) * 0.5f, 8f);
                    float low = Mathf.Exp(-Mathf.Abs(elev) / (elev >= 0f ? 9f : 3f));
                    c += Warm * facing * low * 0.55f;
                    c.a = 1f;
                    px[y * width + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        static float Fbm(float x, float y, int octaves)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x, y) * amp;
                norm += amp;
                x = x * 2.03f + 17.1f;
                y = y * 2.03f + 9.7f;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        /// <summary>One mesh of camera-facing-ish star quads on the inside of a sphere: one draw call for the whole sky.</summary>
        public static Mesh Stars(int count, float radius, int seed = 5)
        {
            var rnd = new System.Random(seed);
            var verts = new Vector3[count * 4];
            var uvs = new Vector2[count * 4];
            var cols = new Color32[count * 4];
            var tris = new int[count * 6];
            for (int s = 0; s < count; s++)
            {
                float az = (float)rnd.NextDouble() * Mathf.PI * 2f;
                // Bias toward the horizon less than uniform, more stars overhead.
                float elev = Mathf.Lerp(4f, 88f, Mathf.Sqrt((float)rnd.NextDouble())) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(elev) * Mathf.Sin(az), Mathf.Sin(elev), Mathf.Cos(elev) * Mathf.Cos(az));
                Vector3 centre = dir * radius;
                var right = Vector3.Cross(Vector3.up, dir).normalized;
                if (right.sqrMagnitude < 0.01f) right = Vector3.right;
                var up = Vector3.Cross(dir, right);
                float size = Mathf.Lerp(0.35f, 1.1f, Mathf.Pow((float)rnd.NextDouble(), 3f));
                right *= size;
                up *= size;
                int v = s * 4;
                verts[v] = centre - right - up;
                verts[v + 1] = centre + right - up;
                verts[v + 2] = centre - right + up;
                verts[v + 3] = centre + right + up;
                uvs[v] = new Vector2(0f, 0f); uvs[v + 1] = new Vector2(1f, 0f); uvs[v + 2] = new Vector2(0f, 1f); uvs[v + 3] = new Vector2(1f, 1f);
                double k = rnd.NextDouble();
                Color c = k < 0.15 ? new Color(1f, 0.85f, 0.65f) : k < 0.35 ? new Color(0.75f, 0.85f, 1f) : Color.white;
                c.a = Mathf.Lerp(0.35f, 1f, (float)rnd.NextDouble());
                cols[v] = cols[v + 1] = cols[v + 2] = cols[v + 3] = c;
                int t = s * 6;
                // Seen from the centre: clockwise.
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 3;
                tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 1;
            }
            var mesh = new Mesh { name = "Stars" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors32 = cols;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * radius * 2f);
            return mesh;
        }

        // ------------------------------------------------------------------ sea and glows

        /// <summary>Sea gradient: v = 0 at the shore, v = 1 at the horizon, with the warm glow reflected near the centre.</summary>
        public static Texture2D SeaGradient(int width = 64, int height = 128)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "SanctuarySea", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = y / (height - 1f);
                Color row = Color.Lerp(SeaNear, Horizon, Mathf.Pow(v, 2.2f));
                for (int x = 0; x < width; x++)
                {
                    float u = x / (width - 1f) - 0.5f;
                    float warm = Mathf.Exp(-u * u * 60f) * Mathf.Pow(v, 4f) * 0.35f;
                    Color c = row + Warm * warm;
                    c.a = 1f;
                    px[y * width + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>Glitter for the light path on the water: a soft vertical streak broken into sparkles. Tiles along v.</summary>
        public static Texture2D Glitter(int width = 64, int height = 256, int seed = 3)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, true) { name = "SanctuaryGlitter", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (width - 1f) - 0.5f;
                float streak = Mathf.Exp(-u * u * 18f);
                // Periodic in v so the texture tiles while scrolling.
                float a = y / (float)height * Mathf.PI * 2f;
                float n = Mathf.PerlinNoise(Mathf.Cos(a) * 6f + x * 0.35f + seed, Mathf.Sin(a) * 6f + seed);
                float sparkle = Mathf.SmoothStep(0.55f, 0.85f, n);
                byte g = (byte)(255f * Mathf.Clamp01(streak * sparkle));
                px[y * width + x] = new Color32(255, 230, 190, g);
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Foam line: a soft band along u with a broken, noisy edge.</summary>
        public static Texture2D Foam(int width = 256, int height = 16)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, true) { name = "SanctuaryFoam", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float v = y / (height - 1f) * 2f - 1f;
                float a = x / (float)width * Mathf.PI * 2f;
                float n = Mathf.PerlinNoise(Mathf.Cos(a) * 4f + 3f, Mathf.Sin(a) * 4f + y * 0.15f);
                float band = Mathf.Clamp01(1f - v * v) * Mathf.SmoothStep(0.3f, 0.7f, n);
                px[y * width + x] = new Color32(235, 240, 255, (byte)(255f * band));
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Radial soft disc for glows, stars, motes and ground marks (additive).</summary>
        public static Texture2D SoftDisc(int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "SanctuarySoftDisc", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(255f * a));
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        // ------------------------------------------------------------------ materials

        static Material s_Opaque, s_Alpha, s_Additive, s_Unlit;

        public static Material OrLit(Material m) => m != null ? m : s_Opaque ??= Make("Universal Render Pipeline/Simple Lit", 0);
        public static Material OrAlpha(Material m) => m != null ? m : s_Alpha ??= Make("Universal Render Pipeline/Unlit", 1);
        public static Material OrAdditive(Material m) => m != null ? m : s_Additive ??= Make("Universal Render Pipeline/Particles/Unlit", 2);
        public static Material OrUnlit(Material m) => m != null ? m : s_Unlit ??= Make("Universal Render Pipeline/Unlit", 0);

        /// <summary>Transparent setup for URP Unlit / Particles Unlit (blend 1 = alpha, 2 = additive).</summary>
        public static void ConfigureTransparent(Material mat, bool additive)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_BaseColor", Color.white);
        }

        static Material Make(string shaderName, int blend)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[Awakening] Shader '{shaderName}' not found. Run Awakening > Set Up Horizon Sanctuary so materials exist and ship in builds.");
                shader = Shader.Find("Sprites/Default");
            }
            var mat = new Material(shader) { name = "Fallback_" + shaderName };
            if (blend > 0) ConfigureTransparent(mat, blend == 2);
            return mat;
        }

        // ------------------------------------------------------------------ helpers

        static MaterialPropertyBlock s_Block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        /// <summary>Tint (and optionally texture) one renderer through a property block, so one shared material serves many objects.</summary>
        public static void Paint(Renderer r, Color color, Texture texture = null)
        {
            s_Block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(s_Block);
            s_Block.SetColor(BaseColor, color);
            if (texture != null) s_Block.SetTexture(BaseMap, texture);
            r.SetPropertyBlock(s_Block);
        }

        public static GameObject Primitive(PrimitiveType type, Transform parent, Material mat, Color color, Vector3 localPos, Vector3 scale, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Paint(r, color);
            return go;
        }

        /// <summary>An unlit quad (Unity's Quad primitive, facing -z) for glows and billboards.</summary>
        public static Renderer GlowQuad(Transform parent, Material additive, Texture disc, Color color, Vector3 localPos, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "Glow";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = additive;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            Paint(r, color, disc);
            return r;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Opaque = s_Alpha = s_Additive = s_Unlit = null;
            s_Block = null;
        }
    }
}
