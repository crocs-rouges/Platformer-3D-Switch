using System;

// Author : Romain Chevalier

namespace Com.Skate.Save
{
    [Serializable]
    public class GameData
    {
        // Game Data
        public long lastUpdatedTimestamp;


        public GameData()
        {
            lastUpdatedTimestamp = DateTime.UtcNow.Ticks;
            EnsureInitialized();
        }

        /// <summary>
        /// Initialize All the Data for a New Save
        /// </summary>
        public void EnsureInitialized()
        {

        }

        public void UpdateTimestamp() => lastUpdatedTimestamp = DateTime.UtcNow.Ticks;

    }
}
