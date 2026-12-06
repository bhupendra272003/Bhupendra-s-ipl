# M17 — Player Ecosystem Foundation

## Scope
Creates the data layer required by Franchise Owner/Auction and Direct Tournament modes. This milestone is a reusable player schema and registration validator, not a complete player database or auction.

## Player profile
- Stable player ID, display name, country code/name, age, primary role, batting hand and bowling style.
- Batting, technique, power, timing, running, bowling, pace, swing, spin, accuracy, fielding, catching, wicketkeeping, temperament and leadership attributes.
- Fitness, fatigue, form, morale, injury state and recovery days.
- Franchise contract ID, salary, seasons remaining and contract status.
- Optional secondary-role metadata.

## Rules and validation
- Attribute and condition values are clamped to 0–100.
- Role-weighted overall rating is calculated transparently from underlying attributes; the underlying values remain available to match simulation.
- Squad validator accepts selected-season squad and overseas limits as parameters.
- Associate-country players remain eligible and count as overseas when their country differs from the domestic country.
- Pakistan and Bangladesh remain blocked under the game's custom policy, not as a claim about official IPL regulations.
- Duplicate IDs, missing identity fields, invalid ages, invalid country codes, squad size and overseas count are validated.

## Not included yet
- Historical/current real-player database and verified ratings.
- Player progression, training, scouting, injury simulation and staff effects.
- Auction bidding and player acquisition transactions.
- Save-file migration and career-roster persistence integration.
- Season-specific official rules data.

## Validation
Seven EditMode tests are provided. Unity compilation and Test Runner execution have not yet been run.
