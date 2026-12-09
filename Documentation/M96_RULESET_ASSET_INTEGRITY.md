# M96 — Ruleset asset integrity validation

## Purpose
Protect the three bundled quick-match ruleset assets from drifting away from the shared `BowlingRules` policy and the `MatchRuleset` validator.

## Covered formats
- 5 overs: 1 over per bowler.
- 10 overs: 2 overs per bowler.
- 20 overs: 4 overs per bowler.

## Validation added
- Loads each JSON file through Unity's `AssetDatabase` as a `TextAsset`.
- Deserializes with `JsonUtility` into `MatchRuleset`.
- Runs the production `MatchRuleset.Validate()` implementation.
- Verifies format, innings length, six-ball overs, and max-over quota against `BowlingRules`.
- Includes a negative test proving an invalid per-bowler quota is rejected.

## Scope and limitations
This is an EditMode asset-integrity regression check. It does not claim that an APK has been built or tested on a physical Android device. The M95 Unity 6 font compatibility repair is inherited from the base branch and remains subject to its own gated Android build validation.

## Follow-up correction
The M96 branch also contains the follow-up Unity 6 font correction: all remaining Arial.ttf references in the match-scene builder were replaced with LegacyRuntime.ttf so the gated Android build can proceed past commentary HUD generation.
