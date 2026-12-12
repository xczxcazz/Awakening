using Awakening.Core.Beings;
using UnityEngine;
using UnityEngine.Rendering;

namespace Awakening.Gameplay.Beings
{
    /// <summary>
    /// The embodied look of a being: a simple, friendly toy figure (big round head with dot eyes and rosy cheeks,
    /// a rounded body, stick arms, stubby legs, sometimes a hat or scarf). Androgynous on purpose, never realistic.
    /// Breathes and sways when still, waddles and swings its arms when walking.
    ///
    /// Hierarchy: root > Visual (moved by PlayerMotor / directors, as before) > Fold (at the heart point, scaled by
    /// <see cref="LightForm"/> as the body becomes light) > Bob (pose) > parts. Proportions are re-laid out every
    /// frame from <see cref="BeingStyleAsset"/>, so Inspector tweaks show live. About 10 small Simple Lit renderers
    /// per figure; only body, head and legs cast shadows.
    /// </summary>
    public sealed class ToyFigure : MonoBehaviour
    {
        public Transform Visual { get; private set; }
        /// <summary>Scaled toward 0 into the heart light while clicked out.</summary>
        public Transform Fold { get; private set; }
        public Color BodyColour { get; private set; }

        Transform _bob, _headPivot, _armL, _armR, _legL, _legR;
        Transform _body, _head, _eyeL, _eyeR, _cheekL, _cheekR, _hat, _bobble, _scarf, _phone;
        bool _phoneLeft;
        bool? _phoneOverride;
        Renderer[] _paintable;
        Material _material;
        int _seed, _revision = -1;
        bool _isPlayer;
        Color? _bodyOverride;
        bool? _hatOverride;
        float _stride, _speed, _phase;
        Vector3 _lastPos;
        MaterialPropertyBlock _block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        BeingStyleAsset Style => BeingStyleAsset.Current;

        /// <summary>Builds the figure under <paramref name="root"/> (which faces +z). Call once.</summary>
        public static ToyFigure Build(Transform root, int seed, Material fallbackMaterial, Color? bodyColour = null, bool? hat = null, bool isPlayer = false, bool? phone = null)
        {
            var fig = root.gameObject.AddComponent<ToyFigure>();
            fig._seed = seed;
            fig._bodyOverride = bodyColour;
            fig._hatOverride = hat;
            fig._isPlayer = isPlayer;
            fig._phoneOverride = phone;
            var style = BeingStyleAsset.Current;
            fig._material = style.toyMaterial != null ? style.toyMaterial : MirrorChamber.MirrorArt.OrOpaque(fallbackMaterial);
            fig.Construct();
            return fig;
        }

        void Construct()
        {
            _block = new MaterialPropertyBlock();
            _phase = BeingLook.Phase(_seed);
            Visual = Node("Visual", transform);
            Visual.localPosition = Vector3.up;
            Fold = Node("Fold", Visual);
            _bob = Node("Bob", Fold);

            _body = Part(PrimitiveType.Capsule, "Body", _bob, true);
            _headPivot = Node("HeadPivot", _bob);
            _head = Part(PrimitiveType.Sphere, "Head", _headPivot, true);
            _eyeL = Part(PrimitiveType.Sphere, "EyeL", _headPivot, false);
            _eyeR = Part(PrimitiveType.Sphere, "EyeR", _headPivot, false);
            _cheekL = Part(PrimitiveType.Sphere, "CheekL", _headPivot, false);
            _cheekR = Part(PrimitiveType.Sphere, "CheekR", _headPivot, false);
            _armL = Node("ArmL", _bob);
            _armR = Node("ArmR", _bob);
            Part(PrimitiveType.Capsule, "Arm", _armL, false);
            Part(PrimitiveType.Capsule, "Arm", _armR, false);
            _legL = Node("LegL", _bob);
            _legR = Node("LegR", _bob);
            Part(PrimitiveType.Capsule, "Leg", _legL, true);
            Part(PrimitiveType.Capsule, "Leg", _legR, true);

            var s = Style;
            bool hat = _hatOverride ?? BeingLook.Pick(_seed, 3, 100) < s.accessoryChance * 100f;
            bool scarf = !_isPlayer && BeingLook.Pick(_seed, 4, 100) < s.accessoryChance * 100f;
            if (hat)
            {
                _hat = Part(PrimitiveType.Sphere, "Hat", _headPivot, false);
                if (BeingLook.Pick(_seed, 5, 2) == 0) _bobble = Part(PrimitiveType.Sphere, "Bobble", _headPivot, false);
            }
            if (scarf) _scarf = Part(PrimitiveType.Cylinder, "Scarf", _bob, false);
            bool phone = _phoneOverride ?? (_isPlayer ? s.look.playerHasPhone : BeingLook.HasPhone(_seed, s.look));
            if (phone)
            {
                // A plain flat rectangle with a faintly lit face; held, tilted toward the eyes.
                _phoneLeft = BeingLook.PhoneInLeftHand(_seed, s.look);
                _phone = Node("Phone", _bob);
                Part(PrimitiveType.Cube, "PhoneCase", _phone, false);
                Part(PrimitiveType.Cube, "PhoneScreen", _phone, false);
            }

            _paintable = Fold.GetComponentsInChildren<Renderer>(true);
            _lastPos = transform.position;
            Layout(default);
            Repaint();
        }

        static Transform Node(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        Transform Part(PrimitiveType type, string name, Transform parent, bool shadows)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = _material;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }

        void Repaint()
        {
            var s = Style;
            _revision = BeingStyleAsset.Revision;
            BodyColour = _bodyOverride ?? Pick(s.bodyColours, 0, Color.grey);
            Color skin = Pick(s.skinColours, 1, new Color(0.85f, 0.65f, 0.5f));
            Color accent = Pick(s.accentColours, 2, Color.grey);
            Color hat = Pick(s.accentColours, 6, accent);
            foreach (var r in _paintable)
            {
                if (r == null) continue;
                Color c = r.name switch
                {
                    "Body" => BodyColour,
                    "Head" => skin,
                    "Arm" => BodyColour * 0.92f,
                    "Leg" => accent,
                    "EyeL" or "EyeR" => s.eyeColour,
                    "CheekL" or "CheekR" => Color.Lerp(skin, s.cheekColour, 0.6f),
                    "Hat" => hat,
                    "Bobble" => Color.Lerp(hat, Color.white, 0.6f),
                    "Scarf" => Pick(s.accentColours, 7, accent),
                    "PhoneCase" => s.phoneColour,
                    "PhoneScreen" => s.phoneScreenColour,
                    _ => BodyColour,
                };
                c.a = 1f;
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColor, c);
                r.SetPropertyBlock(_block);
            }
        }

        Color Pick(Color[] list, int channel, Color fallback) =>
            list == null || list.Length == 0 ? fallback : list[BeingLook.Pick(_seed, channel, list.Length)];

        void LateUpdate()
        {
            if (BeingStyleAsset.Revision != _revision) Repaint();

            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            Vector3 d = pos - _lastPos;
            d.y = 0f;
            _lastPos = pos;
            float metres = d.magnitude;
            if (metres > 2f) metres = 0f; // teleport, not a walk
            if (dt > 0f) _speed = Mathf.Lerp(_speed, metres / dt, 1f - Mathf.Exp(-10f * dt));

            if (Fold.localScale.x < 0.001f) return; // folded into light: nothing to animate
            var t = Style.look;
            _stride = BeingLook.AdvanceStride(_stride, metres, t);
            Layout(BeingLook.Pose(Time.time, _phase, _stride, _speed, t));
        }

        /// <summary>Places every part from the style numbers. Heights are above the feet; Fold sits at the heart.</summary>
        void Layout(ToyPose pose)
        {
            var t = Style.look;
            float heart = t.heartHeight;
            Fold.localPosition = new Vector3(0f, heart - 1f, 0f);
            if (pose.Breath == 0f) pose.Breath = 1f;
            _bob.localPosition = new Vector3(0f, pose.Bob, 0f);
            _bob.localRotation = Quaternion.Euler(0f, 0f, pose.Waddle);

            float th = t.limbThickness, w = t.bodyWidth;
            float bottom = t.legLength * 0.8f;
            float bodyCentre = bottom + t.bodyHeight * 0.5f;
            _body.localPosition = new Vector3(0f, bodyCentre - heart, 0f);
            _body.localScale = new Vector3(w * pose.Breath, t.bodyHeight * 0.5f, w * 0.9f * pose.Breath);

            float neck = bottom + t.bodyHeight - 0.06f;
            float hs = t.headSize, hr = hs * 0.5f;
            _headPivot.localPosition = new Vector3(0f, neck - heart, 0f);
            float gaze = _phone != null ? BeingLook.PhoneGaze(Time.time, _phase, t) : 0f;
            _headPivot.localRotation = Quaternion.Euler(t.phoneHeadDown * gaze, 0f, pose.HeadTilt * (1f - 0.7f * gaze));
            float hc = hr * 0.7f;
            _head.localPosition = new Vector3(0f, hc, 0f);
            _head.localScale = Vector3.one * hs;
            float ex = t.eyeSpacing * 0.5f, ey = hc + 0.03f;
            Place(_eyeL, new Vector3(-ex, ey, hr * 0.9f), Vector3.one * t.eyeSize);
            Place(_eyeR, new Vector3(ex, ey, hr * 0.9f), Vector3.one * t.eyeSize);
            float cx = ex + t.cheekSize * 0.55f, cy = hc - hs * 0.12f;
            var cheek = new Vector3(t.cheekSize, t.cheekSize * 0.6f, t.cheekSize * 0.35f);
            Place(_cheekL, new Vector3(-cx, cy, hr * 0.84f), cheek);
            Place(_cheekR, new Vector3(cx, cy, hr * 0.84f), cheek);
            Place(_cheekL, Quaternion.Euler(0f, -28f, 0f));
            Place(_cheekR, Quaternion.Euler(0f, 28f, 0f));
            if (_hat != null) Place(_hat, new Vector3(0f, hc + hs * 0.2f, -hs * 0.02f), new Vector3(hs * 1.05f, hs * 0.62f, hs * 1.05f));
            if (_bobble != null) Place(_bobble, new Vector3(0f, hc + hs * 0.52f, 0f), Vector3.one * hs * 0.28f);
            if (_scarf != null) Place(_scarf, new Vector3(0f, neck - heart, 0f), new Vector3(w * 0.88f, 0.05f, w * 0.82f));

            float shoulder = bottom + t.bodyHeight * 0.72f;
            float sx = w * 0.5f + th * 0.2f;
            var armL = Quaternion.Euler(pose.ArmSwing, 0f, -14f);
            var armR = Quaternion.Euler(-pose.ArmSwing, 0f, 14f);
            if (_phone != null)
            {
                // The phone arm is raised forward and turned in, so the phone sits in front of the chest; it does not swing.
                var hold = Quaternion.Euler(-t.phoneArmRaise, 0f, (_phoneLeft ? 1f : -1f) * t.phoneArmInward);
                if (_phoneLeft) armL = hold; else armR = hold;
                var pivot = new Vector3(_phoneLeft ? -sx : sx, shoulder - heart, 0f);
                var tip = pivot + hold * new Vector3(0f, -t.armLength, 0f);
                _phone.localPosition = tip + new Vector3(0f, t.phoneThickness, 0.02f);
                _phone.localRotation = Quaternion.Euler(-t.phoneTilt, 0f, 0f);
                Place(_phone.GetChild(0), Vector3.zero, new Vector3(t.phoneWidth, t.phoneThickness, t.phoneLength));
                Place(_phone.GetChild(1), new Vector3(0f, t.phoneThickness * 0.55f, 0f), new Vector3(t.phoneWidth * 0.86f, t.phoneThickness * 0.2f, t.phoneLength * 0.88f));
            }
            Limb(_armL, new Vector3(-sx, shoulder - heart, 0f), armL, t.armLength, th);
            Limb(_armR, new Vector3(sx, shoulder - heart, 0f), armR, t.armLength, th);
            float hip = t.legLength + 0.02f, hx = w * 0.22f;
            Limb(_legL, new Vector3(-hx, hip - heart, 0f), Quaternion.Euler(-pose.LegSwing, 0f, 0f), t.legLength + 0.04f, th * 1.25f);
            Limb(_legR, new Vector3(hx, hip - heart, 0f), Quaternion.Euler(pose.LegSwing, 0f, 0f), t.legLength + 0.04f, th * 1.25f);
        }

        static void Place(Transform part, Vector3 localPos, Vector3 scale)
        {
            part.localPosition = localPos;
            part.localScale = scale;
        }

        static void Place(Transform part, Quaternion rot) => part.localRotation = rot;

        /// <summary>A limb hangs down from its pivot; the capsule primitive is 2 units tall, so half-length scales it.</summary>
        static void Limb(Transform pivot, Vector3 localPos, Quaternion rot, float length, float thickness)
        {
            pivot.localPosition = localPos;
            pivot.localRotation = rot;
            var cap = pivot.GetChild(0);
            cap.localPosition = new Vector3(0f, -length * 0.5f, 0f);
            cap.localScale = new Vector3(thickness, Mathf.Max(thickness, length) * 0.5f, thickness);
        }
    }
}
