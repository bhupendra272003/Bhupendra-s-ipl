# M14 — Hindi + English Live Cricket Commentary

## Goal
Add an original, offline-first text commentary layer generated from the authoritative delivery outcome and innings snapshot.

## Included
- Hindi + English mix (default), Hindi, and English.
- Original lines for sixes, fours, wickets, dot balls, singles, twos, threes, wides, no-balls, byes and leg-byes.
- Situation-aware winning-boundary and innings-ending-wicket calls, plus final-over chase pressure.
- Batter and bowler names when supplied by match setup.
- A compact feed, latest call, language label, and CommentaryChanged event for a future audio layer.

## Integration
1. Add MatchCommentaryPresenter to a HUD GameObject.
2. Assign optional uGUI Text references for latest commentary, feed and language label.
3. Assign the presenter to the commentaryPresenter field on MatchFlowCoordinator.
4. Connect a UI Button to MatchCommentaryPresenter.CycleLanguage().
5. Commentary is published only after the scoring engine accepts the adjudicated delivery.

## Design rules
- Commentary is presentation-only and cannot award runs, wickets or extras.
- The engine is deterministic and works fully offline.
- Lines are original broadcast-style writing, not copied catchphrases or imitations of any real commentator's voice.
- No voice recordings or paid assets are bundled.

## Limits
- This milestone is on-screen text commentary only; spoken commentary and crowd-reactive audio are future work.
- Devanagari rendering depends on the chosen Unity font. Verify glyph coverage and shaping on Android.
- Existing M13/M12 stacked branches must be merged in order before this branch can merge.
- Unity compilation and EditMode tests have not been executed here.

## Validation
Run IPLLegends.EditModeTests in Unity Test Runner and verify the Hindi font on a real Android device.
