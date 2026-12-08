using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UnityEngine;


[System.Serializable]
public class PlayerShipData : ShipData
{
    public event Action<float> OnPowerPackCollected;
    public event Action<float> OnSuperChargedValueChanged;
    public Action<int, float, float> OnXPValueChanged;
    public Action<int> OnLevelUp;

    public float xp;
    public float xpToLevel;
    public float XPPresentage
    {
        get
        {
            return (float)xp / xpToLevel;
        }
    }

    /// <summary>Upgrade level per UpgradeTypeEnum, indexed by (int)type. This is what gets saved.</summary>
    public int[] Upgrades;
    public float SuperDamage;
    public float LaserDamage;
    public float SuperChargeTime;
    public float MagnetPower;
    public float MagnetDistance;
    public float ChargePower = 0;
    public int PowerPackCollected = 0;
    public bool HasArmorUpgrade { get; set; }

    public PlayerShipData(Player_SO player)
    {
        Level = 1;
        xp = 0;
        xpToLevel = 100;
        Health = player.baseHealth;
        Speed = player.baseSpeed;
        FireRate = player.baseFireRate;
        Damage = player.baseDamage;
        SuperDamage = (Level * player.baseSuperDamage);
        SuperChargeTime = player.baseSpecialCountdown;
        MagnetPower = 0;
        MagnetDistance = 0;
        Upgrades = new int[UpgradeTypeCount];
    }

    private static readonly int UpgradeTypeCount = Enum.GetValues(typeof(UpgradeTypeEnum)).Length;

    /// <summary>Makes a loaded ship valid again, e.g. when an upgrade type was added after the save was made.</summary>
    public void AfterLoad()
    {
        if (Upgrades == null)
        {
            Upgrades = new int[UpgradeTypeCount];
        }
        else if (Upgrades.Length < UpgradeTypeCount)
        {
            Array.Resize(ref Upgrades, UpgradeTypeCount);
        }
    }


    public void EarnXP(float ammount)
    {
        if (Level < 20)
        {
            xp += ammount;

            if (xp >= xpToLevel)
            {
                Level++;
                OnLevelUp?.Invoke(Level);
                xp = 0;

                xpToLevel = (Level / 10 + Level % 10) * 100 * Mathf.Pow(10, Level / 10);
            }
        }
        else
        {
            xp = 0;
            xpToLevel = 0;
        }
        OnXPValueChanged?.Invoke(Level, xp, xpToLevel);
    }

    public float GetUpgrade(UpgradeTypeEnum upgradeType)
    {
        int index = (int)upgradeType;
        if (Upgrades != null && index >= 0 && index < Upgrades.Length)
        {
            return Upgrades[index];
        }
        return 0;
    }

    public void SetUpgrades(UpgradeTypeEnum type, int value)
    {
        int index = (int)type;
        if (Upgrades != null && index >= 0 && index < Upgrades.Length)
        {
            Upgrades[index] = value;
        }
    }

    public ReadOnlyCollection<KeyValuePair<UpgradeTypeEnum, int>> GetUpgrades()
    {
        var list = new List<KeyValuePair<UpgradeTypeEnum, int>>(Upgrades.Length);
        for (int i = 0; i < Upgrades.Length; i++)
        {
            list.Add(new KeyValuePair<UpgradeTypeEnum, int>((UpgradeTypeEnum)i, Upgrades[i]));
        }
        return new ReadOnlyCollection<KeyValuePair<UpgradeTypeEnum, int>>(list);
    }

    public float[] GetCalculatedUpgradeStats()
    {
        var HealthUpgrade = Upgrades[(int)UpgradeTypeEnum.Health];
        var SpeedUpgrade = Upgrades[(int)UpgradeTypeEnum.Speed];
        var DamageUpgrade = Upgrades[(int)UpgradeTypeEnum.Damage];
        var FireRateUpgrade = Upgrades[(int)UpgradeTypeEnum.FireRate];
        var MagnetPowerUpgrade = Upgrades[(int)UpgradeTypeEnum.MagnetStrength];
        var MagnetDistanceUpgrade = Upgrades[(int)UpgradeTypeEnum.MagnetDistance];
        var SuperCooldownUpgrade = Upgrades[(int)UpgradeTypeEnum.SuperrechargeTime];
        var SuperDamageUpgrade = Upgrades[(int)UpgradeTypeEnum.SuperDamage];
        var HasArmorUpgrade = Upgrades[(int)UpgradeTypeEnum.ArmorUpgrade];

        var healthMultiplier = 5 * HealthUpgrade;
        var SpeedMultiplier = 0.25f * SpeedUpgrade;
        var DamageMultiplier = .1f * DamageUpgrade;
        var FireRateMultiplier = 0.01f * FireRateUpgrade;
        var MagnetPowerMultiplier = 3 * MagnetPowerUpgrade;
        var MagnetDistanceMultiplier = 2 * MagnetDistanceUpgrade;
        var superCooldown = 0.1f * SuperCooldownUpgrade;
        var superDamage = 1f * SuperDamageUpgrade;
        var armorUpgrade = SuperDamageUpgrade;

        return new float[] {
            SpeedMultiplier,
            FireRateMultiplier,
            DamageMultiplier,
            MagnetPowerMultiplier,
            SpeedMultiplier,
            MagnetDistanceMultiplier,
            superCooldown,
            superDamage,
            armorUpgrade
            };
    }

    /// <summary>
    /// The Shield upgrade is single-use: buying it gives one shield for the next run.
    /// Returns true and resets the upgrade to 0 if one was bought, so it must be bought again.
    /// </summary>
    public bool TryConsumeShieldUpgrade()
    {
        if (GetUpgrade(UpgradeTypeEnum.Shield) < 1) return false;
        SetUpgrades(UpgradeTypeEnum.Shield, 0);
        return true;
    }

    public void UpdateSuperCharge(float value)
    {
        ChargePower += value;
        OnSuperChargedValueChanged?.Invoke(ChargePower);
    }
    public void SetSuperCharge(float value)
    {
        ChargePower = value;
        OnSuperChargedValueChanged?.Invoke(ChargePower);
    }

    public void UpdatePowerPackCollected(int value)
    {
        PowerPackCollected += value;
        OnPowerPackCollected?.Invoke(PowerPackCollected);
        if (PowerPackCollected >= 5)
        {
            PowerPackCollected = 0;
        }
    }


}
