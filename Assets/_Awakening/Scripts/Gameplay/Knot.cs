using System;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// A dark knot of fear or pain around a being, visible only in astral mode.
    /// Inspecting it reveals the root distress (needs R >= 40 to read clearly; below that the text blurs).
    /// Untangling happens through a compassionate response back in the body.
    /// </summary>
    public sealed class Knot : MonoBehaviour
    {
        [SerializeField] string knotId;
        [SerializeField] string title = "Beneath the knot";
        [SerializeField, TextArea(3, 8)] string rootDistress;
        [SerializeField] float baseSize = 0.6f;

        public string KnotId => knotId;
        public string Title => title;
        public string RootDistress => rootDistress;
        public bool Inspected { get; private set; }
        public bool Untangled { get; private set; }
        /// <summary>Visual size multiplier; grows with reactive exchanges, shrinks with patient ones.</summary>
        public float Tightness { get; set; } = 1f;

        public event Action<Knot> OnInspected;
        public event Action<Knot> OnUntangled;

        public void Configure(string id, string titleText, string distress)
        {
            knotId = id;
            title = titleText;
            rootDistress = distress;
        }

        public bool Inspect()
        {
            bool first = !Inspected;
            Inspected = true;
            if (first) OnInspected?.Invoke(this);
            return first;
        }

        /// <param name="scoreObjective">The scene objective scores once (spec: +10 C, D to floor); the player's own knot passes false.</param>
        public void Untangle(bool scoreObjective = true)
        {
            if (Untangled) return;
            Untangled = true;
            if (scoreObjective) ResonanceSystem.Instance?.Model.UntangleKnot(knotId);
            OnUntangled?.Invoke(this);
        }

        void Update()
        {
            float heal = Untangled ? Mathf.MoveTowards(transform.localScale.x, 0f, Time.unscaledDeltaTime * 0.3f) : baseSize * Tightness;
            float pulse = Untangled ? 1f : 1f + 0.06f * Mathf.Sin(Time.time * 2.2f);
            transform.localScale = Vector3.one * Mathf.Max(0f, heal * pulse);
        }
    }
}
