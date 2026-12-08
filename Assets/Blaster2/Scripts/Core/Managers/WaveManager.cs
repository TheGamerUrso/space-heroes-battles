using System;
using System.Collections.Generic;
using TheGamerUrso.Core;
using UnityEngine;

public enum GameplayLoopState
{
    WaitingForStart,
    PreWaveDelay,
    SpawningEnemies,
    WaitingForEnemiesToClear,
    BossWaveSetup,
    BossBattleActive,
    BossDefeated
}

[Serializable]
public class WaveData
{
    public Action<GameplayLoopState> OnGameplayLoopStateChanged;

    public int Difficulty { get; set; }
    public bool HasBoss;
    public int BossEveryWave = 10;
    public int Wave;
    public float Cooldown = 1f;
    public float Delay = 0.5f;
    public float timer;
    public float spawnCooldownTimer;

    public int numberOfEnemiesEachWave = 5; // Default baseline
    public int enemiesSpawnedThisWave;     // Tracks how many have been spawned
    public int TotalAliveEnemies;           // Enemies of this wave still alive (read-only mirror of WaveManager's tracker)

    public int availableEnemies;
    public bool HasAsteroids { get; set; }
    public GameObject UpcomingBossPrefab;
    public GameObject[] BossFights;
    public List<PoolGameObjectType> enemyElements;
}

public class WaveManager : MonoBehaviour
{
    public event Action<GameplayLoopState> OnGameplayLoopStateValueChanged;

    public GameplayLoopState currentLoopState;
    [SerializeField] protected EnemySpawner enemySpawner;

    protected GameObject enemGO = null;
    protected GameObject currentBoss;
    protected WaitForSeconds shortDelay;
    protected WaitForSeconds CooldownTimer;
    protected WaitForSeconds shortWait = new WaitForSeconds(1);
    protected WaitForSeconds longWait = new WaitForSeconds(2);
    protected WaitForSeconds RewardWait = new WaitForSeconds(5);

    [SerializeField] protected GameController gameController;
    [SerializeField] protected GuiManager guiManager;
    protected IDataService dataService;
    protected IEventService eventService;
    protected IAudioService audioService;
    private PlayerData playerData;
    public WaveData waveData;
    protected BossEnemy bossEnemy;

    // Enemies spawned by the current wave that are still alive. The wave ends when this is empty.
    private readonly WaveEnemyTracker<Enemy> waveEnemies = new WaveEnemyTracker<Enemy>();
    private static readonly Predicate<Enemy> IsEnemyGone = enemy => enemy == null || !enemy.gameObject.activeInHierarchy;

    public Queue<PoolGameObjectType> waveSpawnQueue = new Queue<PoolGameObjectType>();
    public List<PoolGameObjectType> waveEnemyQueList = new List<PoolGameObjectType>();
    public void Start()
    {
        dataService = GameContext.Get<IDataService>();
        playerData = dataService.GetPlayerData();
        eventService = GameContext.Get<IEventService>();
        audioService = GameContext.Get<IAudioService>();

        shortDelay = new WaitForSeconds(waveData.Delay);
        CooldownTimer = new WaitForSeconds(waveData.Cooldown);

        waveData.Wave = 0;

        eventService.Subscribe<EnemyEvent>(EnemyEventHandled);
    }

    private void OnDestroy()
    {
        eventService.Unsubscribe<EnemyEvent>(EnemyEventHandled);
    }

    private void SetState(GameplayLoopState newState)
    {
        currentLoopState = newState;
        OnGameplayLoopStateValueChanged?.Invoke(currentLoopState);
    }
    private void Update()
    {
        if (gameController.pause) return;

        switch (currentLoopState)
        {
            case GameplayLoopState.WaitingForStart:
                if (gameController.CurrentGameState == GameState.GAME)
                {
                    waveData.timer = waveData.Cooldown;
                    SetState(GameplayLoopState.PreWaveDelay);
                }
                break;
            case GameplayLoopState.PreWaveDelay:
                gameController.IsSlowMo = true;
                NewWave();
                string[] transmition = new string[] { "Wave:\n" + waveData.Wave };
                eventService?.Publish(new NewWaveStartedEvent() { Wave = waveData.Wave });
                guiManager.RecieveTransmition(transmition, false);
                SetState(GameplayLoopState.SpawningEnemies);
                break;
            case GameplayLoopState.SpawningEnemies:
                if (guiManager.IncomingTransmition) return;
                waveData.timer -= Time.deltaTime;
                if (waveData.timer <= 0f)
                {
                    if (waveData.enemiesSpawnedThisWave >= waveData.numberOfEnemiesEachWave || waveSpawnQueue.Count == 0)
                    {
                        SetState(GameplayLoopState.WaitingForEnemiesToClear);
                        return;
                    }

                    waveData.timer = waveData.Cooldown;

                    // Pull the next pre-planned enemy from our tactical queue
                    PoolGameObjectType nextEnemyType = waveSpawnQueue.Peek();
                    enemGO = enemySpawner.SpawnSpecificEnemy(nextEnemyType);

                    // No free spawn point: keep it queued and try again after the cooldown.
                    if (enemGO == null) return;

                    waveSpawnQueue.Dequeue();
                    waveEnemies.Add(enemGO.GetComponent<Enemy>());
                    waveData.enemiesSpawnedThisWave++;
                    waveData.TotalAliveEnemies = waveEnemies.AliveCount;
                }
                break;
            case GameplayLoopState.WaitingForEnemiesToClear:
                // Safety net for enemies that disappear without a DEATH/ESCAPE event.
                waveEnemies.RemoveWhere(IsEnemyGone);
                waveData.TotalAliveEnemies = waveEnemies.AliveCount;
                if (waveEnemies.AliveCount == 0)
                {
                    waveData.timer = waveData.Cooldown;
                    if (waveData.Wave >= waveData.BossEveryWave)
                    {
                        if (guiManager.IncomingTransmition) return;
                        guiManager.BossWarning(() =>
                        {
                            SetState(GameplayLoopState.BossWaveSetup);
                        });                               
                    }
                    else
                    {
                        SetState(GameplayLoopState.PreWaveDelay);
                    }
                }
                break;
            case GameplayLoopState.BossWaveSetup:
                waveData.timer -= Time.deltaTime;
                if (waveData.timer <= 0f)
                {
                    waveData.timer = waveData.Cooldown;

                    currentBoss = waveData.BossFights[UnityEngine.Random.Range(0, waveData.BossFights.Length)];
                    bossEnemy = SpawnBoss(currentBoss, waveData.Difficulty);
                    waveData.enemiesSpawnedThisWave = 1;
                    audioService.PlayMusic("Boss");
                    SetState(GameplayLoopState.BossBattleActive);
                }
                break;
            case GameplayLoopState.BossBattleActive:
                if (bossEnemy != null && bossEnemy.healthComponent.IsAlive) return;
                SetState(GameplayLoopState.BossDefeated);
                break;
            case GameplayLoopState.BossDefeated:
                waveData.timer = waveData.Cooldown;
                SetState(GameplayLoopState.WaitingForStart);
                break;
        }

        if (gameController.CurrentGameState == GameState.GAMEOVER)
        {
            SetState(GameplayLoopState.WaitingForStart);
        }
    }
    //======================================================================================================================================================
    public void NewWave()
    {
        if (waveData.HasBoss)
        {
            waveData.HasBoss = false;
            playerData.playerStatsData.IsUnharmed = false;
            eventService.Publish(new QuestProgressEvent() { questTypeEnum = QuestTypeEnum.UNHARMED, value = playerData.playerStatsData.IsUnharmed ? 1 : 0 });
        }

        waveData.enemiesSpawnedThisWave = 0; // Reset spawn counter per wave
        waveEnemies.Clear();
        waveData.TotalAliveEnemies = 0;
        waveData.Wave++;

        if (waveData.Wave > 0 && waveData.Wave % 2 == 0)
        {
            waveData.availableEnemies++;
            waveData.Difficulty += 1;
            if (waveData.availableEnemies > waveData.enemyElements.Count)
            {
                waveData.availableEnemies = waveData.enemyElements.Count;
            }
        }

        if (waveData.Wave > 0 && waveData.Wave % 2 == 0)
        {
            waveData.HasBoss = true;
        }     

        eventService.Publish(new QuestProgressEvent() { questTypeEnum = QuestTypeEnum.SURVIVE, value = waveData.Wave });

        GenerateWaveQueue();

        eventService.Publish(new QuestProgressEvent() { questTypeEnum = QuestTypeEnum.SURVIVE, value = waveData.Wave });

    }
    //=================================================================================
    private void GenerateWaveQueue()
    {
        waveSpawnQueue.Clear();
        waveEnemyQueList.Clear();
        if (waveData.enemyElements == null || waveData.enemyElements.Count == 0) return;

        int maxIndex = Mathf.Clamp(waveData.availableEnemies, 1, waveData.enemyElements.Count);

        for (int i = 0; i < waveData.numberOfEnemiesEachWave; i++)
        {
            PoolGameObjectType selectedType;

            // Rule: Early wave spawns favor scouts/weavers; later waves mix in heavy units
            if (waveData.Wave >= 3 && i == waveData.numberOfEnemiesEachWave - 1 && maxIndex >= 4)
            {
                // Put a heavy/area-denial unit at the very end of the queue
                selectedType = waveData.enemyElements[UnityEngine.Random.Range(3, maxIndex)];
            }
            else if (i % 2 == 0)
            {
                // Alternate between fast pressure units and pattern shooters
                selectedType = waveData.enemyElements[0]; // e.g., Fast Scout
            }
            else
            {
                selectedType = waveData.enemyElements[UnityEngine.Random.Range(0, maxIndex)];
            }

            waveEnemyQueList.Add(selectedType);
            waveSpawnQueue.Enqueue(selectedType);
        }
    }
    //=================================================================================
    public BossEnemy SpawnBoss(GameObject BossPrefab, int difficulty = 1)
    {
        GameObject currentBoss = GameObject.Instantiate(BossPrefab);
        currentBoss.name = BossPrefab.name;

        BossEnemy enemy = currentBoss.GetComponentInChildren<BossEnemy>();
        int enemyLevel = Mathf.Max(1, waveData.Wave / 2);
        enemy.SetStats(difficulty);
       
        enemy.weaponController.EquipRandomWeapon();
        return enemy;
    }
    //=================================================================================
    public void SetLevel(int level)
    {
        waveData.Difficulty = level;
        enemySpawner.gameObjectTypeList = waveData.enemyElements;
        enemySpawner.currentWave = waveData.Difficulty;
    }
    //=================================================================================
    public virtual void EnemyEventHandled(EnemyEvent payload)
    {
        switch (payload.Type)
        {
            case EnemyEvent.EnemyEventType.NONE:
                break;
            case EnemyEvent.EnemyEventType.ENTER:
                break;
            case EnemyEvent.EnemyEventType.ESCAPE:
            case EnemyEvent.EnemyEventType.DEATH:
                // Only enemies of this wave count. A second DEATH for the same enemy is ignored.
                waveEnemies.Remove(payload.Enemy);
                waveData.TotalAliveEnemies = waveEnemies.AliveCount;
                break;
            case EnemyEvent.EnemyEventType.HIT:
                break;
            default:
                break;
        }
    }
    public int availableEnemy = 0;
    [ContextMenu("Debug_Boss")]
    public void Debug_SpawnEnemyElement()
    {
        waveData.HasBoss = true;
        if (guiManager.IncomingTransmition) return;
        guiManager.BossWarning(() =>
        {
            SetState(GameplayLoopState.BossWaveSetup);
        });
    }
}