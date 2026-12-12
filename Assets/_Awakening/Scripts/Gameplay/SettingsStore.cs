using Awakening.Core;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Loads and saves <see cref="PlayerPreferences"/> as JSON in PlayerPrefs.
    /// Project rule: binaural layer defaults ON; the player can opt out in settings.
    /// </summary>
    public static class SettingsStore
    {
        const string Key = "awakening.preferences.v1";
        static PlayerPreferences _current;

        public static PlayerPreferences Current => _current ??= Load();

        public static event System.Action Changed;

        public static PlayerPreferences Load()
        {
            var json = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(json)) return new PlayerPreferences();
            var p = new PlayerPreferences();
            JsonUtility.FromJsonOverwrite(json, p);
            return p;
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
