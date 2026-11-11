using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number » : crée les données (valeurs de la fiche de game design)
    /// et l'objet « Game » prêt à jouer dans la scène ouverte.
    /// </summary>
    public static class LuckyNumberSetup
    {
        const string DataFolder = "Assets/Data";
        const string ConfigPath = DataFolder + "/GameConfig.asset";
        const string LinesPath = DataFolder + "/CroupierLines.asset";

        [MenuItem("Lucky Number/Reconstruire la scène (déjà fait)/1. Configurer le jeu", false, 100)]
        static void SetupScene()
        {
            var config = LoadOrCreate<GameConfig>(ConfigPath, c => c.ApplyDesignDefaults());
            var lines = LoadOrCreate<CroupierLines>(LinesPath, l => l.ApplyDefaults());

            var existing = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            if (existing != null)
            {
                int added = EnsureMiniGames(existing.gameObject);
                Selection.activeGameObject = existing.gameObject;
                if (added > 0) EditorSceneManager.MarkSceneDirty(existing.gameObject.scene);
                Debug.Log(added > 0
                    ? $"[Lucky Number] {added} mini-jeu(x) ajouté(s) sous MiniGames."
                    : "[Lucky Number] La scène est déjà configurée.", existing);
                return;
            }

            var root = new GameObject("Game");
            Undo.RegisterCreatedObjectUndo(root, "Configurer Lucky Number");

            var game = root.AddComponent<GameManager>();
            var interruptions = root.AddComponent<InterruptionSystem>();
            var dialogue = root.AddComponent<CroupierDialogue>();
            root.AddComponent<DebugGameUI>();

            EnsureMiniGames(root);

            var gameSo = new SerializedObject(game);
            gameSo.FindProperty("config").objectReferenceValue = config;
            gameSo.FindProperty("interruptions").objectReferenceValue = interruptions;
            gameSo.ApplyModifiedPropertiesWithoutUndo();

            var dialogueSo = new SerializedObject(dialogue);
            dialogueSo.FindProperty("lines").objectReferenceValue = lines;
            dialogueSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log("[Lucky Number] Scène configurée. Lance le Play mode pour tester.", root);
        }

        [MenuItem("Lucky Number/Mettre à jour les noms et descriptions des améliorations", false, 1)]
        static void RefreshUpgradeTextsMenu()
        {
            int updated = RefreshUpgradeTexts();
            Debug.Log(updated >= 0
                ? $"[Lucky Number] Noms et descriptions mis à jour ({updated} amélioration(s)). Prix et valeurs inchangés."
                : $"[Lucky Number] {ConfigPath} introuvable.");
        }

        /// <summary>
        /// Recopie dans GameConfig les noms et descriptions par défaut des améliorations,
        /// sans toucher aux prix ni aux valeurs (ton équilibrage est conservé). Renvoie -1 si pas de GameConfig.
        /// </summary>
        internal static int RefreshUpgradeTexts()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config == null) return -1;

            Undo.RecordObject(config, "Textes des améliorations");
            int updated = 0;
            foreach (var def in GameConfig.DefaultUpgrades())
            {
                var existing = config.upgrades.Find(u => u != null && u.type == def.type);
                if (existing == null || (existing.displayName == def.displayName && existing.description == def.description)) continue;
                existing.displayName = def.displayName;
                existing.description = def.description;
                updated++;
            }
            if (updated > 0)
            {
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
            return updated;
        }

        [MenuItem("Lucky Number/Remettre les valeurs et textes par défaut", false, 2)]
        static void ResetDefaults()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var lines = AssetDatabase.LoadAssetAtPath<CroupierLines>(LinesPath);
            if (config == null && lines == null)
            {
                Debug.LogWarning("[Lucky Number] Aucune donnée trouvée. Utilise d'abord « Lucky Number > Reconstruire la scène (déjà fait) > 1. Configurer le jeu ».");
                return;
            }
            if (!EditorUtility.DisplayDialog("Lucky Number",
                    "Écraser GameConfig, les répliques du Croupier et les symboles de la machine à sous " +
                    "avec les valeurs et textes par défaut ?", "Écraser", "Annuler"))
                return;

            if (config != null)
            {
                Undo.RecordObject(config, "Valeurs par défaut");
                config.ApplyDesignDefaults();
                EditorUtility.SetDirty(config);
            }
            if (lines != null)
            {
                Undo.RecordObject(lines, "Répliques par défaut");
                lines.ApplyDefaults();
                EditorUtility.SetDirty(lines);
            }
            AssetDatabase.SaveAssets();

            // Machines à sous de la scène ouverte : on remet les symboles par défaut du script.
            foreach (var slot in UnityEngine.Object.FindObjectsByType<SlotMachineMiniGame>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(slot);
                var symbols = so.FindProperty("symbols");
                var defaults = SlotMachineMiniGame.DefaultSymbols;
                symbols.arraySize = defaults.Length;
                for (int i = 0; i < defaults.Length; i++)
                    symbols.GetArrayElementAtIndex(i).stringValue = defaults[i];
                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(slot.gameObject.scene);
            }
            Debug.Log("[Lucky Number] Valeurs et textes par défaut appliqués. Pense à sauvegarder la scène.");
        }

        static readonly Type[] MiniGameTypes =
        {
            typeof(BlackjackMiniGame),
            typeof(DiceMiniGame),
            typeof(ShellGameMiniGame),
            typeof(SlotMachineMiniGame),
        };

        /// <summary>Crée l'objet MiniGames si besoin et y ajoute les mini-jeux manquants.</summary>
        static int EnsureMiniGames(GameObject root)
        {
            var container = root.transform.Find("MiniGames");
            if (container == null)
            {
                var go = new GameObject("MiniGames");
                Undo.RegisterCreatedObjectUndo(go, "Ajouter MiniGames");
                go.transform.SetParent(root.transform, false);
                container = go.transform;
            }

            int added = 0;
            foreach (var type in MiniGameTypes)
            {
                if (root.GetComponentInChildren(type, true) != null) continue;
                Undo.AddComponent(container.gameObject, type);
                added++;
            }
            return added;
        }

        static T LoadOrCreate<T>(string path, Action<T> init) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            if (!AssetDatabase.IsValidFolder(DataFolder))
                AssetDatabase.CreateFolder("Assets", "Data");

            asset = ScriptableObject.CreateInstance<T>();
            init(asset);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return asset;
        }
    }
}
