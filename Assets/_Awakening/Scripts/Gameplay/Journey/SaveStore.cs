using System;
using System.IO;
using Awakening.Core.Journey;
using UnityEngine;

namespace Awakening.Gameplay.Journey
{
    /// <summary>
    /// One save slot as JSON in the player's data folder (on Windows: %USERPROFILE%\AppData\LocalLow\Awakening\Awakening\journey.json).
    /// Writes go to a temp file first and then replace the save, so a crash or power cut mid-write never loses the journey.
    /// A save that cannot be read is kept aside as journey.unreadable.json rather than deleted.
    /// </summary>
    public static class SaveStore
    {
        const string FileName = "journey.json";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool Exists => File.Exists(FilePath);

        public static GameSave Load()
        {
            string path = FilePath;
            if (!File.Exists(path)) return null;
            try
            {
                var save = new GameSave();
                JsonUtility.FromJsonOverwrite(File.ReadAllText(path), save);
                if (save.version > GameSave.CurrentVersion)
                    Debug.LogWarning($"[Awakening] Save was written by a newer build (v{save.version}); loading what this build understands.");
                JourneyFlow.Sanitize(save);
                return save;
            }
            catch (Exception e)
            {
                Debug.LogError("[Awakening] Could not read the save, keeping it aside: " + e.Message);
                try { File.Copy(path, Path.Combine(Application.persistentDataPath, "journey.unreadable.json"), true); } catch { /* best effort */ }
                return null;
            }
        }

        public static bool Write(GameSave save)
        {
            if (save == null) return false;
            string path = FilePath, tmp = path + ".tmp";
            try
            {
                save.version = GameSave.CurrentVersion;
                save.savedAtUtc = DateTime.UtcNow.ToString("o");
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(tmp, JsonUtility.ToJson(save, true));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[Awakening] Could not write the save: " + e.Message);
                return false;
            }
        }

        public static void Delete()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch (Exception e) { Debug.LogError("[Awakening] Could not delete the save: " + e.Message); }
        }
    }
}
