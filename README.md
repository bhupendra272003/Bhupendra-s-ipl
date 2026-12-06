# IPL LEGENDS

Offline-first 3D cricket franchise simulator for Android, built with Unity 6 LTS and C#.

> M1 foundation: project architecture, offline profile persistence, configurable match rules, player eligibility policy, bootstrap/navigation, documentation and EditMode tests. This is a foundation milestone, not yet a playable cricket game.

## Locked product requirements
- Android only; Unity 6 LTS, C#, URP, realistic 3D target.
- Fully offline at runtime: no login, server, cloud database, remote API or online multiplayer.
- Two modes: Franchise Owner / Auction and Direct Tournament.
- Ten IPL franchises; squad size and season rules are data-driven.
- Associate-country players are supported. Pakistan (PAK) and Bangladesh (BAN) are blocked by this game's custom eligibility policy in both modes.
- Bowling caps are centrally enforced: 5 overs = 1 per bowler; 10 overs = 2; 20 overs = 4.
- Manual and AI matches must share the same rules/match engine.
- Free and original assets initially; real-world marks, likenesses and broadcast assets require appropriate licensing.

## Repository layout
- `Assets/Game/Scripts/` runtime C# systems
- `Assets/Game/Data/Rulesets/` versioned JSON rulesets
- `Tests/EditMode/` rule and policy tests
- `Documentation/` architecture, rules, persistence, licensing and roadmap

## Open in Unity
1. Install Unity Hub and a supported Unity 6 LTS Editor with Android Build Support (SDK, NDK and OpenJDK modules).
2. Clone this repository and open the repository root in Unity Hub.
3. Let Unity import packages, then run EditMode tests from Window > General > Test Runner.
4. Create scenes following `Assets/Game/Scenes/README.md` and wire the bootstrap entry point.
5. Set Android as the active build platform after installing Android modules.

The project version file records the intended Unity editor baseline. Verify the exact installed LTS patch in Unity Hub before opening; do not downgrade project settings without review.

## M1 status
M1 establishes domain boundaries and tested core policies. It does not yet include completed 3D assets, auction UI, player database, full match simulation, stadiums, or an installable APK. See `Documentation/ROADMAP.md`.

## Safety and project boundaries
This repository is independent. Do not modify the user's VyronOS or VYRON AI repositories.

## License
Source licensing and asset licensing are tracked separately. Until a license is explicitly added, do not assume third-party IPL branding or player likeness rights are granted.