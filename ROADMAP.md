# B.L.A.S.T.E.R 2 — Roadmap

Goal: a public release on **Android** and **itch.io**, aiming for **summer 2027**. Free-time project, no hard deadline.

The game: a hero-based arcade shooter built around runs. Each run is endless and random. You clear waves, and every few waves you fight a random boss (one of 4), pick an upgrade from a choice of rewards, and jump through hyperdrive to a new random level. You chase a highscore, and your heroes (3, each with a super ability) level up and get stronger between runs.

Concrete tasks live in [TODO.md](TODO.md). This file says *what* each milestone is and *when it's done*.

**Who does what:** AI sessions write code, balancing data and tests. Petros playtests for game feel, reviews PRs and does anything in the Unity Editor (Inspector wiring, scenes, builds).

## Status

| Milestone | State | Rough target |
|---|---|---|
| M1 Playable core loop | **Now** | Jan 2027 |
| M2 Run structure and scoring | Next | Feb 2027 |
| M3 Content: enemies, bosses, levels | Next | Mar 2027 |
| M4 Heroes and progression | Later | Apr 2027 |
| M5 Polish: HUD, menus, audio, feel | Later | May 2027 |
| M6 Release on Android and itch.io | Later | Jun–Jul 2027 |

Targets are guesses to keep things moving, not promises. Move them when reality disagrees.

---

## M1 — Playable core loop (Now)

One hero plays one full loop, again and again, without anything breaking.

Most of this exists already: `WaveManager` runs waves and picks a random boss, `GameController` shows the reward choice after a boss (`IntermediateRewardManager`) and then starts the hyperdrive (`LevelManager.ActivateHyperdrive`) into a random level. M1 is about making that loop reliable and fixing the known bugs that sit on it.

**Done when:**
- [ ] With hero 1, Petros can play: waves → boss → pick 1 of 3 rewards → hyperdrive → new level → waves, at least 3 times in a row with no soft-lock, error or wrong state.
- [ ] Dying shows game over with the run's score, and "retry" starts a clean run.
- [ ] Known issues that touch the loop (see TODO M1) are fixed.
- [ ] It runs on PC (keyboard) and on an Android phone (touch).
- [ ] EditMode tests cover the wave/boss cadence and the reward pick.

## M2 — Run structure and scoring (Next)

Make each run feel like a roguelike run, with a score worth chasing.

**Done when:**
- [ ] Boss cadence and reward cadence are set in data (e.g. boss every N waves), not hard-coded.
- [ ] Bosses don't repeat until all 4 have appeared in a run.
- [ ] Rewards are run-only upgrade choices (fire rate, damage, shield…), stacking during the run and reset after it.
- [ ] Difficulty rises over a run on a curve that's in data and tested.
- [ ] Score, best score and run stats save locally and survive app restarts and updates.
- [ ] Petros has played 5+ runs and signed off that pacing feels right.

## M3 — Content: enemies, bosses, levels (Next)

Fill the game with the art that's already there.

**Done when:**
- [ ] 8–9 enemy types, each with distinct movement or attack, introduced gradually over a run.
- [ ] 4 bosses, each with its own attack pattern and at least 2 phases.
- [ ] Enough random level backdrops that a 20-wave run doesn't feel repetitive.
- [ ] Every enemy and boss is in data (`Enemy_SO`), pooled where it should be, and has a balancing pass from Petros.

## M4 — Heroes and progression (Later)

Three heroes that play differently and grow between runs.

**Done when:**
- [ ] 3 selectable heroes, each with its own super ability and stats.
- [ ] Each hero has its own level (XP from runs) that unlocks upgrade tiers.
- [ ] Permanent upgrades bought between runs with coins earned in runs.
- [ ] Hero select and upgrade screens work on PC and Android.
- [ ] Old saves still load (save version bumped and migrated where needed).

## M5 — Polish: HUD, menus, audio, feel (Later)

**Done when:**
- [ ] In-game HUD uses the chosen layout (one of the 5 options in the HUD mockups).
- [ ] Main menu, pause, settings (audio volume, controls), game over and results screens are complete.
- [ ] Every action has sound: shots, hits, explosions, pickups, boss warning, hyperdrive, UI.
- [ ] Game feel pass: hit flash, screen shake, slow-mo on boss kill, readable bullets.
- [ ] Holds a steady 60 fps on a mid-range Android phone during a boss fight.
- [ ] Debug keys and cheats are only in development builds.

## M6 — Release on Android and itch.io (Later)

**Done when:**
- [ ] Repeatable build steps (or a build script) for Android (AAB) and Windows.
- [ ] Android: Google Play store listing, icon, screenshots, privacy policy, closed test done.
- [ ] itch.io: page with Windows build (and APK, if wanted), screenshots, trailer or GIF.
- [ ] A release candidate played end to end by Petros on both platforms with no blocking bugs.
- [ ] Published.

---

## Assumptions (please confirm or correct)

- "Android" means **Google Play**, and itch.io gets a **Windows** build (maybe an APK too).
- **Monetization is undecided.** The repo has ads code (Unity Ads, EasyMobile, Google Play Games). The roadmap assumes no ads or IAP for launch; add them to M6 if wanted.
- **Quests and dialogue** (`QuestSystem`, transmissions) are kept but not extended. They're not in your feature list, so they may be cut later.
- **Story is cut**, as agreed earlier.
- Upgrade choices "every X waves" happen **after each boss** (that's how the code works today). If you want reward picks between bosses too, it's an M2 task.
- Milestone target months are my guesses from "finish by summer".
