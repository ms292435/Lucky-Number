using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Poser le décor (table et fond) » : met la table de casino et le fond de salle
    /// (Assets/Art/Decor) sur les rectangles provisoires « Table » et « Background » de la scène principale.
    /// Les sprites sont générés par Tools/decor/make_decor.py.
    /// </summary>
    public static class DecorPlacer
    {
        const string TablePath = "Assets/Art/Decor/casino_table.png";
        const string BackgroundPath = "Assets/Art/Decor/casino_background.png";

        // Hauteur du bas de la table au-dessus du bord bas de la scène (le joueur, vu de dos, passe devant).
        const float TableBottom = 30f;

        [MenuItem("Lucky Number/Poser le décor (table et fond)")]
        static void Place()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var main = ui != null ? ui.transform.Find("MainScene") : null;
            if (main == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Utilise d'abord « Lucky Number > Créer l'interface ».", "OK");
                return;
            }

            int placed = 0;
            placed += Apply(main.Find("Background"), BackgroundPath, null) ? 1 : 0;
            placed += Apply(main.Find("Table"), TablePath, rt => rt.anchoredPosition = new Vector2(0f, TableBottom)) ? 1 : 0;

            EditorSceneManager.MarkSceneDirty(main.gameObject.scene);
            Selection.activeGameObject = main.gameObject;
            Debug.Log($"[Lucky Number] Décor posé ({placed}/2). Pense à sauvegarder la scène.");
        }

        static bool Apply(Transform target, string spritePath, System.Action<RectTransform> place)
        {
            if (target == null || !target.TryGetComponent<Image>(out var image))
            {
                Debug.LogWarning($"[Lucky Number] Objet introuvable pour {spritePath}.");
                return false;
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite == null && AssetImporter.GetAtPath(spritePath) is TextureImporter importer)
            {
                PixelArtImporter.Apply(importer);
                importer.SaveAndReimport();
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            }
            if (sprite == null)
            {
                Debug.LogWarning($"[Lucky Number] Sprite introuvable : {spritePath}");
                return false;
            }

            Undo.RecordObject(image, "Poser le décor");
            Undo.RecordObject(image.rectTransform, "Poser le décor");
            image.sprite = sprite;
            image.color = Color.white;

            // Le fond reste étiré sur toute la scène ; la table prend sa taille réelle (400×176).
            bool stretched = image.rectTransform.anchorMin != image.rectTransform.anchorMax;
            if (!stretched) image.SetNativeSize();
            place?.Invoke(image.rectTransform);

            var label = target.Find("PlaceholderLabel");
            if (label != null) Undo.DestroyObjectImmediate(label.gameObject);
            return true;
        }
    }
}
