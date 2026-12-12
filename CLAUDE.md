# Notes for AI agents working on Awakening

Read README.md first. The project rules there are hard rules: no physical violence, no numeric meter, binaural layer on by default, integrated graphics first.

- Unity 6.7 LTS (6000.7.0f1) + URP 17.7. C# targets C# 9 language features. Fast Enter Play Mode is on by default in 6.7, so static state must be reset in a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` method.
- Keep game rules in `Assets/_Awakening/Scripts/Core` with no UnityEngine references, and cover them with tests in `Assets/_Awakening/Tests/EditMode`. Run `dotnet test tools/ResonanceTests` before committing Core changes.
- Every number in the Resonance rules belongs in `ResonanceTuning`, not in code. Cite the spec section when you change one.
- Only `WorldTime` writes `Time.timeScale`. Meter logic uses unscaled time.
- Budget for the "Integrated GPU" tier: Iris Xe G7 / Vega 7 at 1080p30. No compute-heavy effects, no realtime GI, no screen-space effects on that tier.
- Do not hand-write Unity YAML (scenes, prefabs, .asset). Generate assets from editor code (see `Editor/ProjectBootstrap.cs`) or ask Mike to create them in the Editor.
- Choices and acts are tagged with `ResonanceAct`. Harm means words or emotional wounding only.
