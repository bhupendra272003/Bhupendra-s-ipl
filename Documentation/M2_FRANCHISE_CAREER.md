# M2 — Franchise & Career System

## Scope
M2 adds the first persistent management layer on top of M1:
- Independent local career slots.
- Franchise creation and acquisition metadata.
- Editable franchise identity: name, short name, city, colors, logo key, home ground and kit asset keys.
- Non-overlapping finance allocations for starting budget, player purse, available operating budget, staff salary commitment and operations reserve.
- Staff role and contract records.
- Transactional validation for staff hiring and release.
- Local JSON career files with per-slot backup recovery.

## Career modes
The career record stores the selected M1 `GameMode`:
- `FranchiseAuction`: franchise owner career; auction and squad building are later milestones.
- `DirectTournament`: direct tournament career; season roster and replacement logic are later milestones.

M2 does not yet implement the auction, roster, season simulation or match gameplay.

## Franchise setup validation
- Franchise name, short name, city, home ground ID and home ground name are required.
- Short name is limited to five characters.
- Team colors must be six-digit hex values in `#RRGGBB` format.
- Starting budget must be positive.
- Player purse and operations reserve cannot be negative or exceed the starting budget.
- Remaining operating budget is calculated as starting budget minus player purse minus operations reserve.
- Staff contract salary and duration must be positive.
- A unique staff role cannot be hired twice. Multiple assistant coaches/scouts are planned as numbered role slots in the staffing UI pass.

## Staff roles represented
CEO, director, team manager, head coach, assistant coach, batting coach, bowling coach, fielding coach, analyst, scout, physiotherapist, fitness trainer, team doctor, media manager and operations manager.

## Local storage
Each career is stored in its own `career_<32-char-guid>.json` file under:
`Application.persistentDataPath/IPL_LEGENDS/Careers`

A `.bak` copy is maintained before replacing an existing save. The career list scans both primary and backup files, and loading restores a validated backup when the primary file is corrupt. No network calls, cloud saves or account services are used.

## Known limitations
- JSON is an interim M2 format. SQLite, explicit schema migrations, atomic transaction semantics and robust corruption reporting are planned before production release.
- Asset keys are identifiers only; the logo, stadium and kit assets are not included yet.
- Currency amounts are generic integer units until the selected season's official franchise purse and game economy are configured.
- Career slot UI, franchise setup UI and staff management UI are not yet authored.
- This code has not been compiled or run in Unity Editor in this environment.
