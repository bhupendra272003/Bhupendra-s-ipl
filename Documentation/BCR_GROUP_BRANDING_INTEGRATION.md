# BCR Group branding integration

## Identity
- Parent company: **BCR GROUP**
- Studio label: **BCR STUDIOS**
- Game: **IPL LEGENDS**
- Established line: **SINCE 2026**
- Creator credit: **Bhupendra Singh Deora**
- Family acknowledgement: **Chandan Singh Deora** and **Rekha Kunwar**

## Runtime placements
`BCRBrandingOverlay` is installed before the first scene and persists across scene loads:
1. Startup splash: BCR Group crest, BCR Studios presents, IPL LEGENDS.
2. Scene transition/loading card: BCR Group identity and loading label.
3. Front-end and match scenes: compact BCR Group crest and studio/game label.
4. Credits panel: creator credit and family acknowledgement.

The overlay loads the official artwork with `Resources.Load<Texture2D>("BCRGroupLogo")`.

## Official artwork — verified in repository
The exact official BCR Group artwork is already committed at both paths:
- `Assets/Resources/BCRGroupLogo.png` — Unity Resources asset used by the runtime overlay.
- `bcr logo.png` — canonical repository copy.

At the M99 audit, GitHub reported both paths with the same Git blob SHA (`8fe548013f398a927e7578c1e7a25607d09b37aa`) and size (2,850,951 bytes). The previous note claiming the PNG was missing was stale and has been corrected.

Do not redraw, recolour, crop, or replace the official black-and-gold artwork.

## Regression coverage
`BCRBrandingAssetTests` verifies:
1. The Resources PNG exists and imports as a non-empty Unity Texture2D.
2. `Resources.Load<Texture2D>("BCRGroupLogo")` resolves the image.
3. The Resources copy remains byte-identical to the canonical `bcr logo.png`.

M99 adds an isolated Unity EditMode workflow that requires these tests to be discovered and pass.

## Verification boundary
- Repository presence, file identity, and Unity asset-load behavior have automated checks.
- The branding overlay's visual timing, safe-area layout, scene-by-scene appearance, launcher icon configuration, and final APK packaging still require Unity/device verification.
