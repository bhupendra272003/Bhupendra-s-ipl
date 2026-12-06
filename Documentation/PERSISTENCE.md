# Offline Persistence

## M1
M1 stores a small local profile as JSON under `Application.persistentDataPath/IPL_LEGENDS`. It writes a temporary file, preserves a backup of the previous profile and attempts backup recovery if the main profile is corrupt. Save schema version is explicit.

## Next persistence milestone
Use SQLite for dynamic career state and JSON for packaged static content. Database operations must be transactional. Add schema migrations, save metadata, integrity checks, backup rotation and recovery before long-running careers ship.

Planned tables: `careers`, `franchises`, `teams`, `players`, `player_contracts`, `staff`, `staff_contracts`, `auctions`, `auction_lots`, `auction_bids`, `stadiums`, `jerseys`, `tournaments`, `fixtures`, `matches`, `innings`, `deliveries`, `player_match_stats`, `standings`, `save_metadata`.

Never require sign-in or a service to load/continue a career. No career-critical data may exist only in memory or on a server.