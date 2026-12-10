# M100 — Decision review rules foundation

## Implemented
- A regulation innings owns separate, configurable review credits for its batting and bowling teams.
- A conclusive overturn changes Out to NotOut or NotOut to Out and retains the requesting team's credit.
- Confirmed evidence upholds the umpire decision and consumes one credit.
- Inconclusive evidence leaves the umpire decision in place and retains the credit.
- Teams outside the innings, exhausted credits, and invalid setup values are rejected.

The credit count is a constructor setting so the active competition profile remains the authority for its review allowance. The service is deterministic and offline.

## Boundaries
M100 adds the tested rules authority only. It does not fabricate ball-tracking evidence or claim scene/UI integration. The umpire and scene sensor bridge must provide a validated review resolution before calling this service. Wiring DRS controls, persistence across innings, Super Over policy, and Android play validation remain follow-up work.
