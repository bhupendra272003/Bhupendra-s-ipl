# M101 — Delivery-scoped DRS review window

## Implemented
- Uses the existing M100 credit authority and applies a configurable request window, matching the season profile's request-window value.
- Binds every request and evidence result to one delivery ID.
- Allows one review request per delivery, only from one of the two participating teams with remaining credits.
- Accepts a request at the exact deadline and rejects requests after it.
- Keeps a requested review open while evidence is resolved; the request deadline does not invalidate an already submitted review.
- Allows the next delivery window only after the prior window resolves or expires.

## Validation boundary
Six Unity EditMode tests cover deadline handling, participant eligibility, stale delivery evidence, duplicate requests, and delivery sequencing. The window service is ready for the live umpire/scene bridge. It does not generate ball-tracking evidence, pause the scene, or score a delivery; those connections remain follow-up work.
