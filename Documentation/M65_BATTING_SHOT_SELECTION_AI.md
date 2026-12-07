# M65 — Batting Shot Selection AI

## Goal
Move the next gameplay milestone from fielding systems into batting decision logic for the offline match simulation.

## Included
- Deterministic recommendation policy using chase pressure, wickets in hand, overs remaining, boundary opportunity, batter power and technique.
- Recommends defensive, ground or loft shot classes with aggression/risk scores and a short reason.
- Rejects invalid, out-of-range and non-finite inputs.
- EditMode tests cover defensive, ground, loft and invalid-input scenarios.

## Integration boundary
This milestone adds a pure decision policy. It does not take control away from the player, synthesize touch input, guarantee bat contact, alter ball physics, award runs or change wickets. A later batting AI/controller can call the policy when the opponent is batting. Existing batting contact, shot timing, delivery adjudication and innings scoring remain authoritative.

## Validation status
Tests are authored but not executed in Unity. Unity import/compile, EditMode execution, PlayMode batting integration, full-match regression and Android build/device validation remain outstanding.
