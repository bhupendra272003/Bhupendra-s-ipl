# M78 — Full Match-Format Regression Coverage

## Scope
- Exercise complete 5-, 10- and 20-over innings through the authoritative InningsScoringEngine.
- Verify the per-bowler quotas: 1 over in five-over matches, 2 overs in ten-over matches and 4 overs in twenty-over matches.
- Rotate five bowlers through each full innings and verify the legal-ball completion limit.
- Verify wides and no-balls do not consume the bowler's legal-ball quota.

## Authority
The scoring engine remains the sole authority for legal-ball progression, innings completion and bowler quota enforcement. These tests do not simulate physics or award any scene evidence.

## Validation
Tests are authored for the Unity EditMode test assembly. A green Unity Actions run is required before this milestone is considered validated. Full scene PlayMode, save/reload and Android device validation remain separate gates.
- The QA workflow runs PlayMode and EditMode suites sequentially so scene evidence and rules coverage are both exercised.
