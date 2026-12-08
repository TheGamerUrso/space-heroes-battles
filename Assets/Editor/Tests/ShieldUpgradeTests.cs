using NUnit.Framework;
using UnityEngine;

namespace TheGamerUrso.Tests
{
    /// <summary>
    /// The Shield upgrade is single-use: one purchase gives a shield for one run.
    /// </summary>
    public class ShieldUpgradeTests
    {
        private Player_SO player;

        //====================================================================================================
        [SetUp]
        public void SetUp()
        {
            player = ScriptableObject.CreateInstance<Player_SO>();
        }
        //====================================================================================================
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(player);
        }
        //====================================================================================================
        [Test]
        public void BoughtShield_IsUsedUpByOneRun()
        {
            var ship = new PlayerShipData(player);
            ship.SetUpgrades(UpgradeTypeEnum.Shield, 1);

            Assert.IsTrue(ship.TryConsumeShieldUpgrade(), "first run gets the shield");
            Assert.AreEqual(0f, ship.GetUpgrade(UpgradeTypeEnum.Shield));
            Assert.IsFalse(ship.TryConsumeShieldUpgrade(), "next run has none until bought again");
        }
        //====================================================================================================
        [Test]
        public void NoShieldBought_GivesNoShield()
        {
            var ship = new PlayerShipData(player);
            Assert.IsFalse(ship.TryConsumeShieldUpgrade());
        }
        //====================================================================================================
        [Test]
        public void ConsumingShield_LeavesOtherUpgradesAlone()
        {
            var ship = new PlayerShipData(player);
            ship.SetUpgrades(UpgradeTypeEnum.Shield, 1);
            ship.SetUpgrades(UpgradeTypeEnum.Damage, 3);

            ship.TryConsumeShieldUpgrade();

            Assert.AreEqual(3f, ship.GetUpgrade(UpgradeTypeEnum.Damage));
        }
        //====================================================================================================
    }
}
