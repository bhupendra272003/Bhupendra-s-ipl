# M114 — Impact Player batting eligibility across innings

The match-owned Impact Player team states now track authoritative batting participants. Match setup records both openers, and MatchFlowCoordinator records each replacement batter when the player enters. The chase transition clears only the chasing team's current-innings batter history before registering its two openers; match-level substitute usage and replacement history remain intact.

ImpactPlayerSubstitutionService can distinguish an unused batter from one who already appeared when evaluating a substitution. Two EditMode regressions verify live batter tracking and the second-innings reset. The Unity workflow requires both tests.

Unity CI and physical Android validation remain outstanding until the feature PR runs.
