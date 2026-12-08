using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PlayerEconomyData
{
    public event Action<int> OnCurrencyValueChanged;
    public event Action<int> OnCurrencySpendValueChanged;
    public int Coins;
    public int CoinSpend;
    public int CoinPicked;
    public PlayerEconomyData()
    {
        Coins = 0;
        CoinSpend = 0;
        CoinPicked = 0;
    }

    public void UpdateCoinPicked(int amount)
    {
        CoinPicked += amount;
    }

    public void RemoveCurrency(int amount)
    {
        Coins -= amount;
        OnCurrencyValueChanged?.Invoke(Coins);
        UpdateSpendCurrency(amount);
    }

    public void AddCurrency(int amount)
    {
        Coins += amount;
        OnCurrencyValueChanged?.Invoke(Coins);
        UpdateSpendCurrency(amount);
    }

    public void UpdateSpendCurrency(int amount)
    {
        CoinSpend += amount;
        OnCurrencySpendValueChanged?.Invoke(CoinSpend);
    }
}

[Serializable]
public class PlayerStatsData
{
    public  event Action<int> OnScoreValueChanged;
    public event Action<int> OnHighScoreValueChanged;
    public event Action<int> OnIsUnharmedValueChanged;
    public event Action<int> OnWaveSurvivedValueChanged;
    public event Action<int> OnBountyValueChanged;
    public event Action<int> OnSuperUsedValueChanged;
    public event Action<int> OnKillsValueChanged;
    public float Score;
    public float HighScore;
    public bool IsUnharmed;
    public int WaveSurvived;
    public int SpendCurrency;
    public int Bounty;
    public int SuperUsed;
    public int Kills;

    public PlayerStatsData()
    {
        Score = 0;
        HighScore = 0;
        IsUnharmed = false;
        WaveSurvived = 0;
        SpendCurrency = 0;
        Bounty = 0;
        SuperUsed = 0;
        Kills = 0;
    }
    public void UpdateScore(int Score)
    {
        this.Score += Score;
    }

    public void UpdateHighScore()
    {
        HighScore = Score;
    }

    public void UpdateKills(int amount)
    {
        Kills = amount;
        OnKillsValueChanged?.Invoke(Kills);
    }

    public void UpdateSuperUsed(int amount)
    {
        SuperUsed = amount;
    }

    public void UpdateWaveSurvived(int amount)
    {
        WaveSurvived = amount;
    }
    public void UpdateIsUnharmed(bool IsUnharmed)
    {
        this.IsUnharmed = IsUnharmed;
    }

    public void UpdateBounty(int BountyIndex)
    {
        Bounty = BountyIndex;

    }
}

[Serializable]
public class PlayerSettingsData
{
    // Defaults match GameSettings.ResetToDefault. A fresh profile used to start at volume 0
    // and ControlScene 0, which is out of range for the settings screen.
    public float SFXVolume = .7f;
    public float MusicVolume = .7f;
    public bool AutoAttack = true;
    public bool mute;
    [Range(1, 2)]
    public int ControlScene = 1;
}

[Serializable]
public class PlayerData
{
    public event Action<int> OnCurrentShipSelectedValueChanged;
    public PlayerStatsData playerStatsData;
    public PlayerSettingsData playerSettingsData;
    public PlayerEconomyData playerEconomyData;

    public int CurrrentSelectedShip;
    public int[] UnlockedHeroes;

    public List<QuestData> ListOfPlayerActiveQuest = new List<QuestData>();

    public PlayerShipData[] playerShipData = new PlayerShipData[3];

    public bool IsUnharmed { get; internal set; }

    public PlayerData(Player_SO[] players)
    {
        playerStatsData = new PlayerStatsData();
        playerSettingsData = new PlayerSettingsData();
        playerEconomyData = new PlayerEconomyData();

        playerShipData = new PlayerShipData[players.Length];
        UnlockedHeroes = new int[3] { 1, 0, 0 };

        for (int i = 0; i < players.Length; i++)
        {
            playerShipData[i] = new PlayerShipData(players[i]);
        }
    }

    /// <summary>
    /// Repairs a freshly loaded save: fills sections an older save didn't have,
    /// and matches the ship list to the current Player_SO list.
    /// Called by SaveSystem after JSON is read.
    /// </summary>
    public void AfterLoad(Player_SO[] players)
    {
        if (playerStatsData == null) playerStatsData = new PlayerStatsData();
        if (playerSettingsData == null) playerSettingsData = new PlayerSettingsData();
        if (playerEconomyData == null) playerEconomyData = new PlayerEconomyData();
        if (ListOfPlayerActiveQuest == null) ListOfPlayerActiveQuest = new List<QuestData>();

        if (UnlockedHeroes == null || UnlockedHeroes.Length == 0) UnlockedHeroes = new int[3] { 1, 0, 0 };
        playerSettingsData.ControlScene = Mathf.Clamp(playerSettingsData.ControlScene, 1, 2);

        int shipCount = players != null ? players.Length : 0;
        var ships = new PlayerShipData[shipCount];
        for (int i = 0; i < shipCount; i++)
        {
            bool hasSaved = playerShipData != null && i < playerShipData.Length && playerShipData[i] != null;
            ships[i] = hasSaved ? playerShipData[i] : new PlayerShipData(players[i]);
            ships[i].AfterLoad();
        }
        playerShipData = ships;

        CurrrentSelectedShip = shipCount == 0 ? 0 : Mathf.Clamp(CurrrentSelectedShip, 0, shipCount - 1);
    }

    public PlayerShipData GetCurrentPlayerShipData()
    {
        return playerShipData[CurrrentSelectedShip];
    }

    public void SetCurrentSelectShip(int select)
    {
        CurrrentSelectedShip = select;
        OnCurrentShipSelectedValueChanged?.Invoke(CurrrentSelectedShip);
    }
}

