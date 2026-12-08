using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TheGamerUrso.Tests
{
    /// <summary>
    /// EditMode tests for the JSON save: round trip, version field, repair of old/odd saves,
    /// and that a corrupt file starts a new profile instead of crashing.
    /// Uses a temp folder, never the real save in persistentDataPath.
    /// </summary>
    public class SaveSystemTests
    {
        private Player_SO[] players;
        private string folder;
        private string path;

        //====================================================================================================
        [SetUp]
        public void SetUp()
        {
            players = new Player_SO[3];
            for (int i = 0; i < players.Length; i++)
            {
                players[i] = ScriptableObject.CreateInstance<Player_SO>();
                players[i].baseHealth = 100 + i;
                players[i].baseSpeed = 5;
            }

            folder = Path.Combine(Path.GetTempPath(), "blaster2-save-tests-" + System.Guid.NewGuid().ToString("N"));
            path = Path.Combine(folder, SaveSystem.FileName);
        }
        //====================================================================================================
        [TearDown]
        public void TearDown()
        {
            foreach (var player in players) Object.DestroyImmediate(player);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
        //====================================================================================================
        [Test]
        public void SaveThenLoad_KeepsProgress()
        {
            var data = new PlayerData(players);
            data.playerEconomyData.Coins = 1234;
            data.playerStatsData.HighScore = 9876;
            data.playerSettingsData.MusicVolume = 0.3f;
            data.SetCurrentSelectShip(2);
            data.UnlockedHeroes = new[] { 1, 1, 0 };
            data.playerShipData[2].Level = 7;
            data.playerShipData[2].SetUpgrades(UpgradeTypeEnum.Damage, 3);
            data.ListOfPlayerActiveQuest.Add(new QuestData(0, 10, QuestTypeEnum.KILL, "Kill %", new QuestReward(50, 20)));

            Assert.IsTrue(SaveSystem.Save(data, path));
            PlayerData loaded = SaveSystem.Load(path, players);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(1234, loaded.playerEconomyData.Coins);
            Assert.AreEqual(9876, loaded.playerStatsData.HighScore);
            Assert.AreEqual(0.3f, loaded.playerSettingsData.MusicVolume, 0.0001f);
            Assert.AreEqual(2, loaded.CurrrentSelectedShip);
            CollectionAssert.AreEqual(new[] { 1, 1, 0 }, loaded.UnlockedHeroes);
            Assert.AreEqual(7, loaded.playerShipData[2].Level);
            Assert.AreEqual(3f, loaded.playerShipData[2].GetUpgrade(UpgradeTypeEnum.Damage));
            Assert.AreEqual(1, loaded.ListOfPlayerActiveQuest.Count);
            Assert.AreEqual(10, loaded.ListOfPlayerActiveQuest[0].requirment);
        }
        //====================================================================================================
        [Test]
        public void ToJson_WritesCurrentVersion()
        {
            string json = SaveSystem.ToJson(new PlayerData(players));
            var file = JsonUtility.FromJson<SaveSystem.SaveFile>(json);
            Assert.AreEqual(SaveSystem.CurrentVersion, file.version);
        }
        //====================================================================================================
        [Test]
        public void Load_WithNoFile_ReturnsNull()
        {
            Assert.IsNull(SaveSystem.Load(path, players));
        }
        //====================================================================================================
        [Test]
        public void Load_CorruptFile_ReturnsNullAndKeepsCopy()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(path, "{ this is not json");

            LogAssert.ignoreFailingMessages = true;
            PlayerData loaded = SaveSystem.Load(path, players);
            LogAssert.ignoreFailingMessages = false;

            Assert.IsNull(loaded);
            Assert.IsFalse(File.Exists(path));
            Assert.IsTrue(File.Exists(path + ".corrupt"));
        }
        //====================================================================================================
        [Test]
        public void Load_InterruptedSave_UsesTempFile()
        {
            var data = new PlayerData(players);
            data.playerEconomyData.Coins = 42;
            Directory.CreateDirectory(folder);
            File.WriteAllText(path + ".tmp", SaveSystem.ToJson(data));

            PlayerData loaded = SaveSystem.Load(path, players);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(42, loaded.playerEconomyData.Coins);
        }
        //====================================================================================================
        [Test]
        public void FromJson_SaveWithFewerShipsAndUpgrades_IsRepaired()
        {
            // A save made when the game had one ship and fewer upgrade types.
            var oldPlayers = new[] { players[0] };
            var data = new PlayerData(oldPlayers);
            data.playerShipData[0].Upgrades = new int[2];
            data.playerShipData[0].Upgrades[1] = 4;
            data.CurrrentSelectedShip = 0;
            string json = SaveSystem.ToJson(data);

            PlayerData loaded = SaveSystem.FromJson(json, players);

            Assert.AreEqual(3, loaded.playerShipData.Length);
            Assert.AreEqual(4f, loaded.playerShipData[0].GetUpgrade((UpgradeTypeEnum)1));
            int upgradeTypes = System.Enum.GetValues(typeof(UpgradeTypeEnum)).Length;
            Assert.AreEqual(upgradeTypes, loaded.playerShipData[0].Upgrades.Length);
            Assert.AreEqual(upgradeTypes, loaded.playerShipData[2].Upgrades.Length);
            Assert.AreEqual(102f, loaded.playerShipData[2].Health);
        }
        //====================================================================================================
        [Test]
        public void FromJson_MissingSections_AreFilledWithDefaults()
        {
            string json = "{\"version\":1,\"player\":{\"CurrrentSelectedShip\":9}}";

            PlayerData loaded = SaveSystem.FromJson(json, players);

            Assert.IsNotNull(loaded.playerEconomyData);
            Assert.IsNotNull(loaded.playerStatsData);
            Assert.IsNotNull(loaded.ListOfPlayerActiveQuest);
            Assert.AreEqual(1, loaded.playerSettingsData.ControlScene);
            Assert.AreEqual(2, loaded.CurrrentSelectedShip);
            Assert.AreEqual(3, loaded.playerShipData.Length);
        }
        //====================================================================================================
        [Test]
        public void FromJson_Garbage_ReturnsNull()
        {
            LogAssert.ignoreFailingMessages = true;
            Assert.IsNull(SaveSystem.FromJson("not json", players));
            Assert.IsNull(SaveSystem.FromJson("", players));
            LogAssert.ignoreFailingMessages = false;
        }
        //====================================================================================================
    }
}
