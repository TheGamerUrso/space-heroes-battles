using System;
using System.Collections.Generic;

namespace TheGamerUrso.Core
{
    /// <summary>
    /// Keeps the list of enemies spawned by the current wave that are still alive.
    /// A wave is cleared when this is empty. Tracking instances (not a counter) means
    /// duplicate DEATH/ESCAPE events, HIT/ENTER events, or enemies not spawned by the
    /// wave can't make the count wrong.
    /// </summary>
    public class WaveEnemyTracker<T> where T : class
    {
        private readonly List<T> alive = new List<T>();

        public int AliveCount => alive.Count;

        //====================================================================================================
        public void Add(T enemy)
        {
            if (enemy != null && !alive.Contains(enemy)) alive.Add(enemy);
        }
        //====================================================================================================
        /// <summary>Returns true if the enemy belonged to this wave and was still alive.</summary>
        public bool Remove(T enemy)
        {
            return enemy != null && alive.Remove(enemy);
        }
        //====================================================================================================
        /// <summary>Drops enemies that are gone without an event (destroyed, returned to the pool). No allocations.</summary>
        public int RemoveWhere(Predicate<T> isGone)
        {
            int removed = 0;
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (isGone(alive[i]))
                {
                    alive.RemoveAt(i);
                    removed++;
                }
            }
            return removed;
        }
        //====================================================================================================
        public void Clear()
        {
            alive.Clear();
        }
        //====================================================================================================
    }
}
