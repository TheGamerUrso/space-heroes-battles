# B.L.A.S.T.E.R 2 — guide for AI coding agents

3D top-down space shooter for Android (`com.thegamerurso.blaster2`), by TheGamerUrso.
The player flies a ship, fights enemy waves and bosses, picks up items, earns XP and coins, and buys upgrades between levels.

## Game vision

A space hero vertical shooter. The player picks one of **3 unique hero ships**, each with its own special power, and levels that ship up to unlock upgrade tiers until it reaches full power.

- **Original plan:** 9 levels, 9 unique enemies, 4 bosses, an upgrade system, and a story. The story was cut because it was too much.
- **Current shape:** an endless mode. Waves keep coming, difficulty rises, and a boss shows up every few waves.
- **Feel references:** Raptor: Call of the Shadows and Sky Force Anniversary. Use them only for feel and design ideas (pacing, upgrade loop, readable bullet patterns). Never copy their names, characters, art, audio, levels or UI.

What the code has today (check before relying on it, this changes):

| Part | Status |
|---|---|
| Endless mode | Exists. `WaveManager` loops waves in the `Game` scene, adds enemy types and raises `Difficulty` every 2 waves, boss wave every `BossEveryWave` (10) waves. |
| 3 hero ships | Exist: `GameData/Ship/PlayerShip1-3.asset`. |
| Special powers | Exist: `Ship/Weapons/SpecialAttacks/` (laser, rapid fire, rocket launcher, turrets), recharged on a timer (`SuperChargeTime`, from `Player_SO.baseSpecialCountdown` plus upgrades). |
| Ship level + upgrades | Exist: per-ship XP and level in `Data/PlayerShipData.cs`. Upgrades are `UpgradeData` assets in `GameData/Upgrades/` (shield, fire rate, damage, magnet, speed, super charge/damage, armor, health) with per-level cost and ship-level requirement (`LevelRequirementPerLevel`). |
| Enemies | 8 regular enemy assets (`Enemy1-8`), the plan was 9. |
| Bosses | 4 boss assets (`BossEnemy1-4`), plus a separate `Boss3Punch` asset. |
| 9 levels | Partly. `Level1-9` scenes and `LevelEnum` entries exist, but only `boot`, `Intro`, `Main`, `Game` are in the build. Treat the level scenes as unused unless Petros says otherwise. |
| Story | Cut. `StoryController`/`StoryView` and `DialogueManager` remain in code. Don't extend the story unless asked. |

**Current UI style** (portrait, mobile): dark navy/teal sci-fi panels with thin teal line frames, orange accents for titles, buttons and the coin icon, white rounded display font. Main menu: the hangar shows the ship with its level, XP and coins, an Upgrade button and a list of missions (XP and coin rewards), then PLAY. In-game HUD: score, wave and kill counter (`14 / 45`) and pause at the top. At the bottom: the round "S" special button, green HP bar, XP bar and coins. Pilot transmissions appear as a portrait and text box under the score. Match this style when adding UI.

When a request is unclear, favour the current endless mode and the ship-progression loop over the cut level/story plan.

## Project facts

| | |
|---|---|
| Unity | **6000.6.x** (exact version in `ProjectSettings/ProjectVersion.txt`, 6000.6.11f1 at time of writing). Do not change the version unless asked. |
| Render pipeline | URP 17 (`com.unity.render-pipelines.universal`) |
| Target | Android, IL2CPP |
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
        Interfaces/         IAudioService, IDataService, IPlayerService, IDamagable, ITargetable...
        Events/             one plain class per event (e.g. EnemyHitEvent, ItemPickedUpEvent)
      Ship/                 Player, Enemies, Boss, Movement, Weapons (+Projectiles, SpecialAttacks), Health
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

**Gameplay loop.** `WaveManager` drives `GameplayLoopState` (pre-wave delay → spawning → wait for clear → boss wave → boss defeated). `LevelManager`, `EnemySpawner` and `SpawnEnemies` handle spawning. Projectiles, explosions, items and floating text are pooled through `PoolManager` (`PoolGameObjectType` enum + `PoolDatabase` asset). Don't `Instantiate`/`Destroy` things that have a pool type: get them from the pool and deactivate them to return them.

**Data.** Ship, enemy, weapon and item stats live in ScriptableObjects (`Scriptable/*_SO.cs`, assets in `GameData/`). Tune values there, not in code. Save files are written via `SaveSystem`/`JsonSystem` to `Application.persistentDataPath` (paths in `Constants.cs`). Changing a saved class's fields can break existing player saves, so call that out.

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
