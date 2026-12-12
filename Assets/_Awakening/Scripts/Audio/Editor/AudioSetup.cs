using System.IO;
using UnityEditor;
using UnityEngine;

namespace Awakening.Audio.EditorTools
{
    /// <summary>
    /// Creates the soundscape's tuning asset from code (no hand-written Unity YAML), on first open and from
    /// the menu Awakening > Set Up Audio. Kept apart from ProjectBootstrap so scene work and audio work
    /// do not edit the same file. Safe to re-run: an existing asset is kept.
    /// </summary>
    [InitializeOnLoad]
    public static class AudioSetup
    {
        const string Dir = "Assets/_Awakening/Settings/Audio/Resources";
        const string AssetPath = Dir + "/" + AudioTuningAsset.ResourceName + ".asset";

        static AudioSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || File.Exists(AssetPath)) return;
                SetUp();
            };
        }

        [MenuItem("Awakening/Set Up Audio", priority = 1)]
        public static void SetUp()
        {
            EnsureFolder("Assets/_Awakening/Settings");
            EnsureFolder("Assets/_Awakening/Settings/Audio");
            EnsureFolder(Dir);
            if (AssetDatabase.LoadAssetAtPath<AudioTuningAsset>(AssetPath) != null) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AudioTuningAsset>(), AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Awakening] Created {AssetPath}. Tune the soundscape there.");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
