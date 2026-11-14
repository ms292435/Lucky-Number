using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Avant chaque build : calcule, pour chaque effet de la bibliothèque de sons, où commence le premier vrai bruit
    /// (pour sauter le blanc du début), et l'enregistre dans SoundLibrary.asset. La version navigateur ne peut pas
    /// faire ce calcul elle-même. Rien à lancer à la main.
    /// </summary>
    public class SoundOffsetsBaker : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => BakeAll();

        static void BakeAll()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:SoundLibrary"))
            {
                var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(AssetDatabase.GUIDToAssetPath(guid));
                if (library == null) continue;
                foreach (var entry in library.entries)
                {
                    if (entry == null || entry.clips == null) continue;
                    entry.startOffsets = new float[entry.clips.Length];
                    for (int i = 0; i < entry.clips.Length; i++)
                        entry.startOffsets[i] = SoundLibrary.ComputeStartOffset(entry.clips[i], library.silenceThreshold);
                }
                EditorUtility.SetDirty(library);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
