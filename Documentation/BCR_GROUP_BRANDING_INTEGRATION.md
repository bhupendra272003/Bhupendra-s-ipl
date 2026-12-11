# BCR Group branding integration

## Identity
- Parent company: **BCR GROUP**
- Studio label: **BCR STUDIOS**
- Game: **BHUPENDRA IPL LEGENDS**
- Established line: **SINCE 2026**
- Creator credit: **Bhupendra Singh Deora**
- Family acknowledgement: **Chandan Singh Deora** and **Rekha Kunwar**

## Runtime placements
`BCRBrandingOverlay` is installed before the first scene and persists across scene loads:
1. Startup splash: BCR Group crest, BCR Studios presents, BHUPENDRA IPL LEGENDS.
2. Scene transition/loading card: BCR Group identity and loading label.
3. Front-end and match scenes: compact BCR Group crest and studio/game label.
4. Credits panel: creator credit and family acknowledgement.
5. Every generated player jersey: official BCR crest patch and readable BCR GROUP chest sponsor.
6. Every generated venue: four BCR GROUP official sponsor boards around the field, using the exact crest artwork.

The overlay uses the exact official artwork through Unity's Resources lookup, not a recreated crest.

## Required artwork import
Copy the official image supplied by the project owner into this exact Unity path:

`Assets/Resources/BCRGroupLogo.png`

The imported resource name must be `BCRGroupLogo` (Unity's Resources.Load name without extension). PNG or JPG is supported. Preserve the original artwork and its black-and-gold appearance; do not redraw, recolour, crop, or replace it with the earlier simplified crest.

**Asset status:** The exact official crest is committed at `Assets/Resources/BCRGroupLogo.png`, with Unity import metadata. Runtime sponsor branding loads this asset offline through `Resources.Load<Texture2D>("BCRGroupLogo")`. The root-level `bcr logo.png` remains preserved as the original source copy. APK inclusion still requires a successful Android build and package inspection.

## Verification boundary
- Source and Unity metadata committed.
- Unity Editor compilation, splash/transition timing, mobile safe-area review, scene-by-scene playthrough and APK packaging are still pending.
