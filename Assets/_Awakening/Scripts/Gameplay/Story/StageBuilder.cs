using System.Collections.Generic;
using Awakening.Core.Story;
using Awakening.Gameplay.HorizonSanctuary;
using UnityEngine;

namespace Awakening.Gameplay.Story
{
    /// <summary>
    /// Greybox sets for Lives 3 to 7, built from primitives at runtime so the Stage scene stays empty and merge-friendly.
    /// iGPU budget per set: one directional light (hard shadows), at most one small point light without shadows,
    /// flat or trilight ambient, linear fog, a few hundred primitives and additive quads. No realtime GI, no post effects.
    /// </summary>
    public static class StageBuilder
    {
        public sealed class Result
        {
            /// <summary>Where awareness may roam while clicked out.</summary>
            public Bounds Area;
            /// <summary>Camera clear colour (the sky).</summary>
            public Color Sky;
            /// <summary>The set's own fog: the director hands it to an AtmosphereProfile, or the Resonance feedback
            /// repaints every scene in the Marketplace's daylight beige (Mike's white-out in Lena's survey, Dec 13).</summary>
            public Color FogColor;
            public float FogEnd;
            /// <summary>Small lights that drift (Echo Square's voices, motes); the director bobs them.</summary>
            public readonly List<Transform> Drifters = new List<Transform>();
        }

        static Material s_lit, s_add;
        static Result s_result;
        static Texture s_disc;

        public static Result Build(StageSet set, Transform root, Material lit, Material additive)
        {
            s_lit = SanctuaryArt.OrLit(lit);
            s_add = SanctuaryArt.OrAdditive(additive);
            s_disc ??= SanctuaryArt.SoftDisc();
            var r = new Result();
            s_result = r;
            switch (set)
            {
                case StageSet.ObservatoryDome: Observatory(root, r); break;
                case StageSet.CouncilChamber: Council(root, r); break;
                case StageSet.CareRoom: CareRoom(root, r); break;
                case StageSet.EchoSquare: EchoSquare(root, r); break;
                case StageSet.BanyanMarket: BanyanMarket(root, r); break;
                case StageSet.GardenDawn: Garden(root, r); break;
            }
            return r;
        }

        // ------------------------------------------------------------------ sets

        static void Observatory(Transform root, Result r)
        {
            Light(new Color(0.55f, 0.62f, 0.9f), 0.35f, new Vector3(40f, -30f, 0f));
            Ambient(new Color(0.16f, 0.18f, 0.3f));
            Fog(new Color(0.03f, 0.04f, 0.09f), 130f, 240f);
            r.Sky = new Color(0.02f, 0.03f, 0.08f);
            r.Area = new Bounds(new Vector3(0f, 6f, 6f), new Vector3(40f, 14f, 40f));

            Solid(PrimitiveType.Cylinder, root, new Color(0.32f, 0.33f, 0.38f), new Vector3(0f, -0.05f, 0f), new Vector3(24f, 0.05f, 24f));
            for (int i = 0; i < 28; i++)
            {
                float a = i / 28f * Mathf.PI * 2f;
                // The terrace side (towards the market, +z and the terrace marker at 7,7) stays open: a rail, no wall.
                float deg = a * Mathf.Rad2Deg;
                if (deg > 20f && deg < 120f)
                {
                    var rail = Solid(PrimitiveType.Cube, root, new Color(0.55f, 0.57f, 0.62f), new Vector3(Mathf.Cos(a) * 12f, 0.95f, Mathf.Sin(a) * 12f), new Vector3(2.8f, 0.08f, 0.08f));
                    rail.transform.rotation = Quaternion.Euler(0f, -deg + 90f, 0f);
                    // Invisible fence so nobody walks off the hill; it sits below the eye line and hides nothing.
                    var fence = new GameObject("TerraceFence").AddComponent<BoxCollider>();
                    fence.transform.SetParent(root, false);
                    fence.transform.SetPositionAndRotation(new Vector3(Mathf.Cos(a) * 12f, 1f, Mathf.Sin(a) * 12f), Quaternion.Euler(0f, -deg + 90f, 0f));
                    fence.size = new Vector3(2.8f, 2f, 0.3f);
                    Solid(PrimitiveType.Cube, root, new Color(0.5f, 0.52f, 0.58f), new Vector3(Mathf.Cos(a) * 12f, 0.5f, Mathf.Sin(a) * 12f), new Vector3(0.08f, 1f, 0.08f));
                    continue;
                }
                var wall = Solid(PrimitiveType.Cube, root, new Color(0.4f, 0.42f, 0.48f), new Vector3(Mathf.Cos(a) * 12f, 0.6f, Mathf.Sin(a) * 12f), new Vector3(2.8f, 1.2f, 0.3f));
                wall.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
                if (i % 4 == 0)
                    Solid(PrimitiveType.Cube, root, new Color(0.5f, 0.52f, 0.58f), new Vector3(Mathf.Cos(a) * 12.2f, 4f, Mathf.Sin(a) * 12.2f), new Vector3(0.4f, 8f, 0.4f));
            }
            // Telescope on its mount, aimed at the open slit.
            Solid(PrimitiveType.Cylinder, root, new Color(0.25f, 0.26f, 0.3f), new Vector3(0f, 0.8f, 7f), new Vector3(1.8f, 0.8f, 1.8f));
            var tube = Solid(PrimitiveType.Cylinder, root, new Color(0.82f, 0.84f, 0.88f), new Vector3(0f, 3.2f, 7.6f), new Vector3(1.1f, 2.6f, 1.1f));
            tube.transform.rotation = Quaternion.Euler(40f, 0f, 0f);
            // The survey console with its screen.
            Solid(PrimitiveType.Cube, root, new Color(0.2f, 0.21f, 0.25f), new Vector3(0f, 0.5f, 4.4f), new Vector3(2.4f, 1f, 0.8f));
            Glow(root, new Color(0.35f, 0.6f, 1f, 0.7f), new Vector3(0f, 1.35f, 4.5f), 1.2f, face: false);

            Stars(root, r, 160, 80f, 7);
            // The Lantern Market far below the hill, out past the open terrace. Far and big enough to clear the terrace
            // edge from the embodied camera (Mike, Dec 13: from the body the market was hidden under the floor).
            var rng = new System.Random(3);
            Glow(root, new Color(1f, 0.6f, 0.3f, 0.22f), new Vector3(30f, -7.5f, 85f), 90f, face: false)
                .transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // the town's warm haze on the valley floor
            for (int lane = 0; lane < 7; lane++)
            {
                // Lanes of stalls fanning out across the valley, lanterns strung along each.
                float dist = 55f + lane * 9f;
                int stalls = 14 + lane * 2;
                for (int i = 0; i < stalls; i++)
                {
                    float a = Mathf.Lerp(25f, 115f, (i + (float)rng.NextDouble() * 0.6f) / stalls) * Mathf.Deg2Rad;
                    float d = dist + (float)rng.NextDouble() * 4f;
                    var p = new Vector3(Mathf.Cos(a) * d, -7f + (float)rng.NextDouble() * 1.5f, Mathf.Sin(a) * d);
                    float warm = (float)rng.NextDouble();
                    Glow(root, new Color(1f, 0.62f + 0.2f * warm, 0.3f + 0.2f * warm, 0.85f), p, 2.2f + (float)rng.NextDouble() * 2.2f);
                }
            }
        }

        static void Council(Transform root, Result r)
        {
            Light(new Color(1f, 0.93f, 0.82f), 0.7f, new Vector3(65f, 20f, 0f));
            Ambient(new Color(0.46f, 0.42f, 0.4f));
            Fog(new Color(0.22f, 0.19f, 0.17f), 25f, 60f);
            r.Sky = new Color(0.16f, 0.13f, 0.12f);
            r.Area = new Bounds(new Vector3(0f, 3f, 0f), new Vector3(22f, 7f, 22f));

            Solid(PrimitiveType.Cylinder, root, new Color(0.5f, 0.4f, 0.33f), new Vector3(0f, -0.05f, 0f), new Vector3(22f, 0.05f, 22f));
            for (int i = 0; i < 32; i++)
            {
                float a = i / 32f * Mathf.PI * 2f;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 270f)) < 10f) continue; // the door
                var wall = Solid(PrimitiveType.Cube, root, new Color(0.72f, 0.64f, 0.54f), new Vector3(Mathf.Cos(a) * 10.5f, 2.5f, Mathf.Sin(a) * 10.5f), new Vector3(2.2f, 5f, 0.4f));
                wall.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
            }
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 270f)) < 40f) continue;
                var bench = Solid(PrimitiveType.Cube, root, new Color(0.42f, 0.3f, 0.22f), new Vector3(Mathf.Cos(a) * 7f, 0.25f, Mathf.Sin(a) * 7f), new Vector3(2.4f, 0.5f, 0.7f));
                bench.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
            }
            Solid(PrimitiveType.Cube, root, new Color(0.38f, 0.26f, 0.2f), new Vector3(0f, 0.6f, 8.2f), new Vector3(5f, 1.2f, 1.2f));
            Glow(root, new Color(1f, 0.95f, 0.8f, 0.45f), new Vector3(0f, 6.5f, 0f), 6f);
        }

        static void CareRoom(Transform root, Result r)
        {
            Light(new Color(0.6f, 0.68f, 1f), 0.3f, new Vector3(35f, -80f, 0f));
            Ambient(new Color(0.34f, 0.31f, 0.33f));
            Fog(new Color(0.08f, 0.07f, 0.09f), 20f, 40f);
            r.Sky = new Color(0.05f, 0.05f, 0.08f);
            r.Area = new Bounds(new Vector3(0f, 1.6f, 0f), new Vector3(11.6f, 3f, 11.6f));

            Solid(PrimitiveType.Cube, root, new Color(0.45f, 0.36f, 0.28f), new Vector3(0f, -0.1f, 0f), new Vector3(12f, 0.2f, 12f));
            var wall = new Color(0.78f, 0.74f, 0.66f);
            Solid(PrimitiveType.Cube, root, wall, new Vector3(0f, 1.6f, 6.1f), new Vector3(12.4f, 3.2f, 0.2f));
            Solid(PrimitiveType.Cube, root, wall, new Vector3(0f, 1.6f, -6.1f), new Vector3(12.4f, 3.2f, 0.2f));
            Solid(PrimitiveType.Cube, root, wall, new Vector3(-6.1f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 12.4f));
            Solid(PrimitiveType.Cube, root, wall, new Vector3(6.1f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 12.4f));
            // Bed, bedside table, chair, a shelf of physics books.
            Solid(PrimitiveType.Cube, root, new Color(0.9f, 0.9f, 0.92f), new Vector3(4.3f, 0.35f, 3.4f), new Vector3(1.6f, 0.7f, 2.4f));
            Solid(PrimitiveType.Cube, root, new Color(0.45f, 0.32f, 0.24f), new Vector3(2.9f, 0.35f, 4.8f), new Vector3(0.6f, 0.7f, 0.6f));
            Solid(PrimitiveType.Cube, root, new Color(0.4f, 0.3f, 0.24f), new Vector3(0.8f, 0.25f, 2f), new Vector3(0.7f, 0.5f, 0.7f));
            Solid(PrimitiveType.Cube, root, new Color(0.35f, 0.25f, 0.2f), new Vector3(-5.6f, 1.2f, 2f), new Vector3(0.6f, 2.4f, 2.6f));
            // The window: night sky with a few stars, on the right wall.
            Glow(root, new Color(0.25f, 0.35f, 0.7f, 0.6f), new Vector3(5.95f, 1.8f, 0f), 2.2f, face: false).transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var lamp = new GameObject("Lamp").AddComponent<UnityEngine.Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.76f, 0.5f);
            lamp.range = 8f;
            lamp.intensity = 1.6f;
            lamp.shadows = LightShadows.None;
            lamp.transform.SetParent(root, false);
            lamp.transform.localPosition = new Vector3(2.9f, 1.4f, 4.8f);
        }

        static void EchoSquare(Transform root, Result r)
        {
            Light(new Color(0.9f, 0.92f, 1f), 0.8f, new Vector3(55f, -40f, 0f));
            Ambient(new Color(0.42f, 0.42f, 0.46f));
            Fog(new Color(0.5f, 0.5f, 0.55f), 25f, 70f);
            r.Sky = new Color(0.5f, 0.52f, 0.58f);
            r.Area = new Bounds(new Vector3(0f, 6f, 0f), new Vector3(40f, 14f, 40f));

            Solid(PrimitiveType.Cube, root, new Color(0.55f, 0.55f, 0.58f), new Vector3(0f, -0.1f, 0f), new Vector3(44f, 0.2f, 44f));
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f, h = 6f + (i * 5) % 7;
                var b = Solid(PrimitiveType.Cube, root, new Color(0.62f, 0.62f, 0.68f), new Vector3(Mathf.Cos(a) * 22f, h / 2f, Mathf.Sin(a) * 22f), new Vector3(8f, h, 5f));
                b.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
                // Screens on the buildings, the feed made visible.
                Glow(root, new Color(0.7f, 0.8f, 1f, 0.35f), new Vector3(Mathf.Cos(a) * 19.4f, h * 0.6f, Mathf.Sin(a) * 19.4f), 2.4f);
            }
            // The broadcast booth with its red on-air light.
            Solid(PrimitiveType.Cube, root, new Color(0.3f, 0.3f, 0.35f), new Vector3(0f, 1.3f, 10.8f), new Vector3(3f, 2.6f, 1.6f));
            Glow(root, new Color(1f, 0.15f, 0.1f, 0.9f), new Vector3(0f, 2.9f, 10f), 0.8f);
            // Floating voices: the city's chatter, drifting.
            var rng = new System.Random(9);
            for (int i = 0; i < 46; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 4f + (float)rng.NextDouble() * 12f;
                var tint = i % 3 == 0 ? new Color(1f, 0.35f, 0.25f, 0.5f) : i % 3 == 1 ? new Color(1f, 0.7f, 0.3f, 0.45f) : new Color(0.8f, 0.85f, 1f, 0.4f);
                r.Drifters.Add(Glow(root, tint, new Vector3(Mathf.Cos(a) * d, 2.4f + (float)rng.NextDouble() * 4f, Mathf.Sin(a) * d), 0.35f + (float)rng.NextDouble() * 0.4f).transform);
            }
        }

        static void BanyanMarket(Transform root, Result r)
        {
            Light(new Color(1f, 0.93f, 0.8f), 1.05f, new Vector3(55f, -30f, 0f));
            Ambient(new Color(0.55f, 0.55f, 0.48f));
            Fog(new Color(0.78f, 0.8f, 0.7f), 35f, 90f);
            r.Sky = new Color(0.62f, 0.75f, 0.85f);
            r.Area = new Bounds(new Vector3(0f, 8f, 0f), new Vector3(46f, 18f, 46f));

            Solid(PrimitiveType.Cube, root, new Color(0.66f, 0.6f, 0.48f), new Vector3(0f, -0.1f, 0f), new Vector3(60f, 0.2f, 60f));
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.3f;
                var g = new GameObject("Stall").transform;
                g.SetParent(root, false);
                g.position = new Vector3(Mathf.Cos(a) * 12f, 0f, Mathf.Sin(a) * 12f);
                g.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg - 90f, 0f);
                Solid(PrimitiveType.Cube, g, new Color(0.48f, 0.35f, 0.23f), new Vector3(0f, 0.5f, 0f), new Vector3(3f, 1f, 1.2f));
                Solid(PrimitiveType.Cube, g, new Color(0.8f, 0.45f, 0.3f), new Vector3(0f, 2.5f, 0f), new Vector3(3.4f, 0.1f, 1.8f));
                Glow(g, new Color(1f, 0.75f, 0.4f, 0.6f), new Vector3(0f, 2.2f, -0.9f), 0.6f);
            }
        }

        static void Garden(Transform root, Result r)
        {
            Light(new Color(1f, 0.72f, 0.5f), 0.9f, new Vector3(14f, -60f, 0f));
            Ambient(new Color(0.55f, 0.45f, 0.48f));
            Fog(new Color(0.95f, 0.75f, 0.68f), 20f, 70f);
            r.Sky = new Color(0.98f, 0.78f, 0.7f);
            r.Area = new Bounds(new Vector3(0f, 5f, 2f), new Vector3(34f, 12f, 34f));

            Solid(PrimitiveType.Cube, root, new Color(0.45f, 0.5f, 0.32f), new Vector3(0f, -0.1f, 0f), new Vector3(40f, 0.2f, 40f));
            for (int i = 0; i < 6; i++)
            {
                Solid(PrimitiveType.Cube, root, new Color(0.38f, 0.26f, 0.18f), new Vector3(4.5f, 0.15f, -3f + i * 1.3f), new Vector3(4f, 0.3f, 0.8f));
                for (int k = 0; k < 5; k++)
                    Solid(PrimitiveType.Sphere, root, new Color(0.35f, 0.62f, 0.3f), new Vector3(2.9f + k * 0.8f, 0.45f, -3f + i * 1.3f), new Vector3(0.45f, 0.35f, 0.45f), collider: false);
            }
            // The bench by the lemon tree.
            Solid(PrimitiveType.Cube, root, new Color(0.5f, 0.36f, 0.24f), new Vector3(-1.5f, 0.25f, 7f), new Vector3(2f, 0.5f, 0.6f));
            Solid(PrimitiveType.Cylinder, root, new Color(0.4f, 0.3f, 0.2f), new Vector3(-3.6f, 0.9f, 7.4f), new Vector3(0.25f, 0.9f, 0.25f));
            Solid(PrimitiveType.Sphere, root, new Color(0.42f, 0.6f, 0.28f), new Vector3(-3.6f, 2.2f, 7.4f), new Vector3(1.8f, 1.6f, 1.8f), collider: false);
            for (int i = 0; i < 6; i++)
                Solid(PrimitiveType.Sphere, root, new Color(0.98f, 0.86f, 0.25f), new Vector3(-3.6f + Mathf.Cos(i) * 0.8f, 2f + Mathf.Sin(i * 2f) * 0.5f, 7.4f + Mathf.Sin(i) * 0.8f), Vector3.one * 0.18f, collider: false);
            // The banyan, younger here, shading the garden from the north.
            Tree(root, new Vector3(-6f, 0f, 14f), 0.8f);
            for (int i = 0; i < 30; i++)
                r.Drifters.Add(Glow(root, new Color(1f, 0.9f, 0.7f, 0.25f), new Vector3(Random.Range(-14f, 14f), Random.Range(0.6f, 5f), Random.Range(-8f, 16f)), 0.2f).transform);
        }

        /// <summary>The banyan: trunk, aerial roots, a wide canopy. Returns its root (the player's body in Life 6).</summary>
        public static Transform Tree(Transform parent, Vector3 position, float scale)
        {
            var t = new GameObject("Banyan").transform;
            t.SetParent(parent, false);
            t.position = position;
            t.localScale = Vector3.one * scale;
            var bark = new Color(0.42f, 0.33f, 0.25f);
            Solid(PrimitiveType.Cylinder, t, bark, new Vector3(0f, 3f, 0f), new Vector3(2.2f, 3f, 2.2f), collider: false);
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f, d = 3f + (i % 3) * 1.4f;
                Solid(PrimitiveType.Cylinder, t, bark * 1.1f, new Vector3(Mathf.Cos(a) * d, 2.6f, Mathf.Sin(a) * d), new Vector3(0.22f, 2.6f, 0.22f), collider: false);
            }
            var leaf = new Color(0.27f, 0.48f, 0.25f);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f, d = i == 0 ? 0f : 4f;
                Solid(PrimitiveType.Sphere, t, leaf * (0.9f + (i % 3) * 0.08f), new Vector3(Mathf.Cos(a) * d, 6.8f + (i % 2) * 0.6f, Mathf.Sin(a) * d), new Vector3(6f, 3f, 6f), collider: false);
            }
            return t;
        }

        // ------------------------------------------------------------------ helpers

        static void Light(Color c, float intensity, Vector3 euler)
        {
            var sun = Object.FindFirstObjectByType<UnityEngine.Light>();
            if (sun == null || sun.type != LightType.Directional) sun = new GameObject("Sun").AddComponent<UnityEngine.Light>();
            sun.type = LightType.Directional;
            sun.color = c;
            sun.intensity = intensity;
            sun.shadows = LightShadows.Hard;
            sun.transform.rotation = Quaternion.Euler(euler);
        }

        static void Ambient(Color c)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = c;
        }

        static void Fog(Color c, float start, float end)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = c;
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = end;
            if (s_result != null)
            {
                s_result.FogColor = c;
                s_result.FogEnd = end;
            }
        }

        static GameObject Solid(PrimitiveType type, Transform parent, Color color, Vector3 pos, Vector3 scale, bool collider = true)
        {
            var go = SanctuaryArt.Primitive(type, parent, s_lit, color, pos, scale, keepCollider: collider);
            if (collider && type == PrimitiveType.Cylinder)
            {
                // A cylinder's CapsuleCollider on a wide flat disc becomes a 12 m sphere, and a player standing inside
                // it falls straight through (Lena's survey, Dec 13). Use the cylinder's own mesh instead.
                UnityEngine.Object.DestroyImmediate(go.GetComponent<CapsuleCollider>());
                go.AddComponent<MeshCollider>();
            }
            var rend = go.GetComponent<Renderer>();
            rend.shadowCastingMode = scale.y > 0.3f ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static Renderer Glow(Transform parent, Color color, Vector3 pos, float size, bool face = true)
        {
            s_disc ??= SanctuaryArt.SoftDisc();
            var r = SanctuaryArt.GlowQuad(parent, s_add != null ? s_add : SanctuaryArt.OrAdditive(null), s_disc, color, pos, size);
            if (face) r.gameObject.AddComponent<FaceCamera>();
            return r;
        }

        static void Stars(Transform root, Result r, int count, float radius, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, e = 0.15f + (float)rng.NextDouble() * 1.3f;
                var p = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)) * radius;
                Glow(root, new Color(0.85f, 0.9f, 1f, 0.5f + (float)rng.NextDouble() * 0.4f), p, 0.5f + (float)rng.NextDouble() * 0.9f);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_lit = s_add = null;
            s_disc = null;
            s_result = null;
        }
    }
}
