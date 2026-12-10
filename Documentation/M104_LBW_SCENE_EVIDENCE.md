# M104 — LBW scene evidence sensor

The generated M33 stadium scene now has a striker pad impact collider and a ball-attached evidence sensor. The sensor records the first pitch-surface bounce, bat contact, shot request and striker-pad impact for the active delivery. It combines those observations with the completed M33 delivery-legality resolver and projects the incoming path to the wicket plane.

M67 scene validation now requires the sensor's match, legality, pitch, bat, pad, wicket and input references. Nine PlayMode tests cover invalid or stale observations and wicket-plane projection.

**Tracking confidence remains zero by default.** The graybox path and collision calibration have not been verified, so M103 will return an inconclusive result for trajectory-dependent LBW decisions until a calibrated confidence value is explicitly configured. Known no-ball evidence can still overturn an LBW out call. No device or live scene playthrough has been performed in this change.
