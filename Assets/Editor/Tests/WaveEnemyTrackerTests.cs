using NUnit.Framework;
using TheGamerUrso.Core;

namespace TheGamerUrso.Tests
{
    /// <summary>
    /// EditMode tests for WaveEnemyTracker: the wave is clear only when every enemy
    /// it spawned is dead or gone, whatever other enemy events arrive.
    /// </summary>
    public class WaveEnemyTrackerTests
    {
        private class FakeEnemy
        {
            public bool Active = true;
        }

        //====================================================================================================
        [Test]
        public void WaveIsNotClear_UntilEverySpawnedEnemyIsRemoved()
        {
            var tracker = new WaveEnemyTracker<FakeEnemy>();
            var a = new FakeEnemy();
            var b = new FakeEnemy();
            tracker.Add(a);
            tracker.Add(b);

            tracker.Remove(a);
            Assert.AreEqual(1, tracker.AliveCount);

            tracker.Remove(b);
            Assert.AreEqual(0, tracker.AliveCount);
        }
        //====================================================================================================
        [Test]
        public void DuplicateDeath_IsCountedOnce()
        {
            var tracker = new WaveEnemyTracker<FakeEnemy>();
            var a = new FakeEnemy();
            var b = new FakeEnemy();
            tracker.Add(a);
            tracker.Add(b);

            Assert.IsTrue(tracker.Remove(a));
            Assert.IsFalse(tracker.Remove(a));
            Assert.AreEqual(1, tracker.AliveCount);
        }
        //====================================================================================================
        [Test]
        public void EnemyNotFromThisWave_DoesNotChangeCount()
        {
            var tracker = new WaveEnemyTracker<FakeEnemy>();
            tracker.Add(new FakeEnemy());

            Assert.IsFalse(tracker.Remove(new FakeEnemy()));
            Assert.IsFalse(tracker.Remove(null));
            Assert.AreEqual(1, tracker.AliveCount);
        }
        //====================================================================================================
        [Test]
        public void AddingSameEnemyTwice_CountsOnce()
        {
            var tracker = new WaveEnemyTracker<FakeEnemy>();
            var a = new FakeEnemy();
            tracker.Add(a);
            tracker.Add(a);
            tracker.Add(null);

            Assert.AreEqual(1, tracker.AliveCount);
        }
        //====================================================================================================
        [Test]
        public void RemoveWhere_DropsEnemiesThatVanishedWithoutEvent()
        {
            var tracker = new WaveEnemyTracker<FakeEnemy>();
            var a = new FakeEnemy();
            var b = new FakeEnemy { Active = false };
            tracker.Add(a);
            tracker.Add(b);

            int removed = tracker.RemoveWhere(e => !e.Active);

            Assert.AreEqual(1, removed);
            Assert.AreEqual(1, tracker.AliveCount);
            Assert.IsTrue(tracker.Remove(a));
        }
        //====================================================================================================
        [Test]
        public void Clear_EmptiesTheWave()
        {
            var tracker = new WaveEnemyTracker<FakeEnemy>();
            tracker.Add(new FakeEnemy());
            tracker.Clear();
            Assert.AreEqual(0, tracker.AliveCount);
        }
        //====================================================================================================
    }
}
