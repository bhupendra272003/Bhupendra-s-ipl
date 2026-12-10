# M106 — LBW review for an on-field Not Out call

The generated M33 umpire HUD now offers a provisional **LBW NOT OUT • REVIEW** action. It opens the M101 delivery-scoped window for the bowling team. If that side requests within the deadline, the captured M104 evidence is resolved by the M103 rules and the M102 bridge applies the final Not Out or LBW Out result.

If the request window expires, the original Not Out is recorded as a dot ball. This challenge is unavailable when the delivery evidence identifies a no-ball or wide, since LBW dismissal cannot result from those calls.

The sensor's tracking confidence remains uncalibrated and defaults to zero. Tracking-based requests therefore remain inconclusive until graybox physics is calibrated; the no-ball/wide and other decisive rule checks remain available.

## Validation

M106 CI runs the Unity EditMode and PlayMode suites and requires the bowling-team Not Out review regression by test name.