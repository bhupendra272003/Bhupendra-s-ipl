# M107 — Unity 6 M33 HUD font compatibility

The generated match HUD creates text at runtime. Its text factory used the removed `Arial.ttf` built-in resource, which can leave HUD labels without a font in Unity 6. The factory now uses `LegacyRuntime.ttf`, matching the supported built-in font used by the scene builder.

A PlayMode regression invokes the HUD's text factory and requires a non-null Unity 6 font. The M107 workflow requires this test by name in addition to the existing EditMode and PlayMode gates.

This verifies font-resource resolution in Unity CI. It does not verify the full match HUD visually on Android hardware.