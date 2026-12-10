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

The overlay uses the exact official artwork through Unity's Resources lookup, not a recreated crest.

## Required artwork import
Copy the official image supplied by the project owner into this exact Unity path:

`Assets/Resources/BCRGroupLogo.png`

The imported resource name must be `BCRGroupLogo` (Unity's Resources.Load name without extension). PNG or JPG is supported. Preserve the original artwork and its black-and-gold appearance; do not redraw, recolour, crop, or replace it with the earlier simplified crest.

**Asset status:** The branding runtime and all four display surfaces are committed. The attached binary image itself has not yet been committed to the repository through the available GitHub text-file workflow, so Unity currently displays a text fallback until the owner places the official image at the path above. Do not describe the art asset as embedded in the APK until that import and an Android build are verified.

## Verification boundary
- Source and Unity metadata committed.
- Unity Editor compilation, splash/transition timing, mobile safe-area review, scene-by-scene playthrough and APK packaging are still pending.
