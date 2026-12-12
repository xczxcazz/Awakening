using Awakening.Core;
using Awakening.Core.Journey;
using Awakening.Gameplay.Journey;
using UnityEngine;

namespace Awakening.Gameplay.Marketplace
{
    /// <summary>
    /// Scene 1 objective, ported from the browser prototype: a stall-keeper, Teo, snaps at the player.
    /// Click out, look into his knot (lease not renewed after twelve years), return, and answer with patience.
    /// Both knots untangle. No physical violence: every option is words or walking away.
    /// Choice tags follow the Resonance spec (Reactive, Neutral, Patient, InformedCompassion).
    /// </summary>
    public sealed class TeoEncounter : MonoBehaviour
    {
        [SerializeField] Being teo;
        [SerializeField] Knot teoKnot;
        [SerializeField] Knot playerKnot;
        [SerializeField] Transform player;
        [SerializeField] float shoutDistance = 7f, talkDistance = 3.2f, lookDistance = 6f;

        bool _shouted, _resolved;
        int _encounter;

        /// <summary>Teo has snapped at the player (the encounter has begun).</summary>
        public bool Shouted => _shouted;
        /// <summary>Both knots are untangled.</summary>
        public bool Resolved => _resolved;
        public Transform Player => player;
        float _grumbleCooldown = 4f;

        static readonly string[] Grumbles = { "Move along!", "Everyone's in my way today.", "Don't touch the fruit!" };

        public void Bind(Being teoBeing, Knot teoK, Knot playerK, Transform playerT)
        {
            teo = teoBeing;
            teoKnot = teoK;
            playerKnot = playerK;
            player = playerT;
        }

        static DialogueOverlay UI => DialogueOverlay.Instance;
        static ResonanceModel Model => ResonanceSystem.Instance != null ? ResonanceSystem.Instance.Model : null;
        static bool Astral => AstralModeController.Instance != null && AstralModeController.Instance.IsAstral;

        void Start()
        {
            if (AstralModeController.Instance != null)
                AstralModeController.Instance.CanToggle = () => UI == null || !UI.IsOpen;
            if (playerKnot != null) playerKnot.Tightness = 0f;

            // A journey resumed after Teo's knot was untangled: the square stays at peace (once-only gains are in the save).
            if (JourneyDirector.HasFlag(PassageText.Flags.TeoUntangled))
            {
                _shouted = _resolved = true;
                teoKnot.Inspect();
                teoKnot.Untangle();
                if (playerKnot != null) playerKnot.Untangle(scoreObjective: false);
                teo.Tension = 0f;
            }
        }

        void Update()
        {
            if (teo == null || player == null || UI == null || WorldTime.Paused) return;
            float d = Vector3.Distance(player.position, teo.transform.position);
            var motor = player.GetComponent<PlayerMotor>();
            if (motor != null) motor.InputEnabled = !UI.IsOpen;

            if (!_shouted && !Astral && d < shoutDistance)
            {
                _shouted = true;
                UI.Say(teo.ThreadAnchor + Vector3.up * 1.2f, "Hey! Watch it! You nearly knocked my crates over!", true, 4.5f);
                Model?.Bump(teo.Id);
                if (playerKnot != null) playerKnot.Tightness = 0.45f;
            }
            else if (_shouted && !_resolved && !Astral && d < 9f)
            {
                _grumbleCooldown -= Time.unscaledDeltaTime;
                if (_grumbleCooldown <= 0f)
                {
                    _grumbleCooldown = Random.Range(6f, 12f);
                    UI.Say(teo.ThreadAnchor + Vector3.up * 1.2f, Grumbles[Random.Range(0, Grumbles.Length)], true, 2.6f);
                }
            }

            if (UI.IsOpen) return;
            UI.Prompt(null);

            if (!Astral)
            {
                if (!_resolved && d < talkDistance)
                {
                    UI.Prompt("E  Speak with Teo");
                    if (InputBridge.InteractPressed) Talk();
                }
                return;
            }

            var cam = Camera.main;
            if (cam == null || _resolved) return;
            if (LookingAt(cam, teoKnot))
            {
                UI.Prompt(teoKnot.Inspected ? "E  Look into Teo's knot again" : "E  Look into the knot around Teo");
                if (InputBridge.InteractPressed) InspectTeoKnot();
            }
            else if (playerKnot != null && playerKnot.Tightness > 0f && LookingAt(cam, playerKnot))
            {
                UI.Prompt("E  Look at your own knot");
                if (InputBridge.InteractPressed)
                    UI.Open("Your own knot",
                        "It formed the moment he shouted. A flash of being blamed, and the urge to push back. It is yours, and it is small. It loosens when his does.",
                        new DialogueOverlay.Option("Continue.", null));
            }
        }

        bool LookingAt(Camera cam, Knot k)
        {
            if (k == null) return false;
            Vector3 to = k.transform.position - cam.transform.position;
            return to.magnitude < lookDistance && Vector3.Dot(to.normalized, cam.transform.forward) > 0.8f;
        }

        void Talk()
        {
            _encounter++;
            string line = teoKnot.Tightness > 1.2f ? "\"You again? Keep walking!\""
                : teoKnot.Tightness < 0.8f ? "\"...What now.\""
                : "\"Are you blind? You nearly sent my oranges across the square!\"";

            var compassion = teoKnot.Inspected
                ? new DialogueOverlay.Option("\"Today's been heavy for you, hasn't it? I'm not in a hurry.\"", () => Choose("deep"))
                : new DialogueOverlay.Option("\"Sorry. I'll be more careful.\"", () => Choose("patient"));

            UI.Open("Teo, fruit seller", line,
                new DialogueOverlay.Option("\"I didn't touch your crates. Back off.\"", () => Choose("react")),
                new DialogueOverlay.Option("Say nothing and walk away.", () => Choose("avoid")),
                compassion);
        }

        void Choose(string kind)
        {
            string reply, after;
            switch (kind)
            {
                case "react":
                    Model?.Apply(ResonanceAct.Reactive);
                    teoKnot.Tightness = Mathf.Min(1.6f, teoKnot.Tightness + 0.3f);
                    teo.Tension = Mathf.Min(1f, teo.Tension + 0.2f);
                    if (playerKnot != null) playerKnot.Tightness = Mathf.Min(1.1f, playerKnot.Tightness + 0.3f);
                    reply = "\"Oh, that's how it is? Get away from my stall!\"";
                    after = "Your chest tightens. The square narrows.";
                    break;
                case "avoid":
                    Model?.Apply(ResonanceAct.Neutral);
                    reply = "(He mutters something and turns back to his crates.)";
                    after = "Nothing resolved. Whatever he is carrying, he is still carrying it.";
                    break;
                case "patient":
                    Model?.Apply(ResonanceAct.Patient, teo.Id + "/encounter-" + _encounter);
                    JourneyDirector.SetFlag(PassageText.Flags.TeoPatient);
                    teoKnot.Tightness = Mathf.Max(0.55f, teoKnot.Tightness - 0.3f);
                    teo.Tension = Mathf.Max(0.3f, teo.Tension - 0.2f);
                    reply = "\"...Yeah. Fine. Just watch it.\"";
                    after = "He softens a little, but something deeper holds on. Try clicking out (Space) and looking at him.";
                    break;
                default: // deep
                    Model?.Apply(ResonanceAct.InformedCompassion, teoKnot.KnotId);
                    _resolved = true;
                    JourneyDirector.SetFlag(PassageText.Flags.TeoUntangled);
                    reply = "\"...They're not renewing my lease. Twelve years on this corner and I find out from a letter. I'm sorry I shouted. It wasn't about you.\"";
                    after = "The knot is loosening, in him and in you.";
                    break;
            }

            bool deep = kind == "deep";
            UI.Open("Teo, fruit seller", reply, new DialogueOverlay.Option(deep ? "Stay with him a moment." : "Leave.", () =>
            {
                UI.Toast(after, 4.5f);
                if (deep) Resolve();
            }));
        }

        void InspectTeoKnot()
        {
            teoKnot.Inspect();
            var system = ResonanceSystem.Instance;
            bool readable = system == null || system.ThreadInspectionGate.State == GateState.Open;
            string body = readable
                ? teoKnot.RootDistress
                : "The knot is hard to read through your own static. Let it settle, or breathe with the light, and look again.";
            UI.Open(teoKnot.Title, body,
                new DialogueOverlay.Option("Return to your body and answer him with this in mind.", () => AstralModeController.Instance?.SetAstral(false)),
                new DialogueOverlay.Option("Keep looking around.", null));
        }

        void Resolve()
        {
            teoKnot.Untangle();
            if (playerKnot != null) playerKnot.Untangle(scoreObjective: false);
            teo.Tension = 0f;
            UI.Toast(Astral ? "Both threads run gold." : "Both threads run gold. Click out (Space) to see the square now.", 6f);
        }
    }
}
