# M105 — LBW review flow

The generated M33 match HUD now offers a time-limited review request after an LBW out call. The batting side may request one review; evidence is built from the active delivery scene sensor, passed to the LBW resolver, accounted by the innings review-credit service, then applied through the M102 scoring bridge. If no review arrives before the deadline, the original LBW out is submitted through the existing umpire path.

The scene sensor's trajectory confidence is still zero until physics calibration, so a tracking-based request resolves inconclusive and upholds the original decision. No-ball and wide exclusions are handled by the evidence resolver.
