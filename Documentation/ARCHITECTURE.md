# Architecture — M1

## Guiding principles
1. **Offline-first:** required content ships in the app; career data stays on-device.
2. **One rules engine:** human input, AI decisions and fast simulation use the same validation services.
3. **Domain independent of presentation:** franchise, player, auction, match and tournament rules do not depend on Unity scene objects.
4. **Event-led match model:** deliveries and match events are the source of truth; scorecards, commentary and statistics are derived views.
5. **Versioned content and saves:** rulesets and save schemas carry explicit versions and migration paths.

## Planned layers
- Core: IDs, enums, configuration, results and domain events.
- Rules: rulesets, eligibility, bowling quotas and innings validation.
- Players: identity, country, role, attributes, form, fatigue, fitness and contracts.
- Franchise: identity, ownership, finances, stadium, kits and staff.
- Auction: player pool, order, bids, purse validation and AI bidding.
- Cricket: innings, deliveries, batter/bowler/fielding actions, score and dismissal resolution.
- AI: tactical decisions based on attributes, form, fatigue, pitch, weather and match state.
- Tournament: fixtures, standings, points, NRR, playoffs and awards.
- Presentation: scenes, cameras, animation, audio, UI and stadium rendering.
- Persistence: local profiles, SQLite career database, migrations and backup/recovery.

## M1 boundary
M1 implements shared domain types, configurable ruleset data, bowling quota enforcement, country eligibility, local JSON profile persistence with backup recovery, bootstrap and navigation. It does not yet implement auction, tournament, 3D match or production career database.

## Target match pipeline
`Player Input / AI Decision → Action Validation → Cricket Resolution → Ball Physics → Rules Validation → Canonical Match Event → Scoreboard / Commentary / Statistics / Save`

Physics and animation may suggest outcomes, but deterministic cricket resolution owns the authoritative result.

## Android target
Unity 6 LTS + URP, Android ARM64, IL2CPP release, Input System, scalable quality tiers, baked lighting, LODs, instancing, compressed textures and pooling. No runtime network permission or online dependency without explicit product change.