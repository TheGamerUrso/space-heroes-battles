# B.L.A.S.T.E.R 2 — guide for AI coding agents

3D top-down space shooter for Android and PC (`com.thegamerurso.blaster2`), by TheGamerUrso.
The player flies a ship, fights enemy waves and bosses, picks up items, earns XP and coins, and buys upgrades between levels.

## Start here: roadmap and TODO

- Read [ROADMAP.md](ROADMAP.md) (milestones, exit criteria, assumptions) and [TODO.md](TODO.md) (small tasks per milestone, tagged `AI` / `Petros` / `AI+Petros`) before starting work.
- If asked "what next?", pick the top open `AI` task of the current milestone.
- When your PR lands a task, tick it in TODO.md in the same PR with the PR number. Add bugs or follow-ups you find as new tasks. When a milestone's exit criteria are met, update the Status table in ROADMAP.md.
- When you fix an item from **Known issues** below, remove it there too.

## Project facts

| | |
|---|---|
| Unity | **6000.6.x** (exact version in `ProjectSettings/ProjectVersion.txt`, 6000.6.11f1 at time of writing). Do not change the version unless asked. |
| Render pipeline | URP 17 (`com.unity.render-pipelines.universal`) |
| Target | Android, IL2CPP. A Windows PC build is planned (possibly first), so new code must work on both (see Hard rules). |
| Input | Legacy Input Manager (`activeInputHandler: 0`). `UnityEngine.Input`, not the Input System package. |
| Tweening | PrimeTween (`Packages/com.kyrylokuzyk.primetween.tgz`, also `Assets/Plugins/PrimeTween`) |
| Camera | Cinemachine (`com.unity.cinemachine`) |
| UI | uGUI + TextMesh Pro |
| Assemblies | Game code has no `.asmdef`, so it all compiles into `Assembly-CSharp`. Editor scripts go in an `Editor` folder. |
| Active branch | `dev`. `master` is an old 2019-era version and is not the current game. `release/*` are shipped versions. |

## Folder layout

```
Assets/
  Blaster2/                 ← all first-party game content lives here
    Scripts/
      Core/                 bootstrap, service locator, event bus, managers, interfaces, events, enums
        Managers/           Audio, Camera, Event, Game, Level, Wave, Pool, Effect, Dialogue, Debug...
        Services/           GameContext (service locator), ServiceComponent<T>, extra service interfaces
        Interfaces/         IAudioService, IDataService, IDamagable, ITargetable...
        Events/             one plain class per event (e.g. EnemyHitEvent, ItemPickedUpEvent)
      Ship/                 Player, Enemies (+EnemySpawner), Boss, Movement, Weapons (+Projectiles, SpecialAttacks), Health
      Items/                pickups and their effects
      UI/                   HUD, menus, dialogs, health bars, quests, rewards, upgrades
      Scriptable/           ScriptableObject definitions (Ship_SO, Enemy_SO, Player_SO, Weapon_SO, Item_SO, PoolDatabase)
      Data/                 save data and settings classes
      Environtment/         backgrounds, asteroids, clouds, lava (folder name is misspelled, keep it)
      Utilities/            small helper components
    GameData/               ScriptableObject assets (ships, items, upgrades)
    ScriptableObjects/      EventBus.asset
    Prefabs/                Ships, Systems, UI, Items, Effects, Environtment
    _Scenes/                boot, Intro, Main, Game (+ lighting/post-FX data per level)
    Sandbox/                experiments and old scripts. Not part of the shipped game.
  Resources/_Game.prefab    persistent core prefab, holds all the service managers
  Editor/Scripts/           custom inspectors (e.g. DebugManagerEditor)
  Plugins/PrimeTween/       third-party, do not edit
  ThirdParty/               bought or free asset packs, do not edit
  TextMesh Pro/             Unity package content, do not edit
Packages/                   manifest.json, packages-lock.json, local PrimeTween tarball
ProjectSettings/            Unity settings (YAML)
```

Scenes in the build, in order: `boot`, `Intro`, `Main` (menus, ship select, upgrades, level select), `Game` (gameplay).

## Architecture

**Bootstrap.** `Core/GameBootstrapper.cs` runs before the first scene loads (`RuntimeInitializeOnLoadMethod`) and instantiates `Resources/_Game.prefab` with `DontDestroyOnLoad`. So you can press Play in any scene. New global managers belong on `_Game.prefab`.

**Services (preferred).** `GameContext` is a static, typed service locator.
- A manager implements an interface from `Core/Interfaces` or `Core/Services` and derives from `ServiceComponent<TInterface>`, which registers it in `Awake` and unregisters it in `OnDestroy`.
- Consumers fetch it once, usually in `Start`/`OnEnable`, and cache it: `audioService = GameContext.Get<IAudioService>();`
- Registered services include `IAppService` (GameManager: game state, pause), `IEventService` (EventManager), `IAudioService`, `ICameraService`, `IDataService` (PersistantData), `ILoadingService` (LoadingController), `IGUIService` (GuiManager), `INotificationService`, `IQuestService` (QuestSystem), `IUpgradesService` (UpgradeManager). `grep -rn ": ServiceComponent<" Assets/Blaster2/Scripts` lists them all.

**Events.** `EventManager` (`IEventService`) wraps the `EventBus` ScriptableObject asset. Events are plain classes in `Core/Events`, keyed by type.
```csharp
eventService.Subscribe<EnemyHitEvent>(OnEnemyHit);    // in OnEnable/Start
eventService.Unsubscribe<EnemyHitEvent>(OnEnemyHit);  // always, in OnDisable/OnDestroy
eventService.Publish(new EnemyHitEvent { enemy = this, Hits = 1 });
```

**Singletons (legacy).** `MonoSingleton<T>` and `Utilities/Singleton.cs` are still used by `SceneLoader`, `PoolManager` and `Waypoints`. Don't add new singletons. Make a service instead.

**Gameplay loop.** `WaveManager` drives `GameplayLoopState` (pre-wave delay → spawning → wait for clear → boss wave → boss defeated). `LevelManager` and `Ship/Enemies/EnemySpawner` handle spawning. Projectiles, explosions, items and floating text are pooled through `PoolManager` (`PoolGameObjectType` enum + `PoolDatabase` asset). Don't `Instantiate`/`Destroy` things that have a pool type: get them from the pool and deactivate them to return them.

**Data.** Ship, enemy, weapon and item stats live in ScriptableObjects (`Scriptable/*_SO.cs`, assets in `GameData/`). Tune values there, not in code. The save is one JSON file, `save.json` in `Application.persistentDataPath`, written by `SaveSystem` (JsonUtility, with a `version` field) and owned by `PersistantData` (`IDataService`). It saves on app pause, quit, scene change and after buying an upgrade. `PlayerData.AfterLoad` repairs older saves (missing sections, new ships, new upgrade types). Adding a field is safe. Renaming or removing a saved field, or changing its meaning, needs a `SaveSystem.CurrentVersion` bump and a step in `SaveSystem.Migrate`, so call that out. Upgrade levels live in `PlayerShipData.Upgrades[(int)UpgradeTypeEnum]`. Never use `BinaryFormatter`.

## Hard rules

Break one of these and the game breaks somewhere the Editor won't show you. Each has a reason; if a task seems to need breaking one, ask first.

1. **No editor-only code in runtime scripts.** No `UnityEditor`, `NUnit` or `*.Editor` namespace outside `#if UNITY_EDITOR` or an `Editor` folder. The Editor compiles fine, the Android/PC player build doesn't. `RuntimeScriptsEditorUsageTests` checks it. Delete IDE auto-imports you didn't mean to add.
2. **No `BinaryFormatter`, no `File.ReadAllText` on `StreamingAssets`.** Saves are JSON via `SaveSystem` (see Data). StreamingAssets is inside the APK on Android and can't be read with `File`. Use ScriptableObjects for tuning data.
3. **Don't break saves.** Adding a field to `PlayerData` (or anything under it) is safe. Renaming, removing or changing the meaning of one needs a `SaveSystem.CurrentVersion` bump and a migration step.
4. **Never reorder or remove values of a serialized enum** (`PoolGameObjectType`, `UpgradeTypeEnum`, `QuestTypeEnum`...). Prefabs, assets and saves store them as ints. Append only.
5. **No new singletons, no `FindObjectOfType` in gameplay code.** Register a service on `_Game.prefab` (skill `add-service`) or publish an event (skill `add-game-event`).
6. **Pooled objects stay pooled.** Anything with a `PoolGameObjectType` comes from `PoolManager` and is returned by deactivating it. Never `Instantiate`/`Destroy` it.
7. **Every `Subscribe` has an `Unsubscribe`** in the matching `OnDisable`/`OnDestroy`. Same for C# `event +=` / `-=`.
8. **No per-frame allocations on hot paths** (enemies, projectiles, HUD): no `new` of events or lists, LINQ, string building, `GetComponent`, `Camera.main` in `Update`. Publish events on state changes, not every frame.
9. **Input must work on PC and Android.** Don't add touch-only or mouse-only controls. Read input through one place (`PlayerController`) so keyboard/gamepad and touch can both drive it. Platform-specific code goes behind `#if UNITY_ANDROID` / `UNITY_STANDALONE` with a working path for the other.
10. **Debug cheats only in debug builds.** Wrap debug keys and cheat buttons in `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
11. **Say what you couldn't verify.** Cloud agents have no Unity. Never claim a change compiles or works unless the tests or a build ran.

## Code map

Where to look first for common tasks.

| Task | Start here |
|---|---|
| Game flow, scoring, XP during a run | `Core/GameController.cs` (scene state `GameState`), `Core/Managers/GameManager.cs` (app state, pause). Two different state machines with similar names. |
| Waves, bosses, when a wave ends | `Core/Managers/WaveManager.cs` (`GameplayLoopState`), `Core/WaveEnemyTracker.cs`, `Ship/Enemies/EnemySpawner.cs` |
| Player ship stats and upgrades applied | `Ship/Player/PlayerShip.cs` (`SetStats`), `Data/PlayerShipData.cs` |
| Input and controls | `Ship/Player/PlayerController.cs` |
| Enemies | `Ship/Enemies/Enemy.cs`, `Ship/Movement/*EnemyMovement.cs`, data in `Scriptable/Enemy_SO.cs` (skill `add-enemy`) |
| Weapons and projectiles | `Ship/Weapons/`, pool types in `Core/Enums` + `PoolDatabase` asset |
| Save data and settings | `Core/PersistantData.cs`, `Core/SaveSystem.cs`, `Data/PlayerData.cs` |
| Upgrade shop | `UI/Upgrades/UpgradeManager.cs`, `UI/Upgrade.cs`, `UI/Main/UpgradeElement.cs`, assets `UpgradeData` |
| Quests | `UI/QuestSystem.cs`, `Data/QuestData.cs`, `Core/QuestProgressTracker.cs` |
| HUD and menus | `UI/Game/GuiManager.cs`, `UI/Main/MainMenuManager.cs` |
| Audio | `Core/Managers/AudioManager.cs` (clips by string id) |
| Scene loading | `Core/SceneLoader.cs`, `Core/LoadingController.cs` |

## Known issues

Found in the Dec 2026 code review and not fixed yet. Fix them in their own small PR, not as a side effect of other work.

- Touch over UI also fires: `PlayerController.IsMouseOverUI` calls `IsPointerOverGameObject()` without a finger id.
- `PlayerShip.OnHealthValueChanged` treats healing as a hit (weapon downgrade, alarm).
- `PlayerStatsData.UpdateKills`/`UpdateBounty` overwrite instead of add; `UpdateHighScore` doesn't compare. `AddCurrency` also adds to `CoinSpend`.
- `GameController.PlayerShip_OnShipHit` sets `IsUnharmed = true`.
- `LaizerWeaponSystem` calls `GetComponent<PlayerShipElement>()` on a struct.
- `GameController.Update` in `SPAWN_PLAYER` calls `waveManager.SetLevel(1)` every frame, overriding the saved level.
- `HealthComponent.TakeDamage` plays the hit sound twice; `Setup(..., hasShield)` ignores `hasShield`.
- `ItemMagnet` release loop is inside the collider loop and allocates every frame. Magnet power and distance read each other's upgrade in `PlayerShip.SetStats`.
- `Enemy.Enter()` publishes an `EnemyEvent` every frame while entering.
- `DialogueManager.ShowDialogue` indexes the dictionary before `TryGetValue`.
- Pause sets `Time.fixedDeltaTime = 0`.
- Debug keys (F1 spawns enemies) in `EnemySpawner.Update` ship in release builds.
- Many scripts are unused (unused UI, movement types, `DiscussionManager`, story scripts). Confirm with Petros before deleting more.
- Events are classes (allocate per publish) and data is looked up by string ids. Planned: struct events, ScriptableObject references instead of strings.
- No `.asmdef` yet. Planned: Runtime, Editor and Tests assemblies. `WarningSignUI` uses `CodeMonkey.Utils` from `ThirdParty`, which blocks a runtime asmdef until that use is replaced.

## Coding conventions

Follow the style of the surrounding file. In particular:
- `[SerializeField] private` fields with `[Header]`/`[Tooltip]`, not public fields, for new code.
- Methods are separated by a `//====...` comment line, as in `Core/`.
- New core code goes in `namespace TheGamerUrso.Core` (UI: `TheGamerUrso.UI`). Much older code is in the global namespace. Don't move it unless asked.
- Log with a type prefix: `Debug.Log($"[{nameof(MyClass)}] ...")`.
- Use PrimeTween for tweens, not coroutines that lerp by hand. DOTween is not installed (`Resources/DOTweenSettings.asset` is a leftover).
- No allocations in `Update` on hot paths (projectiles, enemies): cache components, no LINQ, no `GetComponent` per frame.
- Existing misspellings (`Environtment`, `Laizer`, `Destory`, `PersistantData`, `ammount`) are referenced by scenes and prefabs. Renaming a `MonoBehaviour` class or its file breaks those references, so don't rename them unless asked.

## Rules for editing a Unity project

- **Never edit or delete `.meta` files by hand**, and never change a `guid`. Every asset needs its `.meta`. When you add a script, Unity creates its `.meta` on import. When you move or rename an asset, move its `.meta` with it.
- **Don't hand-edit `.unity`, `.prefab`, `.asset`, `.mat`, `.controller` YAML** unless the change is tiny and you are sure of it. Prefer doing it in the Editor (see below), or tell Petros which component and field to set in the Inspector.
- Changing a serialized field's name loses its Inspector value in every scene and prefab. Use `[FormerlySerializedAs("oldName")]` when you rename one.
- Don't edit `Assets/ThirdParty`, `Assets/Plugins`, `Assets/TextMesh Pro`, or `Packages/packages-lock.json`.
- Ignore `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, `*.csproj`, `*.sln(x)`. They are generated.
- **Runtime scripts must not reference `UnityEditor`** outside `#if UNITY_EDITOR` / `#endif`. The Editor compiles fine, but the player build (Android, PC) fails. IDE auto-imports like `using UnityEditor.MPE;` are the usual cause. `RuntimeScriptsEditorUsageTests` checks this.
- Don't add packages or change `ProjectSettings/` without asking.
- Big binary assets (textures, audio, FBX) are not for agents to change.

## Build, run and verify

There is no CI. EditMode tests live in `Assets/Editor/Tests/` (namespace `TheGamerUrso.Tests`). That folder has no `.asmdef`, so the tests compile into `Assembly-CSharp-Editor` and can use any game class directly.

- **Run the tests** (Unity CLI, Editor must be closed for this project):
  `unity test <project path> --mode EditMode --output <folder outside the repo>/editmode.xml`
  Exit code 0 = all passed, 8 = tests failed, 6 = never got a verdict (compile error, licence, crash).
  Narrow while iterating: `--filter "TheGamerUrso.Tests.EventBusTests"`.
- **Write tests** for pure logic first (services, event bus, math helpers, data classes). Use `ScriptableObject.CreateInstance` for SO-based code and destroy it in `[TearDown]`. `GameContext` is static: give each test its own private service interface, and unregister in `finally`.
- **Compile check with the Editor open:** the Pipeline package (`com.unity.pipeline`) lets an agent drive a running Editor: `unity status`, `unity recompile`, `unity command console status`.
- **Play:** open any scene in `Assets/Blaster2/_Scenes` and press Play. The bootstrapper loads `_Game`. `boot` is the full start-up path.
- **Build:** File > Build Profiles > Android. There is no build script yet.
- After a code change, say what you could not verify (e.g. "not compiled, no Unity Editor available"). Cloud agents have no Unity, so they cannot run the tests.

## Project skills

`.claude/skills/` has step-by-step skills for this repo: `run-unity-tests`, `add-service`, `add-game-event`, `add-enemy`. Use them instead of inventing a new pattern. Unity's official skills (`unity:using-unity`) cover general Unity topics (UI, URP, physics, audio, ads, IAP).

## Working agreement

- Branch from `dev` and open PRs into `dev`.
- Keep changes small and focused. One feature or fix per PR.
- When a change needs Inspector wiring (new serialized field, new component on a prefab), list the exact steps in the PR description.
