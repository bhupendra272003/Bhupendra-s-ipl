# M19 — Awards, Impact Player and Stadium Foundation

## Player awards
- Player of the Match suggestion from match-level batting, bowling and fielding performance.
- Player of the Tournament and MVP suggestions from season aggregates.
- Emerging Player selection accepts a season-provided eligibility predicate; historic age/international caps are not assumed to be current.
- Manager/award-panel override is supported for match and season award selection.
- Player of the Match score combines runs, boundary impact, strike-rate contribution, wickets, dot balls, economy and fielding; manager/award-panel override remains available.
- Player of the Tournament uses season aggregate performance. MVP has a separate contribution-points model for fours, sixes, wickets, dot balls, catches, stumpings, run-outs and assists.
- Scoring is transparent and game-defined. It is not presented as an official IPL award formula.
- uGUI PlayerAwardsPanel displays Player of the Match, Player of the Tournament and MVP when supplied with the relevant ledger.

## Impact Player
- Season-configurable rule object with substitute count, one-use limit, entry deadline, reduced-overs minimum, overseas field limit and 11-batter limit.
- Validates nominated substitute membership, match participation, replaced-player lockout, substitution window and overseas eligibility.
- Tracks whether the incoming player may bat in the current innings or when their team next bats.
- Replaced player cannot return.
- The match coordinator still needs scene/UI integration and to apply the substitution at a dead-ball stoppage. For wicket/retirement windows, currentOverNumber is the 1-based over in progress; for EndOfOver, it is the over just completed. This milestone is a rules-service foundation, not a fully playable tactical substitution UI.
- Impact Player is kept separate from concussion replacement.

## IPL 2026 rules profile
IPLSeasonRuleProfile.CreateIpl2026() supplies a first-pass profile:
- 25-player squad, up to 8 overseas in squad, up to 4 in XI/on field.
- 2026 total salary cap INR 151 crore; match fee INR 7.5 lakh.
- Mega-auction retention settings from 2025–27 policy.
- 20 overs, six balls per over, four overs per bowler.
- Six-over Powerplay, two fielders outside during Powerplay and five afterwards.
- DRS unsuccessful-review allowance and request window.
- DLS and repeat-until-winner Super Over flags.
- Impact Player enabled for the 2025–27 regulation cycle.

The profile is a versioned starting point and must be checked against the selected official season circular before shipping. In particular, detailed Impact Player procedure is maintained separately from the 2026 match-playing-conditions PDF.

## Stadiums
- Offline catalogue has ten primary franchise grounds and three additional 2026 home venues (Guwahati, Dharamshala, Raipur).
- 2026 split home fixture counts are represented in the catalogue.
- Franchise branding now supports multiple homeGroundIds while retaining the original homeGroundId field for save compatibility; FranchiseService normalizes legacy single-ground saves.
- The procedural blockout builder can select a venue profile for stadium-specific seat accents, roof-canopy coverage, pavilion blocks and floodlight towers; the HPCA profile adds a distant mountain silhouette.
- The catalogue includes visual notes and references for future original stadium geometry. No third-party photo files, logos or sponsor assets have been copied into the repository.

## Tests authored
- Player of the Match selection and manager override.
- Player of the Tournament aggregation, including players who move between franchises.
- MVP category point calculation and Player of the Match override.
- Impact Player nomination, one-use lockout, overseas restriction, reduced-overs restriction and batting-limit checks.
- Ten primary stadiums, 2026 home assignments and RR alternate ground mapping.

## Scene setup (after Unity validation)
1. Add PlayerAwardsPanel to a match/tournament Canvas.
2. Assign the three uGUI Text fields.
3. At match end call PresentPlayerOfTheMatch(matchLedger, matchId).
4. At season end call PresentPlayerOfTheTournament(seasonLedger) and PresentMostValuablePlayer(seasonLedger).
5. Pass a season-wide ledger, not the current MatchFlowCoordinator ledger, for tournament awards.
6. Set CricketWorldBlockoutBuilder.stadiumId to a catalogue ID such as chepauk, wankhede, eden-gardens, hpca-dharamshala or raipur.

## Remaining limitations
- No Unity compile, EditMode execution, PlayMode run or Android validation has been performed.
- PlayerPerformanceLedger still needs durable season persistence and full two-innings tournament orchestration.
- MatchFlowCoordinator is a one-innings prototype; Player of the Match needs both teams' complete match stats before finalizing.
- Impact Player still needs a scene UI, match coordinator integration, active-XI/substitute roster binding, batting-count updates and full bowler quota integration.
- Stadium catalogue and blockout profiles are not photorealistic finished stadiums. Realistic stand architecture, camera positions, roofs, pavilions, crowds, lighting and pitch behaviour remain to be implemented and profiled.
- Official IPL team names, logos, kits, player likenesses, sponsor boards, photographs and broadcast graphics may require licensing. Use original/free assets until rights are cleared.
