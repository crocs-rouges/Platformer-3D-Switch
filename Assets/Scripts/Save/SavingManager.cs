using System;
using System.IO;
using UnityEngine;

// Author : Romain Chevalier

namespace Com.Skate.Save
{
    public static class SavingManager
    {
        private const string SAVE_FILE_NAME = "GameData.Rush";
        public static GameData CurrentSave { get; private set; }
        private static string SaveDirectoryPath => Path.Combine(Application.persistentDataPath, "SaveData");
        private static string FullSaveFilePath => Path.Combine(SaveDirectoryPath, SAVE_FILE_NAME);

        public static GameData GetCurrentData()
        {
            if (CurrentSave == null) LoadCurrentData();
            return CurrentSave;
        }

        public static void LoadCurrentData()
        {
            GameData lLoadedData = JsonReader.LoadData<GameData>(FullSaveFilePath);

            if (lLoadedData != null)
            {
                lLoadedData.EnsureInitialized();
                CurrentSave = lLoadedData;
                Debug.Log("[SavingManager] Successfully loaded GameData");
                return;
            }

            if (File.Exists(FullSaveFilePath))
            {
                // Preserve unreadable save file before initializing defaults so data isn't silently lost.
                try
                {
                    string lCorruptPath = $"{FullSaveFilePath}.corrupt_{DateTime.UtcNow.Ticks}";
                    File.Copy(FullSaveFilePath, lCorruptPath, true);
                    Debug.LogError($"[SavingManager] Existing save was unreadable; backed up to {lCorruptPath}");
                }
                catch (Exception lException)
                {
                    Debug.LogError($"[SavingManager] Failed to back up unreadable save: {lException.Message}");
                }
            }

            Debug.Log("[SavingManager] Initializing new default GameData");
            CurrentSave = new GameData();
            SaveCurrentData();
        }

        public static void SaveCurrentData()
        {
            if (CurrentSave == null) CurrentSave = new GameData();

            CurrentSave.EnsureInitialized();
            CurrentSave.UpdateTimestamp();
            JsonReader.WriteData(SaveDirectoryPath, SAVE_FILE_NAME, CurrentSave);
            Debug.Log($"[SavingManager] GameData successfully saved to disk at timestamp {CurrentSave.lastUpdatedTimestamp}.");
        }

        public static void ResetData()
        {
            Debug.LogWarning("[SavingManager] Resetting GameData to defaults!");
            CurrentSave = new GameData();
            SaveCurrentData();
        }
    }
}
