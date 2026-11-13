using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static LuckyNumber.EditorTools.GameUIBuilder;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Installer les jetons sur la table » : ajoute la zone « Tokens » sur la grande table
    /// (premier enfant de la table : sur le tapis, derrière les objets des mini-jeux) avec le composant TokenTable, et la relie au Croupier et au gros plan.
    /// La zone n'est placée qu'à sa création : ensuite, déplace-la et redimensionne-la librement, le menu n'y touche plus.
    /// </summary>
    public static class TokenTableBuilder
    {
        const string TokenPath = "Assets/Art/UI/Table/token.png";

        [MenuItem("Lucky Number/Installer les jetons sur la table", false, 19)]
        static void Install()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var normal = ui != null ? ui.transform.Find("MainScene/NormalScene") as RectTransform : null;
            var table = normal != null ? normal.Find("Table") as RectTransform : null;
            if (normal == null || table == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Table introuvable (MainScene > NormalScene > Table) : la scène doit d'abord être construite.", "OK");
                return;
            }

            var sprite = LoadTokenSprite();
            Undo.RegisterFullObjectHierarchyUndo(normal.gameObject, "Installer les jetons sur la table");

            var zone = (table.Find("Tokens") ?? normal.Find("Tokens")) as RectTransform;
            bool created = zone == null;
            if (created)
            {
                zone = Node("Tokens", normal);
                Undo.RegisterCreatedObjectUndo(zone.gameObject, "Installer les jetons sur la table");
                // Bas de la zone (le tapis où les jetons se posent) un peu sous le centre de la table, 3/4 de sa largeur.
                Vector2 tableCenter = normal.InverseTransformPoint(table.TransformPoint(table.rect.center));
                zone.anchorMin = zone.anchorMax = new Vector2(0.5f, 0.5f);
                zone.pivot = new Vector2(0.5f, 0f);
                zone.anchoredPosition = tableCenter - normal.rect.center + new Vector2(0f, -12f);
                zone.sizeDelta = new Vector2(Mathf.Round(table.rect.width * 0.75f), 120f);
            }

            // Sur le tapis, derrière les objets des mini-jeux : la zone devient le premier enfant de la table
            // (dessinée juste après le tapis, avant les cartes, la machine à sous, le gobelet et les dés).
            // Elle garde sa place et sa taille à l'écran.
            if (zone.parent != table) Undo.SetTransformParent(zone, table, true, "Installer les jetons sur la table");
            zone.SetAsFirstSibling();

            var croupier = Object.FindAnyObjectByType<CroupierView>(FindObjectsInactive.Include);
            var croupierRect = croupier != null ? croupier.transform as RectTransform : null;

            var tokens = zone.GetComponent<TokenTable>() ?? Undo.AddComponent<TokenTable>(zone.gameObject);
            var so = new SerializedObject(tokens);
            so.FindProperty("tokenSprite").objectReferenceValue = sprite;
            if (croupierRect != null) so.FindProperty("croupierTarget").objectReferenceValue = croupierRect;
            so.FindProperty("stage").objectReferenceValue = ui.GetComponentInChildren<TableStage>(true);
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(zone.gameObject.scene);
            Selection.activeGameObject = zone.gameObject;
            Debug.Log("[Lucky Number] Jetons installés sur la table" + (created ? "" : " (zone existante gardée telle quelle)") + ". Pense à sauvegarder la scène.");
        }

        static Sprite LoadTokenSprite()
        {
            AssetDatabase.ImportAsset(TokenPath);
            if (AssetImporter.GetAtPath(TokenPath) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
            {
                PixelArtImporter.Apply(importer);
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TokenPath);
            if (sprite == null) Debug.LogWarning($"[Lucky Number] Sprite du jeton introuvable : {TokenPath}");
            return sprite;
        }
    }
}
