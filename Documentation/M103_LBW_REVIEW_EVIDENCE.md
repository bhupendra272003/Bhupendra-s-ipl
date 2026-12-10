# M103 — LBW review evidence

M103 resolves LBW reviews from delivery-scoped legality, batter contact and ball-tracking facts. It applies the pitch location, impact location, shot offered, bat contact, and projected wicket path checks. A known no-ball overturns an LBW out call. Missing tracking or confidence below 0.80 returns an inconclusive result rather than guessing.

The resolver rejects stale delivery IDs, the wrong active striker, unknown delivery legality, and dismissal types other than LBW. It produces the `ReviewEvidenceResolution` value consumed by the M101 review window. It does not yet collect these facts from ball physics or handle reviews for catches, run-outs, bowled, stumped, or hit wicket.