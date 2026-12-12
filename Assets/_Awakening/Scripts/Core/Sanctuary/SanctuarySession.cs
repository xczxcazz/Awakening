using System;
using System.Collections.Generic;

namespace Awakening.Core.Sanctuary
{
    /// <summary>A point on the ground plane (x, z), metres.</summary>
    public readonly struct GroundPoint
    {
        public readonly float X, Z;

        public GroundPoint(float x, float z)
        {
            X = x;
            Z = z;
        }

        public static float Distance(GroundPoint a, GroundPoint b)
        {
            float dx = a.X - b.X, dz = a.Z - b.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The point <paramref name="distance"/> metres from <paramref name="to"/> on the line toward <paramref name="from"/>.</summary>
        public static GroundPoint Short(GroundPoint from, GroundPoint to, float distance)
        {
            float d = Distance(from, to);
            if (d <= distance || d < 1e-5f) return from;
            float t = (d - distance) / d;
            return new GroundPoint(from.X + (to.X - from.X) * t, from.Z + (to.Z - from.Z) * t);
        }

        public override string ToString() => $"({X:0.##}, {Z:0.##})";
    }

    public enum SanctuaryPhase
    {
        /// <summary>The player has arrived; the loved one waits by the water.</summary>
        Arrival,
        /// <summary>Walking the shore together; memories form along the way.</summary>
        Together,
        /// <summary>The farewell conversation is open.</summary>
        Farewell,
        /// <summary>The loved one has risen as light. The player stays as long as they like.</summary>
        Afterglow,
    }

    /// <summary>What the loved one is doing, for presentation (walk, idle, turn toward the player, sit).</summary>
    public enum CompanionIntent
    {
        /// <summary>Standing by the water, waiting for the player to arrive.</summary>
        WaitByWater,
        /// <summary>Walking slowly ahead toward the next memory or the farewell spot.</summary>
        Lead,
        /// <summary>The player fell behind: stop and wait, turned toward them.</summary>
        Wait,
        /// <summary>The player is far away: walk back to them.</summary>
        ComeBack,
        /// <summary>Standing with a memory while it forms.</summary>
        StandWithEcho,
        /// <summary>Sitting beside the player.</summary>
        Sit,
        /// <summary>Facing the player for the farewell.</summary>
        FaceYou,
        /// <summary>Rising into the stars after the farewell.</summary>
        Rise,
    }

    /// <summary>
    /// What a player has shared on this shore during the current life. Lives across visits, so kept memories stay kept
    /// and the walk picks up where it ended. Presentation stores one per life (in memory for now; saves come later).
    /// </summary>
    public sealed class SanctuaryMemory
    {
        readonly HashSet<string> _kept = new HashSet<string>();

        public int Visits { get; private set; }
        public bool ContentNoteSeen { get; set; }
        public bool FarewellSaid { get; private set; }
        public int KeptCount => _kept.Count;

        public bool IsKept(string echoId) => _kept.Contains(echoId);
        internal void Keep(string echoId) => _kept.Add(echoId);
        internal void MarkFarewell() => FarewellSaid = true;
        internal void BeginVisit() => Visits++;
    }

    /// <summary>
    /// Rules for one visit to the Horizon Sanctuary (GDD 3.4, Scene 3). Engine-free; presentation feeds positions each frame.
    ///
    /// Design:
    ///  - Never gated (decided by Mike). Nothing here reads Resonance, so a player in any band gets the same visit.
    ///  - No failure, no timers, no loss. The loved one waits when you fall behind and walks back if you wander off.
    ///  - Walking together to a memory and staying with it lets it form. Breathing with it helps it form sooner.
    ///    Stepping away lets it fade back slowly; it is never reset at once.
    ///  - Each memory kept is a SelfCompassion act (once per memory per life). So is the farewell. The Sanctuary never
    ///    adds Ego Distortion or takes Coherence away: grief here is never punished.
    ///  - The farewell is open from the moment you meet. Closure is the player's choice, not a reward.
    /// </summary>
    public sealed class SanctuarySession
    {
        readonly SanctuaryVisitContent _content;
        readonly SanctuaryTuning _t;
        readonly GroundPoint[] _echoAt;
        readonly GroundPoint _farewellAt;
        readonly SanctuaryMemory _memory;
        readonly ResonanceModel _model;
        readonly float[] _bloom;
        readonly int[] _linesShown;

        bool _sitting;
        GroundPoint _sitAt;
        int _target = -1;

        public SanctuarySession(SanctuaryVisitContent content, SanctuaryTuning tuning, GroundPoint[] echoPositions,
            GroundPoint farewellPosition, SanctuaryMemory memory, ResonanceModel model = null)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _t = tuning ?? throw new ArgumentNullException(nameof(tuning));
            if (echoPositions == null || echoPositions.Length != content.Echoes.Length)
                throw new ArgumentException("One position per memory echo is required.", nameof(echoPositions));
            _echoAt = echoPositions;
            _farewellAt = farewellPosition;
            _memory = memory ?? new SanctuaryMemory();
            _model = model;
            _bloom = new float[content.Echoes.Length];
            _linesShown = new int[content.Echoes.Length];
            for (int i = 0; i < _bloom.Length; i++)
            {
                if (!_memory.IsKept(content.Echoes[i].Id)) continue;
                _bloom[i] = 1f;
                _linesShown[i] = content.Echoes[i].Lines.Length;
            }
            _memory.BeginVisit();
        }

        public SanctuaryVisitContent Content => _content;
        public SanctuaryMemory Memory => _memory;
        public SanctuaryPhase Phase { get; private set; } = SanctuaryPhase.Arrival;
        public bool IsRevisit => _memory.Visits > 1;

        public CompanionIntent Intent { get; private set; } = CompanionIntent.WaitByWater;
        /// <summary>Where the loved one wants to be. Presentation walks them there at <see cref="CompanionSpeed"/>.</summary>
        public GroundPoint CompanionTarget { get; private set; }
        public float CompanionSpeed { get; private set; }
        /// <summary>Memory being formed right now, or -1.</summary>
        public int ActiveEcho { get; private set; } = -1;
        /// <summary>Memory the loved one is heading for, or -1 when all are kept (then they head for the farewell spot).</summary>
        public int TargetEcho => _target;
        public bool AllKept => _memory.KeptCount >= _content.Echoes.Length;
        public bool CanSayFarewell => Phase == SanctuaryPhase.Together;

        public float Bloom(int echo) => _bloom[echo];
        public bool IsKept(int echo) => _memory.IsKept(_content.Echoes[echo].Id);

        /// <summary>The player and the loved one met (first frame within reach).</summary>
        public event Action Met;
        /// <summary>A memory began forming (echo index).</summary>
        public event Action<int> EchoStarted;
        /// <summary>A line of a memory was revealed (echo index, line).</summary>
        public event Action<int, string> EchoLine;
        /// <summary>A memory fully formed and is kept (echo index).</summary>
        public event Action<int> EchoKept;
        public event Action FarewellOpened;
        /// <summary>The farewell was said (the loved one's reply).</summary>
        public event Action<string> FarewellSaid;

        // ------------------------------------------------------------------ per frame

        /// <summary>Advance the visit by <paramref name="dt"/> world seconds. Paused frames should simply not tick.</summary>
        public void Tick(float dt, GroundPoint player, GroundPoint companion, bool breathing)
        {
            if (dt <= 0f) return;
            float apart = GroundPoint.Distance(player, companion);

            if (Phase == SanctuaryPhase.Arrival)
            {
                Intent = CompanionIntent.WaitByWater;
                CompanionTarget = companion;
                CompanionSpeed = 0f;
                if (apart <= _t.togetherRadius)
                {
                    Phase = SanctuaryPhase.Together;
                    Met?.Invoke();
                }
                return;
            }

            if (Phase == SanctuaryPhase.Farewell)
            {
                Intent = CompanionIntent.FaceYou;
                CompanionTarget = companion;
                CompanionSpeed = 0f;
                return;
            }

            if (Phase == SanctuaryPhase.Afterglow)
            {
                Intent = CompanionIntent.Rise;
                CompanionTarget = companion;
                CompanionSpeed = 0f;
                return;
            }

            UpdateEchoes(dt, player, companion, breathing);
            UpdateCompanion(player, companion, apart);
        }

        void UpdateEchoes(float dt, GroundPoint player, GroundPoint companion, bool breathing)
        {
            int active = -1;
            for (int i = 0; i < _bloom.Length; i++)
            {
                if (IsKept(i)) continue;
                bool together = GroundPoint.Distance(player, _echoAt[i]) <= _t.echoRadius &&
                                GroundPoint.Distance(companion, _echoAt[i]) <= _t.echoRadius;
                if (together && active < 0)
                {
                    active = i;
                    float rate = (breathing ? _t.echoBreathMultiplier : 1f) / Math.Max(0.01f, _t.echoBloomSeconds);
                    if (_bloom[i] <= 0f) EchoStarted?.Invoke(i);
                    _bloom[i] = Math.Min(1f, _bloom[i] + rate * dt);
                    RevealLines(i);
                    if (_bloom[i] >= 1f) Keep(i);
                }
                else if (_bloom[i] > 0f)
                {
                    // Fade back slowly. Lines already shown stay shown, so nothing repeats.
                    _bloom[i] = Math.Max(0f, _bloom[i] - dt / Math.Max(0.01f, _t.echoFadeBackSeconds));
                }
            }
            ActiveEcho = active >= 0 && !IsKept(active) ? active : -1;
        }

        void RevealLines(int i)
        {
            var lines = _content.Echoes[i].Lines;
            // Line k shows at bloom k/n (the first at once), so the last one lands just before the memory is kept.
            while (_linesShown[i] < lines.Length && _bloom[i] >= _linesShown[i] / (float)lines.Length)
            {
                EchoLine?.Invoke(i, lines[_linesShown[i]]);
                _linesShown[i]++;
            }
        }

        void Keep(int i)
        {
            var echo = _content.Echoes[i];
            _memory.Keep(echo.Id);
            _model?.Apply(ResonanceAct.SelfCompassion, OnceKey(echo.Id));
            EchoKept?.Invoke(i);
        }

        string OnceKey(string part) => "sanctuary/" + _content.Id + "/" + part;

        void UpdateCompanion(GroundPoint player, GroundPoint companion, float apart)
        {
            if (_sitting && GroundPoint.Distance(player, _sitAt) > _t.sitBreakDistance) _sitting = false;
            if (_sitting)
            {
                Intent = CompanionIntent.Sit;
                CompanionTarget = companion;
                CompanionSpeed = 0f;
                return;
            }

            if (apart > _t.returnRadius)
            {
                Intent = CompanionIntent.ComeBack;
                CompanionTarget = GroundPoint.Short(companion, player, _t.returnStopDistance);
                CompanionSpeed = _t.companionReturnSpeed;
                return;
            }
            if (apart > _t.waitRadius)
            {
                Intent = CompanionIntent.Wait;
                CompanionTarget = companion;
                CompanionSpeed = 0f;
                return;
            }

            _target = ChooseTarget(player);
            GroundPoint goal = _target >= 0 ? _echoAt[_target] : _farewellAt;
            float stand = _t.companionStandAtEcho;
            CompanionTarget = GroundPoint.Short(companion, goal, stand);
            bool arrived = GroundPoint.Distance(companion, goal) <= stand + 0.05f;
            Intent = arrived ? (_target >= 0 ? CompanionIntent.StandWithEcho : CompanionIntent.Wait) : CompanionIntent.Lead;
            CompanionSpeed = arrived ? 0f : _t.companionWalkSpeed;
        }

        /// <summary>The unkept memory nearest the player if they are close to one, otherwise the next unkept one in order.</summary>
        int ChooseTarget(GroundPoint player)
        {
            int nearest = -1, first = -1;
            float best = _t.followPlayerToEchoRadius;
            for (int i = 0; i < _echoAt.Length; i++)
            {
                if (IsKept(i)) continue;
                if (first < 0) first = i;
                float d = GroundPoint.Distance(player, _echoAt[i]);
                if (d <= best)
                {
                    best = d;
                    nearest = i;
                }
            }
            return nearest >= 0 ? nearest : first;
        }

        // ------------------------------------------------------------------ player choices

        /// <summary>Sit together where the player is. Ends when the player walks away.</summary>
        public void SitTogether(GroundPoint player)
        {
            if (Phase != SanctuaryPhase.Together) return;
            _sitting = true;
            _sitAt = player;
        }

        public bool IsSitting => _sitting;

        /// <summary>Open the farewell. Always allowed once you have met; no memories are required.</summary>
        public bool OpenFarewell()
        {
            if (!CanSayFarewell) return false;
            _sitting = false;
            Phase = SanctuaryPhase.Farewell;
            FarewellOpened?.Invoke();
            return true;
        }

        /// <summary>Close the farewell without saying it (walk on together).</summary>
        public void NotYet()
        {
            if (Phase == SanctuaryPhase.Farewell) Phase = SanctuaryPhase.Together;
        }

        /// <summary>Say the farewell. Every choice is a good one; each is answered warmly.</summary>
        public string SayFarewell(int choice)
        {
            if (Phase != SanctuaryPhase.Farewell) return null;
            var choices = _content.FarewellChoices;
            var picked = choices[Math.Max(0, Math.Min(choices.Length - 1, choice))];
            Phase = SanctuaryPhase.Afterglow;
            _memory.MarkFarewell();
            _model?.Apply(ResonanceAct.SelfCompassion, OnceKey("farewell"));
            FarewellSaid?.Invoke(picked.Reply);
            return picked.Reply;
        }
    }

    /// <summary>
    /// A press-and-hold that fires once (leaving the Sanctuary, entering it from astral mode).
    /// Releasing early resets it, so a brushed key never sends anyone anywhere.
    /// </summary>
    public sealed class HoldGesture
    {
        readonly float _seconds;
        float _held;
        bool _fired;

        public HoldGesture(float seconds) => _seconds = Math.Max(0.01f, seconds);

        public float Progress01 => Math.Min(1f, _held / _seconds);
        public bool Fired => _fired;

        /// <summary>Returns true on the one frame the hold completes.</summary>
        public bool Update(bool held, float realDt)
        {
            if (!held)
            {
                _held = 0f;
                _fired = false;
                return false;
            }
            if (_fired) return false;
            _held += Math.Max(0f, realDt);
            if (_held < _seconds) return false;
            _fired = true;
            return true;
        }
    }
}
