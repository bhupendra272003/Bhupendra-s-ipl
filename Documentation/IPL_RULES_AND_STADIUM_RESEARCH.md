# IPL Rules, Features and Stadium Research

Research snapshot: 6 December 2026. The game must keep season policies data-driven; do not assume a 2026 setting applies to every historical or future season.

## Primary official references

1. IPL 2026 Match Playing Conditions (effective 1 March 2026): https://documents.iplt20.com/bcci/documents/1775736835406_TATA_IPL_2026_Match_Playing_Conditions.pdf
2. IPL Governing Council Player Regulations 2025–27: https://www.iplt20.com/news/article/ipl-governing-council-announces-tata-ipl-player-regulations-2025-27
3. IPL official venues directory: https://www.iplt20.com/venues
4. BCCI schedule announcement for IPL 2026 first phase and split home venues: https://www.iplt20.com/news/article/bcci-announces-schedule-for-first-phase-of-tata-ipl-2026
5. IPL 2026 match report showing Impact Player and strategic timeout use: https://www.iplt20.com/news/article/tata-ipl-2026-match-61-pbks-v-rcb-match-report

## Rules and policies to model

### Squad and auction
- The 2025–27 player-regulation cycle provides a maximum 25-player squad and no more than eight overseas players (the registered squad and match XI limits are separate).
- A starting XI has 11 players. The 2026 Match Playing Conditions allow a maximum of five nominated substitute fielders.
- No more than four overseas players may be in the starting XI or on the field at one time.
- The 2025–27 mega-auction regulation allows up to six retentions/RTMs, with a maximum five capped players and maximum two uncapped players. Treat this as a mega-auction rule, not a rule to apply to every mini-auction.
- Published total salary-cap figures for 2025, 2026 and 2027 are INR 146 crore, INR 151 crore and INR 157 crore respectively. The 2025 auction purse was INR 120 crore. Do not confuse the 2026 total salary cap with a 2026 auction purse.
- A match fee of INR 7.5 lakh per playing member, including the Impact Player, was introduced for the 2025–27 cycle.
- Overseas auction registration, player unavailability penalties and Indian capped/uncapped classification need their own versioned policy data.
- Trades, replacements, injury replacements and auction registration must be separate transactions with season-specific approval rules.

### Impact Player
- The IPL Governing Council confirmed continuation of the Impact Player regulation for the 2025–27 cycle.
- Model one Impact Player per team per match, chosen from the nominated substitutes; the replaced player takes no further part.
- Common published operating details include entry at innings start, end of an over, fall of a wicket or batter retirement, with the substitution deadline tied to the 14th over.
- Overseas eligibility must preserve the maximum-four overseas on-field rule; an overseas Impact Player is not allowed when the starting XI already uses the maximum four overseas players.
- Only 11 players may bat in an innings. If the replaced player has already batted, the incoming Impact Player must not become a twelfth batter.
- The published 2026 Match Playing Conditions PDF does not contain the detailed Impact Player procedure as a standalone clause. The 2025–27 player-regulation advisory confirms continuation, and the official 2026 match report confirms actual use. Therefore keep the detailed procedure in a separate season-versioned policy object and re-check the official season circular before release.
- Impact Player is distinct from a concussion replacement. Concussion replacement is a separate, like-for-like replacement requiring medical diagnosis and Match Referee approval under the 2026 playing conditions.

### Match rules and broadcast features
- Six valid balls per over; wides and no-balls do not count as legal deliveries.
- IPL 2026 Powerplay: first six overs in a full 20-over innings; at most two fielders outside the restriction area during Powerplay and five thereafter. Reduced-overs Powerplay is table-driven.
- No-ball is followed by a free hit; the next delivery remains a free hit if the free-hit delivery is also illegal.
- DRS includes player and umpire reviews. The 2026 playing conditions allow two unsuccessful player reviews per innings and set a 15-second request window; successful and Umpire's Call outcomes do not consume the unsuccessful-review allowance.
- Super Over is a six-ball innings, ends after two wickets, and repeated Super Overs continue until a winner is determined under the published conditions.
- DLS, rain interruptions, minimum overs, revised targets and NRR adjustments must use the season's official calculation rules, not a simple proportional formula.
- The 2026 conditions define umpire, third umpire, fourth umpire and Match Referee roles. Model review and adjudication decisions separately from the physics simulation.
- Strategic timeouts are part of the IPL match presentation and are visible in official 2026 match reports. Their duration/placement should be season-configurable and not hard-coded from an old season document.
- Toss, innings break, powerplay HUD, bowling changes, fielding restrictions, scorecard, partnerships, wagon wheel, Manhattan, fall of wickets, DRS replay, Super Over and post-match awards should be supported as staged presentation/gameplay systems.

### Tournament and awards
- Typical IPL season structure: league stage, top-four qualification, Qualifier 1, Eliminator, Qualifier 2 and Final. The season fixture generator must own the actual schedule and tie-break policy.
- Points table, net run rate, head-to-head or other tie-breakers must be versioned to the selected season.
- Player awards to support: Player of the Match, Player of the Tournament/MVP, Orange Cap, Purple Cap, Emerging Player, most sixes, best strike rate and fielding/catch awards.
- Official IPL award choices can include commentary-panel/public voting or official selection, rather than a single universal formula. IPL LEGENDS therefore uses a transparent performance suggestion and allows a manager/award-panel override.
- Orange/Purple Cap tie-breakers and Emerging Player eligibility are season-sensitive. Do not hard-code historic 2017 eligibility as a current rule.
- Fair Play is a team award based on umpire assessments of spirit, respect for opposition and respect for laws; it should be a separate team discipline ledger, not player performance points.

### Custom IPL LEGENDS policies
- PAK and BAN player restrictions are a custom game policy from the product requirements, not official IPL rules.
- Associate-country players are supported by the game and count as overseas unless a selected custom rule says otherwise.
- 5-over and 10-over quick matches are custom variants; official IPL season rules apply to the 20-over IPL mode only.

## 2026 franchise home venues

The official IPL venue directory identifies the ten primary home grounds. The BCCI 2026 schedule announcement confirms split home schedules for three teams.

| Franchise | Primary ground | 2026 additional home venue(s) |
|---|---|---|
| CSK | M. A. Chidambaram Stadium, Chennai | — |
| DC | Arun Jaitley Stadium, Delhi | — |
| GT | Narendra Modi Stadium, Ahmedabad | — |
| KKR | Eden Gardens, Kolkata | — |
| LSG | BRSABV Ekana Cricket Stadium, Lucknow | — |
| MI | Wankhede Stadium, Mumbai | — |
| PBKS | Maharaja Yadavindra Singh International Cricket Stadium, New Chandigarh/Mullanpur | HPCA Stadium, Dharamshala |
| RR | Sawai Mansingh Stadium, Jaipur | Barsapara / Dr. Bhupen Hazarika Cricket Stadium, Guwahati |
| RCB | M. Chinnaswamy Stadium, Bengaluru | Shaheed Veer Narayan Singh International Cricket Stadium, Raipur |
| SRH | Rajiv Gandhi International Cricket Stadium, Hyderabad | — |

2026 scheduled home split used in the catalogue:
- PBKS: Mullanpur 4, Dharamshala 3
- RR: Jaipur 4, Guwahati 3
- RCB: Bengaluru 5, Raipur 2
- Remaining primary home venues: 7 each

## Stadium visual reference review

These pages and images were reviewed for ground silhouette, stand arrangement, roof treatment and atmosphere. They are research references only. Do not package copyrighted photographs, franchise marks, sponsor boards or broadcast graphics as game assets without permission.

| Venue | Visual references and design cues |
|---|---|
| Chepauk | [ICC venue profile](https://www.icc-cricket.com/tournaments/mens-t20-world-cup-2026/venues/icc-men-s-t20-world-cup-2026-ma-chidambaram-stadium) — historic urban oval and yellow CSK seating identity |
| Wankhede | [Mumbai Indians official stadium page](https://www.mumbaiindians.com/stadium) — compact coastal-city bowl, pavilion ends and blue/white seating |
| Eden Gardens | [ICC venue profile](https://www.icc-cricket.com/tournaments/mens-t20-world-cup-2026/venues/eden-gardens-x3603) — historic grand oval, broad stands and strong crowd scale |
| Arun Jaitley | [ICC venue profile](https://www.icc-cricket.com/tournaments/mens-t20-world-cup-2026/venues/icc-men-s-t20-world-cup-2026-arun-jaitley-stadium) — historic compact city stadium and pavilion blocks |
| Narendra Modi | [ICC venue profile](https://www.icc-cricket.com/tournaments/mens-t20-world-cup-2026/venues/icc-men-s-t20-world-cup-2026-narendra-modi-stadium) — very large circular bowl, continuous roof ring and vast seating tiers |
| Ekana | [Official IPL venues directory](https://www.iplt20.com/venues) and visual search references — modern oval, roof canopy and contrasting red/blue seating |
| Mullanpur | [Official IPL venues directory](https://www.iplt20.com/venues) and visual search references — modern red/navy seating and open concourses |
| Sawai Mansingh | [Official IPL venues directory](https://www.iplt20.com/venues) and visual search references — Jaipur pink/blue identity and pavilion character |
| Chinnaswamy | [Official IPL venues directory](https://www.iplt20.com/venues) and visual search references — compact urban bowl and red/black night-match identity |
| Rajiv Gandhi Stadium | [ICC venue profile](https://www.icc-cricket.com/tournaments/cricketworldcup/venues/rajiv-gandhi-stadium) — broad oval and modern seating bowl |
| Barsapara | [Rajasthan Royals venue page](https://www.rajasthanroyals.com/latest-news/assam-cricket-association-aca-stadium-cricket-barsapara-t20-records-stats) — white canopy, multi-colour seating and Northeast setting |
| HPCA Dharamshala | [India Today visual reference](https://www.indiatoday.in/sports/ipl-2023/story/ipl-pbks-vs-dc-dharamsala-beautiful-cricket-ground-shikhar-dhawan-2380522-2023-05-17) — mountain skyline and colourful stands |
| Raipur | [Hari Bhoomi visual reference](https://www.haribhoomi.com/state-local/chhattisgarh/odi-match-raipur-tickets-available-starting-today-656147) — large modern oval, blue/teal/orange seat blocks |

## Visual implementation direction
- Keep real-world ground identity in the silhouette, roof coverage, seating palette, pavilion placement and environment—not copied logos or photo textures.
- Use low-poly/blockout first, then replace with original Blender meshes and free licensed materials.
- Venue configuration must control pitch dimensions, boundary dimensions, sight screens, camera anchors, roof style, seating palette, lighting and crowd density.
- Crowd, LED boards, ad boards and team-specific dressing are separate layers so licensed content can be swapped later.
