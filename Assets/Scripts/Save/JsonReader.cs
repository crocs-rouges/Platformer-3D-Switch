using System;
using System.IO;
using UnityEngine;

// Author : Romain Chevalier

namespace Com.Skate.Save
{
    /// <summary>
    /// Static helper class to read and write JSON serialized data to the local file system.
    /// Uses Unity's high-performance JsonUtility with atomic writes and error handling.
    /// </summary>
    public static class JsonReader
    {
        /// <summary>
        /// Serializes an object into formatted JSON and saves it atomically to the specified directory and file name.
        /// </summary>
        /// <typeparam name="T">Type of the object to serialize.</typeparam>
        /// <param name="pDirPath">Absolute directory path.</param>
        /// <param name="pFileName">File name including extension (e.g. GameData.Rush).</param>
        /// <param name="pData">The object instance to save.</param>
        public static void WriteData<T>(string pDirPath, string pFileName, T pData) where T : class
        {
            if (pData == null) return;

            try
            {
                if (!Directory.Exists(pDirPath))
                    Directory.CreateDirectory(pDirPath);

                string lFullPath = Path.Combine(pDirPath, pFileName);
                string lTempPath = lFullPath + ".tmp";
                string lBackupPath = lFullPath + ".bak";
                string lJsonText = JsonUtility.ToJson(pData, true);

                // Write to a temporary file first to prevent corruption if a crash occurs mid-write.
                File.WriteAllText(lTempPath, lJsonText);

                if (File.Exists(lFullPath)) File.Replace(lTempPath, lFullPath, lBackupPath, true);
                else File.Move(lTempPath, lFullPath);
            }
            catch (Exception lException)
            {
                Debug.LogError($"[JsonReader] Failed to write data to {pDirPath}/{pFileName}: {lException.Message}");
            }
        }

        /// <summary>
        /// Reads a JSON file from the given path and deserializes it into the specified object type.
        /// Falls back to the .bak file if the main file is missing or corrupted.
        /// </summary>
        /// <typeparam name="T">Target deserialized object type.</typeparam>
        /// <param name="pPath">Full file path to load.</param>
        /// <returns>The deserialized object, or null if no valid file can be parsed.</returns>
        public static T LoadData<T>(string pPath) where T : class
        {
            T lData = TryLoadFile<T>(pPath);
            if (lData != null) return lData;

            string lBackupPath = pPath + ".bak";
            if (File.Exists(lBackupPath))
            {
                Debug.LogWarning($"[JsonReader] Attempting recovery from backup: {lBackupPath}");
                return TryLoadFile<T>(lBackupPath);
            }

            return null;
        }

        private static T TryLoadFile<T>(string pPath) where T : class
        {
            if (!File.Exists(pPath)) return null;

            try
            {
                string lJsonText = File.ReadAllText(pPath);
                if (string.IsNullOrWhiteSpace(lJsonText)) return null;

                return JsonUtility.FromJson<T>(lJsonText);
            }
            catch (Exception lException)
            {
                Debug.LogError($"[JsonReader] Failed to load data from {pPath}: {lException.Message}");
                return null;
            }
        }
    }
}
