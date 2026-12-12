using Awakening.Core.Mirror;
using UnityEngine;

namespace Awakening.Gameplay.MirrorChamber
{
    /// <summary>
    /// The look of one thought (prototype updateThoughts): a dark lumpy form orbiting the avatar on a tether
    /// to the chest. Heavier forms sag lower and pulse. Met forms slow, warm toward the visit's hue and swell
    /// gently with the breath. Dissolving forms rise and shrink into light.
    /// While clicked out a root thread runs down through the floor to a small glowing echo: where it began.
    /// </summary>
    public sealed class ThoughtView
    {
        static readonly Color Heavy = new Color(0.1f, 0.086f, 0.133f);
        static readonly Color HeavyEmission = new Color(0.14f, 0.03f, 0.11f);
        static readonly Color TetherHeavy = new Color(0.42f, 0.23f, 0.48f);
        static readonly Color RootUnseen = new Color(0.69f, 0.29f, 0.35f);
        static readonly Color EchoUnseen = new Color(1f, 0.48f, 0.42f);
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public readonly ThoughtInstance Thought;
        public readonly Transform Form;
        public readonly Transform Echo;
        readonly Material _formMat;
        readonly LineRenderer _tether, _root;
        readonly Renderer _echoGlow, _echoCore;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly float _radius, _height, _dir, _seed;
        float _angle;

        public ThoughtView(ThoughtInstance thought, Transform parent, Mesh lump, Material opaque, Material additive,
            int count, Vector3 roomCenter)
        {
            Thought = thought;
            int i = thought.Index;
            _angle = i / (float)count * Mathf.PI * 2f + 0.6f;
            _radius = 0.85f + (i % 2) * 0.2f;
            _height = 1.35f + (i % 3) * 0.22f;
            _dir = i % 2 == 1 ? 1f : -1f;
            _seed = i * 1.7f;

            var go = new GameObject("Thought_" + thought.Thought.Id);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = lump;
            var mr = go.AddComponent<MeshRenderer>();
            _formMat = new Material(MirrorArt.OrOpaque(opaque)) { name = "Thought_" + thought.Thought.Id };
            _formMat.EnableKeyword("_EMISSION");
            mr.sharedMaterial = _formMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Form = go.transform;
            Form.position = roomCenter + new Vector3(Mathf.Cos(_angle), 1.5f, Mathf.Sin(_angle));

            _tether = Line(parent, "Tether", additive, 0.012f);
            _root = Line(parent, "Root", additive, 0.018f);

            var echo = new GameObject("Echo");
            echo.transform.SetParent(parent, false);
            echo.transform.position = roomCenter + new Vector3(Mathf.Cos(_angle) * 2.4f, -1.3f, -0.8f + Mathf.Sin(_angle) * 1.9f);
            Echo = echo.transform;
            _echoCore = Quad(Echo, additive, 0.32f);
            _echoGlow = Quad(Echo, additive, 0.9f);
        }

        static LineRenderer Line(Transform parent, string name, Material additive, float width)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.transform.SetParent(parent, false);
            lr.sharedMaterial = MirrorArt.OrAdditive(additive);
            lr.positionCount = 2;
            lr.widthMultiplier = width;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        Renderer Quad(Transform parent, Material additive, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localScale = Vector3.one * size;
            q.AddComponent<Billboard>();
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = MirrorArt.OrAdditive(additive);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MirrorArt.Tint(r, Color.clear, MirrorArt.Glow, _block);
            return r;
        }

        /// <summary>
        /// <paramref name="body"/> is the avatar's root; <paramref name="chest"/> the tether anchor.
        /// <paramref name="dt"/> real seconds, <paramref name="worldDt"/> slowed world seconds (orbit and spin slow when clicked out).
        /// </summary>
        public void Update(Vector3 body, Vector3 chest, float astral, Color hue, float time, float dt, float worldDt,
            bool focused, float breathFill, Vector3 awayCorner)
        {
            var th = Thought;
            bool gone = th.State == ThoughtState.Gone;
            Form.gameObject.SetActive(!gone);
            _tether.enabled = !gone;
            _root.enabled = !gone && astral > 0.01f;

            Vector3 target;
            switch (th.State)
            {
                case ThoughtState.Away:
                    target = awayCorner;
                    break;
                case ThoughtState.Dissolving:
                    target = Form.position + Vector3.up * dt * 0.6f;
                    break;
                default:
                    _angle += worldDt * (th.State == ThoughtState.Met ? 0.22f : 0.45f) * _dir;
                    float sag = th.State == ThoughtState.Heavy ? (th.Mass - 1f) * 0.35f + 0.1f : 0f;
                    float scaleY = Mathf.Lerp(1f, 0.55f, astral);
                    target = body + new Vector3(Mathf.Cos(_angle) * _radius,
                        (_height - sag) * scaleY + Mathf.Sin(time * 1.3f + _seed) * 0.05f,
                        Mathf.Sin(_angle) * _radius);
                    break;
            }
            if (!gone)
            {
                float follow = th.State == ThoughtState.Dissolving ? 10f : 4f;
                Form.position = Vector3.Lerp(Form.position, target, 1f - Mathf.Exp(-follow * dt));
                float spin = th.State == ThoughtState.Heavy ? 1f : 0.3f;
                Form.Rotate(worldDt * 52f * spin, worldDt * 40f * spin, 0f, Space.Self);

                float s = Mathf.Sqrt(th.Mass) * 0.5f;
                if (th.State == ThoughtState.Heavy) s *= 1f + Mathf.Sin(time * 8f + _seed) * 0.035f;
                if (th.State == ThoughtState.Met) s *= (1f - th.Progress * 0.35f) * (1f + breathFill * 0.18f);
                if (th.State == ThoughtState.Dissolving) s *= Mathf.Lerp(0.75f, 0f, th.DissolveT);
                if (focused) s *= 1.12f + Mathf.Sin(time * 4f) * 0.04f;
                Form.localScale = Vector3.one * Mathf.Max(0.001f, s);

                float w = th.State == ThoughtState.Met ? 0.35f + th.Progress * 0.5f : th.State == ThoughtState.Dissolving ? 1f : 0f;
                _formMat.SetColor(MirrorArt.BaseColor, Color.Lerp(Heavy, hue, w));
                float glow = Mathf.Lerp(0.5f, 1.4f, w) + (th.State == ThoughtState.Met ? breathFill * 0.5f : 0f);
                _formMat.SetColor(EmissionColor, Color.Lerp(HeavyEmission, hue, w) * glow * (th.State == ThoughtState.Away ? 0.55f : 1f));

                _tether.SetPosition(0, Form.position);
                _tether.SetPosition(1, chest);
                float ta = th.State == ThoughtState.Heavy ? 0.55f : th.State == ThoughtState.Met ? 0.25f : 0f;
                var tc = Color.Lerp(TetherHeavy, hue, w);
                tc.a = ta;
                _tether.startColor = _tether.endColor = tc;

                _root.SetPosition(0, Form.position);
                _root.SetPosition(1, Echo.position);
                var rc = th.OriginSeen ? hue : RootUnseen;
                rc.a = astral * (th.OriginSeen ? 0.35f : 0.8f);
                _root.startColor = _root.endColor = rc;
            }

            var ec = th.OriginSeen ? hue : EchoUnseen;
            float echoA = gone ? astral * 0.3f : astral * (0.6f + Mathf.Sin(time * 2f + th.Index) * 0.2f);
            _echoCore.enabled = _echoGlow.enabled = astral > 0.01f;
            if (astral > 0.01f)
            {
                MirrorArt.Tint(_echoCore, new Color(ec.r, ec.g, ec.b, astral * 0.9f), MirrorArt.Glow, _block);
                MirrorArt.Tint(_echoGlow, new Color(ec.r, ec.g, ec.b, gone ? 0f : echoA), MirrorArt.Glow, _block);
            }
        }

        /// <summary>Hide everything (the room has folded away into the hall).</summary>
        public void SetVisible(bool on)
        {
            Form.gameObject.SetActive(on);
            Echo.gameObject.SetActive(on);
            _tether.enabled = on;
            _root.enabled = on;
        }

        public void Destroy()
        {
            if (Form != null) Object.Destroy(Form.gameObject);
            if (Echo != null) Object.Destroy(Echo.gameObject);
            if (_tether != null) Object.Destroy(_tether.gameObject);
            if (_root != null) Object.Destroy(_root.gameObject);
            if (_formMat != null) Object.Destroy(_formMat);
        }
    }
}
