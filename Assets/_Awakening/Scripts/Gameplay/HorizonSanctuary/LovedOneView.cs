using Awakening.Core.Sanctuary;
using Awakening.Gameplay.Beings;
using UnityEngine;

namespace Awakening.Gameplay.HorizonSanctuary
{
    /// <summary>
    /// The departed loved one: a soft, warm, translucent figure with a light at the heart (spirits are androgynous, so
    /// the greybox is a plain rounded form). Walks where <see cref="SanctuarySession"/> asks, turns toward the player
    /// when waiting, sits beside them, and after the farewell rises slowly into the sky as light.
    /// One per-vertex point light on the iGPU tier; everything else is unlit.
    /// </summary>
    public sealed class LovedOneView : MonoBehaviour
    {
        static readonly Color BodyColor = new Color(1f, 0.9f, 0.78f, 0.55f);
        static readonly Color HeartColor = new Color(1f, 0.82f, 0.55f, 0.9f);

        Transform _visual;
        Renderer _body, _head, _heart, _halo;
        Light _light;
        Transform _player;
        Vector3 _riseTo;
        float _sit, _rise = -1f, _riseSeconds = 12f, _t;

        public Being Being { get; private set; }
        public bool Risen => _rise >= 1f;
        public GroundPoint Ground => new GroundPoint(transform.position.x, transform.position.z);

        public static LovedOneView Create(Transform parent, LovedOne who, Vector3 position, Material alpha, Material additive, Texture disc)
        {
            var root = new GameObject(who.Name);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.LookRotation(Vector3.forward); // facing the sea
            var view = root.AddComponent<LovedOneView>();
            view.Build(who, alpha, additive, disc);
            return view;
        }

        void Build(LovedOne who, Material alpha, Material additive, Texture disc)
        {
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            _visual.localPosition = Vector3.up;
            _body = SanctuaryArt.Primitive(PrimitiveType.Capsule, _visual, alpha, BodyColor, Vector3.zero, new Vector3(0.9f, 1f, 0.9f)).GetComponent<Renderer>();
            _head = SanctuaryArt.Primitive(PrimitiveType.Sphere, _visual, alpha, BodyColor, new Vector3(0f, 0.9f, 0.05f), Vector3.one * 0.32f).GetComponent<Renderer>();
            _heart = SanctuaryArt.GlowQuad(_visual, additive, disc, HeartColor, new Vector3(0f, 0.35f, 0f), 0.9f);
            _heart.gameObject.AddComponent<FaceCamera>();
            _halo = SanctuaryArt.GlowQuad(_visual, additive, disc, new Color(1f, 0.85f, 0.6f, 0.25f), new Vector3(0f, 0.2f, 0f), 3.2f);
            _halo.gameObject.AddComponent<FaceCamera>();

            var lightGo = new GameObject("WarmLight");
            lightGo.transform.SetParent(_visual, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            _light = lightGo.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.8f, 0.55f);
            _light.range = 7f;
            _light.intensity = 1.3f;
            _light.shadows = LightShadows.None;

            Being = gameObject.AddComponent<Being>();
            Being.Configure(who.Id, who.Name, who.InnerState, 0f);
            // While the player is clicked out, their form gathers into a warm spirit light (it rises with them too).
            BeingFactory.Spirit(transform, _visual, new Color(1f, 0.8f, 0.55f), who.Id.GetHashCode());
        }

        public void Bind(Transform player) => _player = player;

        /// <summary>Move and pose for this frame. <paramref name="dt"/> is world time (slows while the player is clicked out).</summary>
        public void Step(CompanionIntent intent, GroundPoint target, float speed, float dt)
        {
            _t += dt;
            if (intent == CompanionIntent.Rise)
            {
                StepRise(dt);
                return;
            }

            Vector3 pos = transform.position;
            var goal = new Vector3(target.X, 0f, target.Z);
            var flat = new Vector3(goal.x - pos.x, 0f, goal.z - pos.z);
            float dist = flat.magnitude;
            bool walking = speed > 0f && dist > 0.05f;
            if (walking)
            {
                Vector3 step = flat / dist * Mathf.Min(dist, speed * dt);
                pos += step;
            }
            pos.y = SanctuaryArt.HeightAt(pos.x, pos.z);
            transform.position = pos;

            // Face: the way they walk, otherwise the player (waiting, sitting, farewell), otherwise the sea.
            Vector3 face = Vector3.forward;
            if (walking) face = flat;
            else if (_player != null && intent != CompanionIntent.WaitByWater && intent != CompanionIntent.StandWithEcho)
                face = new Vector3(_player.position.x - pos.x, 0f, _player.position.z - pos.z);
            else if (intent == CompanionIntent.StandWithEcho) face = new Vector3(target.X - pos.x, 0f, target.Z - pos.z);
            if (face.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face.normalized), 1f - Mathf.Exp(-4f * dt));

            _sit = Mathf.MoveTowards(_sit, intent == CompanionIntent.Sit ? 1f : 0f, dt / 0.8f);
            float bob = walking ? Mathf.Sin(_t * 5f) * 0.03f : Mathf.Sin(_t * 0.9f) * 0.02f;
            _visual.localPosition = new Vector3(0f, Mathf.Lerp(1f, 0.6f, _sit) + bob, 0f);
            _light.intensity = 1.3f + Mathf.Sin(_t * 0.8f) * 0.1f;
        }

        /// <summary>After the farewell: brighten, then drift up toward <paramref name="skyPoint"/>, fading into a star.</summary>
        public void BeginRise(Vector3 skyPoint, float seconds)
        {
            if (_rise >= 0f) return;
            _rise = 0f;
            _riseTo = skyPoint;
            _riseSeconds = Mathf.Max(1f, seconds);
            Being.enabled = false; // no thread or label once they have gone into the light
        }

        void StepRise(float dt)
        {
            if (_rise < 0f || _rise >= 1f) return;
            _rise = Mathf.Min(1f, _rise + dt / _riseSeconds);
            float k = Mathf.SmoothStep(0f, 1f, _rise);
            // The form softens into the light over the first third, then the light rises.
            float form = 1f - Mathf.Clamp01(_rise * 3f);
            SanctuaryArt.Paint(_body, new Color(BodyColor.r, BodyColor.g, BodyColor.b, BodyColor.a * form));
            SanctuaryArt.Paint(_head, new Color(BodyColor.r, BodyColor.g, BodyColor.b, BodyColor.a * form));
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_rise - 0.25f) / 0.75f));
            Vector3 start = transform.position + Vector3.up;
            _visual.position = Vector3.Lerp(start, _riseTo, lift * lift);
            float glow = 1f + 1.5f * Mathf.Sin(k * Mathf.PI);
            _heart.transform.localScale = Vector3.one * 0.9f * glow;
            _light.intensity = 1.3f * (1f - lift);
            _halo.transform.localScale = Vector3.one * 3.2f * (1f - lift * 0.8f);
            if (_rise >= 1f) _visual.gameObject.SetActive(false);
        }
    }
}
