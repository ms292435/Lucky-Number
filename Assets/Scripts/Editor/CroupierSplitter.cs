using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static LuckyNumber.EditorTools.GameUIBuilder;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Séparer le Croupier (tête et mains) » : sous l'objet Croupier, crée deux images,
    /// « Head » (en haut) et « Hands » (en bas, devant la tête), à la taille réelle de leurs dessins,
    /// avec les sprites de Assets/Art/Croupier (croupier_head.png ×1, croupier_hands.png ×1,5 comme l.ancien Croupier).
    /// L'ancienne image d'un seul bloc est masquée. Ensuite, chaque partie se déplace, se redimensionne
    /// ou change de sprite indépendamment. Peut être relancé : ne touche pas à la place des parties déjà créées.
    /// </summary>
    public static class CroupierSplitter
    {
        const string Folder = "Assets/Art/Croupier";

        [MenuItem("Lucky Number/Séparer le Croupier (tête et mains)", false, 19)]
        static void Split()
        {
            var view = Object.FindAnyObjectByType<CroupierView>(FindObjectsInactive.Include);
            if (view == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Croupier introuvable (composant CroupierView).", "OK");
                return;
            }
            var root = (RectTransform)view.transform;
            var whole = root.GetComponent<Image>();
            Undo.RegisterFullObjectHierarchyUndo(root.gameObject, "Séparer le Croupier");

            var headImage = MakePart(root, "Head", whole, $"{Folder}/croupier_head.png", 1f);
            // Les anciennes mains (dessinées pour un Croupier de 100 px affiché en 150) gardent leur agrandissement ×1,5.
            var handsImage = MakePart(root, "Hands", whole, $"{Folder}/croupier_hands.png", 1.5f);
            handsImage.transform.SetAsLastSibling(); // les mains devant la tête

            if (whole != null) whole.enabled = false;

            var so = new SerializedObject(view);
            so.FindProperty("head").objectReferenceValue = headImage;
            so.FindProperty("normalHead").objectReferenceValue = headImage.sprite;
            so.FindProperty("hands").objectReferenceValue = handsImage;
            so.FindProperty("normalHands").objectReferenceValue = handsImage.sprite;
            so.FindProperty("bribeHands").objectReferenceValue = Load($"{Folder}/croupier_hands_bribe.png");
            // Palier de colère : à 500 points, la tête énervée remplace la tête normale.
            // Un palier 500 déjà présent reçoit la nouvelle tête ; sinon il est ajouté.
            var stages = so.FindProperty("headStages");
            var angry = Load($"{Folder}/croupier_head_start_angry2.png");
            bool hasAngry = false;
            for (int i = 0; i < stages.arraySize; i++)
            {
                var existing = stages.GetArrayElementAtIndex(i);
                if (existing.FindPropertyRelative("score").intValue != 500) continue;
                existing.FindPropertyRelative("head").objectReferenceValue = angry;
                hasAngry = true;
            }
            if (angry != null && !hasAngry)
            {
                stages.InsertArrayElementAtIndex(stages.arraySize);
                var stage = stages.GetArrayElementAtIndex(stages.arraySize - 1);
                stage.FindPropertyRelative("score").intValue = 500;
                stage.FindPropertyRelative("head").objectReferenceValue = angry;
            }
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            Selection.activeGameObject = root.gameObject;
            Debug.Log("[Lucky Number] Croupier séparé en tête (Head) et mains (Hands). Pense à sauvegarder la scène.");
        }

        static Image MakePart(RectTransform root, string name, Image whole, string spritePath, float scale)
        {
            var part = root.Find(name) as RectTransform;
            bool created = part == null;
            if (created)
            {
                part = Node(name, root);
                Undo.RegisterCreatedObjectUndo(part.gameObject, "Séparer le Croupier");
            }
            var image = part.GetComponent<Image>() ?? part.gameObject.AddComponent<Image>();
            if (created || image.sprite == null) image.sprite = Load(spritePath);
            if (created && image.sprite != null)
            {
                // Taille du dessin × agrandissement : tête en haut du Croupier, mains en bas.
                var size = image.sprite.rect.size * scale;
                bool top = name == "Head";
                Place(part, new Vector2(0.5f, top ? 1f : 0f), new Vector2(0.5f, top ? 1f : 0f), Vector2.zero, size);
            }
            image.preserveAspect = whole == null || whole.preserveAspect;
            image.raycastTarget = false;
            image.color = Color.white;
            return image;
        }

        static Sprite Load(string path)
        {
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
            {
                PixelArtImporter.Apply(importer);
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning($"[Lucky Number] Sprite introuvable : {path}");
            return sprite;
        }
    }
}
