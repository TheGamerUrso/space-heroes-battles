using System;
using System.Collections;
using System.Collections.Generic;
using TheGamerUrso.Core;
using UnityEditor.MPE;
using UnityEngine;

[Serializable]
public class DropProbabilityData
{
    public string Name;
    [Range(0f, 100f)] public float baseWeight;
    public PoolGameObjectType DropItemType;
}

public class DropItem : MonoBehaviour
{
    [SerializeField] private List<DropProbabilityData> dropTable = new List<DropProbabilityData>();
    [SerializeField] private GameController gameController;


    [Header("Currency Cluster Settings")]
    [SerializeField] private int minCoinsOnDrop = 1;
    [SerializeField] private int maxCoinsOnDrop = 3;
    [SerializeField] private float coinScatterRadius = 0.5f;

    private IEventService eventService;
    // Static cooldowns ensure all enemies share level-wide drop pacing
    private static float globalShieldCooldown;
    private static float globalHealthCooldown;
    private static float globalPowerUpCooldown;
    private PoolGameObjectType itemTypeToSpawn;
    private Ship playerShip;


    private void Start()
    {
        eventService = GameContext.Get<IEventService>();
        if (eventService != null)
        {
            eventService.Subscribe<EnemyEvent>(EnemyEventHanded);
        }
    }

    private void OnDestroy()
    {
        if (eventService != null)
        {
            eventService.Unsubscribe<EnemyEvent>(EnemyEventHanded);
        }
    }

    private void Update()
    {
        if (globalShieldCooldown > 0f) globalShieldCooldown -= Time.deltaTime;
        if (globalHealthCooldown > 0f) globalHealthCooldown -= Time.deltaTime;
        if (globalPowerUpCooldown > 0f) globalPowerUpCooldown -= Time.deltaTime;
    }
    private void EnemyEventHanded(EnemyEvent payload)
    {
        if (payload.Type == EnemyEvent.EnemyEventType.DEATH && payload.Enemy != null)
        {
            EvaluateAndSpawnDrop(payload.Enemy.transform.position);
        }
    }

    private void EvaluateAndSpawnDrop(Vector3 spawnPosition)
    {
        Ship playerShip = gameController != null ? gameController.GetPlayer() : null;
        bool hasShield = playerShip != null && playerShip.ShipData.HasShield;
        bool fullHealth = playerShip != null && playerShip.healthComponent.GetHealthPresentage() >= 1f;

        float totalWeight = 0f;
        List<float> adjustedWeights = new List<float>(dropTable.Count);

        // Step 1: Calculate dynamic weights based on player state and global pacing
        foreach (var drop in dropTable)
        {
            float weight = drop.baseWeight;

            if (drop.DropItemType == PoolGameObjectType.ItemShield &&
                (hasShield || globalShieldCooldown > 0f))
            {
                weight = 0f; // Zero chance if player already has a shield or cooldown is active
            }
            else if (drop.DropItemType == PoolGameObjectType.ItemHealth &&
                (fullHealth || globalHealthCooldown > 0f))
            {
                weight = 0f; // Zero chance if player is at full health or cooldown is active
            }
            else if (drop.DropItemType == PoolGameObjectType.ItemPowerUp &&
                globalPowerUpCooldown > 0f)
            {
                weight = 0f;
            }

            adjustedWeights.Add(weight);
            totalWeight += weight;
        }

        // Fallback: If all special drops are zeroed out due to player status, default purely to currency
        if (totalWeight <= 0f)
        {
            SpawnCurrencyCluster(spawnPosition);
            return;
        }

        // Step 2: Clean weighted random roll (True RPG probability distribution)
        float roll = UnityEngine.Random.Range(0f, totalWeight);
        float currentSum = 0f;
        PoolGameObjectType selectedType = PoolGameObjectType.ItemCoin;

        for (int i = 0; i < dropTable.Count; i++)
        {
            currentSum += adjustedWeights[i];
            if (roll <= currentSum)
            {
                selectedType = dropTable[i].DropItemType;
                bytesSetCooldowns(selectedType);
                break;
            }
        }

        // Step 3: Spawn the chosen item
        GameObject droppedItem = PoolManager.Instance.GetObjectFromPool(selectedType);
        if (droppedItem != null)
        {
            droppedItem.transform.position = spawnPosition;
            droppedItem.transform.rotation = Quaternion.identity;
            droppedItem.SetActive(true);
        }

        // Step 4: Sky Force style reward layering (Always drop a few extra coins alongside major power-ups)
        if (selectedType != PoolGameObjectType.ItemCoin)
        {
            SpawnCurrencyCluster(spawnPosition);
        }
    }

    private void bytesSetCooldowns(PoolGameObjectType type)
    {
        if (type == PoolGameObjectType.ItemShield)
        {
            globalShieldCooldown = UnityEngine.Random.Range(6f, 12f);
        }
        else if (type == PoolGameObjectType.ItemHealth)
        {
            globalHealthCooldown = UnityEngine.Random.Range(5f, 10f);
        }
        else if (type == PoolGameObjectType.ItemPowerUp)
        {
            globalPowerUpCooldown = UnityEngine.Random.Range(4f, 8f);
        }
    }

    private void SpawnCurrencyCluster(Vector3 spawnPosition)
    {
        int coinCount = UnityEngine.Random.Range(minCoinsOnDrop, maxCoinsOnDrop + 1);
        for (int i = 0; i < coinCount; i++)
        {
            GameObject coin = PoolManager.Instance.GetObjectFromPool(PoolGameObjectType.ItemCoin);
            if (coin != null)
            {
                Vector3 scatter = new Vector3(
                    UnityEngine.Random.Range(-coinScatterRadius, coinScatterRadius),
                    UnityEngine.Random.Range(-coinScatterRadius, coinScatterRadius),
                    0f
                );
                coin.transform.position = spawnPosition + scatter;
                coin.transform.rotation = Quaternion.identity;
                coin.SetActive(true);
            }
        }
    }
}
