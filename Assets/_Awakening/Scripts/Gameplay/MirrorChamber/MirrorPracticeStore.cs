using Awakening.Core.Mirror;
using UnityEngine;

namespace Awakening.Gameplay.MirrorChamber
{
    /// <summary>
    /// Saves the Mirror Chamber practice record (visits, thoughts met) as JSON in PlayerPrefs.
    /// Practice never changes the meter and never decays; it only changes what the next visit brings.
    /// Replace with the Practice Profile save once that system exists.
    /// </summary>
    public static class MirrorPracticeStore
    {
        const string Key = "awakening.mirror.v1";
        static MirrorPractice _current;

        public static MirrorPractice Current => _current ??= Load();

        static MirrorPractice Load()
        {
            var json = PlayerPrefs.GetString(Key, string.Empty);
            var p = new MirrorPractice();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, p);
            return p;
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
        }

        /// <summary>Forget every visit (for testing; not exposed to players).</summary>
        public static void ResetPractice()
        {
            _current = new MirrorPractice();
            Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _current = null;
    }
}
