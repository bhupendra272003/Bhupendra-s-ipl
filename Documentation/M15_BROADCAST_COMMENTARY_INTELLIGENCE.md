# M15 — Broadcast Commentary Intelligence

## Goal
Make commentary feel like a live cricket broadcast by reacting to score milestones and match context, not only the latest delivery.

## Included
- Batter fifty and century calls, triggered only when the batter crosses the milestone.
- Team score milestones at 50-run intervals.
- Partnership-end call with the actual partnership run total.
- Partnership fifty-run call.
- End-of-over summary using accumulated runs, wickets and legal balls.
- Close-chase pressure call when 12 or fewer balls remain and required run rate is at least 12, or the batting side has lost at least seven wickets.
- Commentary events use the selected Hindi + English, Hindi or English language.
- MatchFlowCoordinator accumulates partnership and over figures from accepted DeliveryOutcome objects only.

## Match data integrity
- Team and batter milestones compare before/after score values to avoid repeated calls.
- Partnership runs include all team runs during the partnership; partnership balls count legal deliveries.
- Over totals include penalty extras and running extras. Legal-ball count excludes wides and no-balls.
- A final over summary can be emitted when the innings ends on the last legal ball.
- Commentary is presentation-only and cannot change the score.

## Integration
M15 extends the existing MatchCommentaryPresenter and MatchFlowCoordinator. No additional scene component is required beyond M14 presenter wiring.

## Validation
Run IPLLegends.EditModeTests in Unity Test Runner. Confirm fifty/century transitions, one-time team milestones, partnership end totals, completed-over totals, no-ball/wide over-boundary transitions and close-chase runs/balls.

## Limitations
- Commentary remains text-only. Voice output and crowd-reactive audio are not part of M15.
- The current partnership model resets after each wicket.
- Commentary phrases are original writing, not imitations of a real commentator.
- Unity compilation, EditMode execution and Android validation remain pending.
