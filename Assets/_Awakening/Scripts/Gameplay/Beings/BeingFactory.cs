using UnityEngine;

namespace Awakening.Gameplay.Beings
{
    /// <summary>One call for scene directors: a toy figure for the body and a light form for the astral layer.</summary>
    public static class BeingFactory
    {
        /// <summary>
        /// Builds a being's look under <paramref name="root"/> and returns its Visual transform (pass that to
        /// <see cref="PlayerMotor.Bind"/> for the player). <paramref name="seed"/> picks colours and accessories,
        /// so the same seed always gives the same figure. <paramref name="fallbackMaterial"/> is used if the
        /// BeingStyle asset has no toy material yet. <paramref name="phone"/> forces a phone on or off; null follows the style.
        /// </summary>
        public static Transform Toy(Transform root, int seed, Material fallbackMaterial, Color? bodyColour = null, bool? hat = null, bool isPlayer = false, bool? phone = null)
        {
            var fig = ToyFigure.Build(root, seed, fallbackMaterial, bodyColour, hat, isPlayer, phone);
            LightForm.Attach(root, fig.Fold, fig.Fold, fig.BodyColour, seed, isPlayer);
            return fig.Visual;
        }

        /// <summary>Light form only, for beings that already have their own body (the departed loved one).</summary>
        public static LightForm Spirit(Transform root, Transform body, Color tint, int seed) =>
            LightForm.Attach(root, body, body, tint, seed);
    }
}
