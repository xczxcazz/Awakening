using System.IO;
using Awakening.Gameplay.Beings;
using UnityEditor;
using UnityEngine;

namespace Awakening.EditorTools
{
    /// <summary>
    /// Creates the BeingStyle asset from code (no hand-written Unity YAML), on first open and from the menu
    /// Awakening > Set Up Being Style. Kept apart from ProjectBootstrap so scene work and look work do not edit
    /// the same file. Safe to re-run: an existing asset is kept, only missing materials are filled in.
    /// </summary>
    [InitializeOnLoad]
    public static class BeingStyleSetup
    {
        const string Dir = "Assets/_Awakening/Settings/Look/Resources";
        const string AssetPath = Dir + "/" + BeingStyleAsset.ResourceName + ".asset";
        const string ToyMaterialPath = "Assets/_Awakening/Art/Materials/M_Greybox.mat";
        const string LightMaterialPath = "Assets/_Awakening/Art/Materials/M_AstralAdditive.mat";

        static BeingStyleSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || File.Exists(AssetPath)) return;
                SetUp();
            };
        }

        [MenuItem("Awakening/Set Up Being Style", priority = 2)]
        public static void SetUp()
        {
            EnsureFolder("Assets/_Awakening/Settings");
            EnsureFolder("Assets/_Awakening/Settings/Look");
            EnsureFolder(Dir);
            var style = AssetDatabase.LoadAssetAtPath<BeingStyleAsset>(AssetPath);
            bool created = style == null;
            if (created)
            {
                style = ScriptableObject.CreateInstance<BeingStyleAsset>();
                AssetDatabase.CreateAsset(style, AssetPath);
            }
            if (style.toyMaterial == null) style.toyMaterial = AssetDatabase.LoadAssetAtPath<Material>(ToyMaterialPath);
            if (style.lightMaterial == null) style.lightMaterial = AssetDatabase.LoadAssetAtPath<Material>(LightMaterialPath);
            if (style.toyMaterial == null || style.lightMaterial == null)
                Debug.LogWarning("[Awakening] BeingStyle: run Awakening > Set Up Project first so M_Greybox and M_AstralAdditive exist, then this again.");
            EditorUtility.SetDirty(style);
            AssetDatabase.SaveAssets();
            if (created) Debug.Log($"[Awakening] Created {AssetPath}. Restyle beings and their light forms there.");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
