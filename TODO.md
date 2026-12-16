# TODO

Small, concrete tasks, grouped by milestone from [ROADMAP.md](ROADMAP.md). One task ≈ one small PR into `dev`.

**Owner tags:** `AI` = an AI session can do it alone (code, data, tests). `Petros` = needs Petros (playtest, Editor wiring, review, decision). `AI+Petros` = AI writes it, Petros wires or checks it in the Editor.

**How to use this file:** pick the top open task of the current milestone. When a PR lands, tick the box and add the PR number, e.g. `- [x] ... (#123)`. New bugs or ideas go at the bottom of the right milestone, or under Inbox if unsure.

---

## M1 — Playable core loop (Now)

### Loop correctness
- [ ] `AI` Fix boss cadence: `WaveManager.NewWave` sets `HasBoss` every 2 waves (`Wave % 2`), ignoring `BossEveryWave`. Use `BossEveryWave` only, and add an EditMode test for "boss on wave N, 2N…".
- [ ] `AI` `WaveManager.NewWave` publishes the `SURVIVE` quest event twice. Publish once.
- [ ] `AI` `GameController.Update` in `SPAWN_PLAYER` calls `waveManager.SetLevel(1)` every frame. Call it once on enter.
- [ ] `AI` After `BossDefeated` → reward → hyperdrive, check the wave state is reset (`WaitingForStart`, timer, `HasBoss`). Add a test for the state sequence if it can be split out of the MonoBehaviour.
- [ ] `AI` `IntermediateRewardManager`: pick 3 distinct random rewards from `RewardTypeEnum` and apply the chosen one. Pull the pick/apply logic into a plain class with tests.
- [ ] `AI` Game over → results → retry: make sure a retry resets run state (wave, difficulty, score, run upgrades, player health).
- [ ] `Petros` Playtest: 3 full loops with hero 1 on PC. Note anything that soft-locks, looks wrong or feels off, as new tasks below.

### Known bugs on the loop (from CLAUDE.md)
- [ ] `AI` `PlayerShip.OnHealthValueChanged` treats healing as a hit.
- [ ] `AI` `GameController.PlayerShip_OnShipHit` sets `IsUnharmed = true` (should be false).
- [ ] `AI` `HealthComponent.TakeDamage` plays the hit sound twice; `Setup(..., hasShield)` ignores `hasShield`.
- [ ] `AI` `Enemy.Enter()` publishes an `EnemyEvent` every frame while entering.
- [ ] `AI` `DialogueManager.ShowDialogue` indexes the dictionary before `TryGetValue`.
- [ ] `AI` Pause sets `Time.fixedDeltaTime = 0`. Pause with `timeScale` only.
- [ ] `AI` Touch over UI also fires (`IsPointerOverGameObject()` without finger id).
- [ ] `AI` Wrap `EnemySpawner` debug keys (F1) in `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.

### Platform check
- [ ] `Petros` Play one loop on an Android phone (touch). Report controls or performance problems.

## M2 — Run structure and scoring (Next)

- [ ] `AI` Move cadence settings (boss every N waves, reward after boss, waves per level) into a `RunConfig` ScriptableObject. Petros sets values in the Inspector.
- [ ] `AI` Boss picker that doesn't repeat until all 4 have appeared in a run ("shuffle bag"), with tests.
- [ ] `AI` Run-only upgrades: a `RunUpgrades` class (stacking, reset on new run), applied on top of permanent stats in `PlayerShip.SetStats`. Tests for stacking and reset.
- [ ] `AI` Reward pool in data: each reward is an asset (name, icon, effect, max stacks, weight).
- [ ] `AI+Petros` Reward choice UI shows name, icon and current stack. Petros wires the prefab.
- [ ] `AI` Difficulty curve in data (enemy HP/damage/spawn rate by wave), with a test that it's monotonic.
- [ ] `AI` Fix `PlayerStatsData`: `UpdateKills`/`UpdateBounty` overwrite instead of add, `UpdateHighScore` doesn't compare, `AddCurrency` also adds to `CoinSpend`. Tests for each.
- [ ] `AI` Save best score and best wave per hero. Save version bump only if a field's meaning changes.
- [ ] `AI` Results screen data: score, wave reached, kills, coins, new best flag.
- [ ] `Petros` Play 5 runs, judge pacing (how often bosses/rewards come, how fast it gets hard). Write notes for a balancing pass.
- [ ] `AI` Balancing pass from Petros's notes (data only).

## M3 — Content: enemies, bosses, levels (Next)

8 enemy assets (`GameData/Ship/Enemy1–8`) and 4 boss assets (`BossEnemy1–4`) already exist.
- [ ] `AI` Audit: for each enemy and boss asset, list prefab, movement type, weapon, whether it spawns in a run today. Output a table in the PR.
- [ ] `Petros` From the audit, decide the final 8–9 enemy list and what each should do.
- [ ] `AI` One PR per missing or broken enemy behaviour (use skill `add-enemy`).
- [ ] `AI` Introduce enemy types gradually over a run (unlock by wave, in data).
- [ ] `AI` One PR per boss: attack pattern with 2+ phases, driven by data.
- [ ] `AI` `ItemMagnet` fix: release loop inside collider loop, per-frame allocations, magnet power/distance swapped in `PlayerShip.SetStats`.
- [ ] `AI` `LaizerWeaponSystem` calls `GetComponent` on a struct. Fix.
- [ ] `Petros` Level backdrops: check `LevelManager.ListOfLevels` has enough variety; add more from existing art if needed.
- [ ] `Petros` Balancing pass per enemy and boss.

## M4 — Heroes and progression (Later)

- [ ] `AI` Audit the 3 player ships (`PlayerShip1–3`) and the 4 special attacks (laser, rapid fire, rockets, turrets): which is wired to which ship.
- [ ] `Petros` Decide each hero's super and stat identity.
- [ ] `AI` Per-hero XP and level (in save data), XP granted at end of run. Tests.
- [ ] `AI` Hero level unlocks upgrade tiers. Tests.
- [ ] `AI` Permanent upgrade shop per hero, using existing `UpgradeData` assets.
- [ ] `AI+Petros` Hero select screen in `Main`, PC and touch.
- [ ] `AI` Save migration test: an old `save.json` loads with the new hero fields.

## M5 — Polish: HUD, menus, audio, feel (Later)

- [ ] `Petros` Pick one of the 5 HUD layout options (mockups in project files `hud-options/`).
- [ ] `AI+Petros` Build the chosen HUD.
- [ ] `AI+Petros` Pause, settings (music/SFX volume, controls), game over and results screens.
- [ ] `AI` Audio audit: list every gameplay event with no sound. Petros supplies or picks clips.
- [ ] `AI` Feel: hit flash, screen shake, boss-kill slow-mo, all tunable in data.
- [ ] `AI` Perf pass on hot paths (projectiles, enemies, HUD): no per-frame allocations. Petros profiles on a phone.
- [ ] `AI` Struct events instead of class events (removes allocation per publish).
- [ ] `AI` Add `.asmdef`s (Runtime, Editor, Tests). First replace `CodeMonkey.Utils` in `WarningSignUI`.

## M6 — Release on Android and itch.io (Later)

- [ ] `Petros` Decide: ads or IAP at launch, or none.
- [ ] `AI` Build script (Editor menu or CLI) for Android AAB and Windows.
- [ ] `Petros` Google Play: developer account, store listing, icon, screenshots, privacy policy, closed test.
- [ ] `Petros` itch.io page: builds, screenshots, GIF.
- [ ] `AI` Release checklist doc: version bump, debug off, build, smoke test.
- [ ] `Petros` Release candidate playthrough on both platforms.

---

## Inbox

Unsorted ideas and bugs. Move them into a milestone when triaged.

- [ ] `Petros` Merge or close PR #111 (Game vision section in CLAUDE.md), still open.
- [ ] `Petros` Keep or cut quests and transmissions/dialogue?
- [ ] `AI` Replace string-id lookups (audio clips etc.) with ScriptableObject references.
