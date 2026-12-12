using Awakening.Core.Beings;
using UnityEngine;

namespace Awakening.Gameplay.Beings
{
    /// <summary>
    /// The one place to restyle beings: toy colours, proportions, motion and the astral light forms.
    /// Created by Awakening > Set Up Being Style (also run on first open) at Settings/Look/Resources/BeingStyle.asset,
    /// loaded by name at runtime; without it the code defaults below are used.
    /// Changes made in Play Mode show at once (shape, motion, light) and are kept, since this is an asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Awakening/Being Style", fileName = ResourceName)]
    public sealed class BeingStyleAsset : ScriptableObject
    {
        public const string ResourceName = "BeingStyle";

        [Header("Materials (assigned by the setup)")]
        [Tooltip("Lit, opaque. Simple Lit keeps it cheap on integrated graphics (M_Greybox).")]
        public Material toyMaterial;
        [Tooltip("Additive, unlit, textured through property blocks (M_AstralAdditive).")]
        public Material lightMaterial;

        [Header("Toy colours (picked per being from its seed)")]
        public Color[] bodyColours =
        {
            Hex(0xE76F51), Hex(0xF4A261), Hex(0xE9C46A), Hex(0x8AB17D), Hex(0x2A9D8F), Hex(0x4D96C9),
            Hex(0x7B6FD0), Hex(0xC774B4), Hex(0xEF8A8A), Hex(0x5DB7A5),
        };
        [Tooltip("Head and hands. A wide, warm range; no single default.")]
        public Color[] skinColours =
        {
            Hex(0xF6D5B8), Hex(0xEBC09A), Hex(0xD9A57C), Hex(0xB97F55), Hex(0x8D5A3B), Hex(0x6B4430),
        };
        [Tooltip("Legs, hats and scarves.")]
        public Color[] accentColours =
        {
            Hex(0x3D405B), Hex(0x6D597A), Hex(0x2F6690), Hex(0x81B29A), Hex(0xF2CC8F), Hex(0xB56576), Hex(0x4A4E69),
        };
        public Color eyeColour = Hex(0x2B2130);
        public Color cheekColour = new Color(1f, 0.55f, 0.55f);
        [Tooltip("The phone everyone carries: a plain dark case with a faintly lit face.")]
        public Color phoneColour = new Color(0.16f, 0.16f, 0.2f);
        public Color phoneScreenColour = new Color(0.7f, 0.88f, 1f);
        [Tooltip("Chance (0..1) that a being wears a hat; scarves have the same chance.")]
        [Range(0f, 1f)] public float accessoryChance = 0.45f;

        [Header("Light form colours")]
        public Color warmWhite = new Color(1f, 0.93f, 0.8f);
        [Tooltip("Where tension pulls a being's light (the threads use the same violet).")]
        public Color knottedColour = new Color(0.42f, 0.29f, 0.48f);
        [Tooltip("Your own light, so you can find your body from above.")]
        public Color playerLight = new Color(0.75f, 1f, 0.95f);

        [Header("Shape, motion and light numbers")]
        public BeingLookTuning look = new BeingLookTuning();

        /// <summary>Bumped whenever the asset is edited in the Inspector, so live figures repaint.</summary>
        public static int Revision { get; private set; }

        void OnValidate() => Revision++;

        static BeingStyleAsset s_Current;

        /// <summary>The project's style asset, or code defaults if it has not been set up yet.</summary>
        public static BeingStyleAsset Current
        {
            get
            {
                if (s_Current != null) return s_Current;
                s_Current = Resources.Load<BeingStyleAsset>(ResourceName);
                if (s_Current == null)
                {
                    s_Current = CreateInstance<BeingStyleAsset>();
                    s_Current.name = "BeingStyle (defaults)";
                }
                return s_Current;
            }
        }

        public static Rgb ToRgb(Color c) => new Rgb(c.r, c.g, c.b);
        public static Color ToColor(Rgb c, float a = 1f) => new Color(c.R, c.G, c.B, a);

        static Color Hex(uint rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Current = null;
            Revision = 0;
        }
    }
}
