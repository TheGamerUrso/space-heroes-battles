---
name: add-service
description: Add a new global manager/service to BLASTER 2 the project's way (interface + ServiceComponent + GameContext + _Game prefab). Use when asked to add a manager, system or service, or to replace a singleton.
---

# Add a service

BLASTER 2 uses the `GameContext` service locator, not singletons. Don't add a new `MonoSingleton`.

## Steps

1. **Interface.** `Assets/Blaster2/Scripts/Core/Interfaces/I<Name>Service.cs`. Keep it small: only what consumers call.
   ```csharp
   namespace TheGamerUrso.Core
   {
       public interface IScoreService
       {
           int Score { get; }
           void AddScore(int amount);
       }
   }
   ```
2. **Implementation.** `Assets/Blaster2/Scripts/Core/Managers/<Name>Manager.cs`:
   ```csharp
   using UnityEngine;
   namespace TheGamerUrso.Core
   {
       /// <summary>One line on what it owns.</summary>
       [DisallowMultipleComponent]
       public class ScoreManager : ServiceComponent<IScoreService>, IScoreService
       {
           //====================================================================================================
           // Serialized Fields
           //====================================================================================================
           [Header("Configuration")]
           [SerializeField] private int startScore;

           public int Score { get; private set; }
           //====================================================================================================
           protected override void Awake()
           {
               base.Awake();               // registers in GameContext. Always call it.
               Score = startScore;
           }
           //====================================================================================================
           public void AddScore(int amount) => Score += amount;
       }
   }
   ```
   If you override `OnDestroy`, call `base.OnDestroy()` so the service unregisters.
3. **Wire it.** Global services go on `Assets/Resources/_Game.prefab`, which the bootstrapper spawns before any scene. Scene-only services go on an object in that scene. Agents should not hand-edit prefab YAML. Tell Petros, or put in the PR, the exact step: "Open `Resources/_Game.prefab`, add the `ScoreManager` component, and set Start Score = 0."
4. **Use it.** Fetch once and cache it. Don't fetch it in `Update`:
   ```csharp
   private IScoreService scoreService;
   private void Start() => scoreService = GameContext.Get<IScoreService>();
   ```
   `ServiceComponent` has `[DefaultExecutionOrder(1000)]`, so fetch in `Start` or later, not in another object's `Awake`.
5. **Talk through events** when many systems react to something. Use the `add-game-event` skill instead of making services call each other.
6. **Test it.** Add `Assets/Editor/Tests/<Name>ManagerTests.cs` for its pure logic (see `run-unity-tests`).
