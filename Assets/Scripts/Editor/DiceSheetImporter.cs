using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Découpe la planche de dés (Assets/Art/Dice/six_sided_die.png, cases 16×16) et branche les faces
    /// sur le visuel des dés. Structure de la planche (de haut en bas) :
    /// lignes 0 à 11 = une couleur par ligne, faces 1 à 6 de gauche à droite ;
    /// lignes 12 et 13 = dés vierges ; ligne 14 = 6 images de dé en train de rouler (blanches).
    /// </summary>
    public static class DiceSheetImporter
    {
        const string SheetPath = "Assets/Art/Dice/six_sided_die.png";
        const int Cell = 16, Columns = 6, Rows = 15;

        static readonly string[] Colors =
            { "white", "grey", "red", "pink", "lightpink", "purple", "cyan", "blue", "green", "lime", "yellow", "orange" };

        // Couleur principale de chaque ligne, pour teinter les images de roulement (blanches).
        static readonly Dictionary<string, Color32> MainColors = new Dictionary<string, Color32>
        {
            { "white", new Color32(255, 255, 255, 255) },
            { "red", new Color32(255, 46, 55, 255) },
        };

        [MenuItem("Lucky Number/Couleur des dés/Rouges", false, 21)]
        static void UseRed() => SliceAndAssign("red");

        [MenuItem("Lucky Number/Couleur des dés/Blancs", false, 22)]
        static void UseWhite() => SliceAndAssign("white");

        static void SliceAndAssign(string color)
        {
            if (!Slice()) return;

            var sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToDictionary(s => s.name);
            var faces = new Sprite[6];
            for (int f = 0; f < 6; f++) sprites.TryGetValue($"{color}_{f + 1}", out faces[f]);
            var tumbles = new Sprite[6];
            for (int k = 0; k < 6; k++) sprites.TryGetValue($"tumble_{k + 1}", out tumbles[k]);

            if (faces.Any(s => s == null))
            {
                Debug.LogError($"[Lucky Number] Faces « {color} » introuvables après découpage.");
                return;
            }

            var view = Object.FindAnyObjectByType<DiceView>(FindObjectsInactive.Include);
            if (view == null)
            {
                Debug.LogWarning("[Lucky Number] Planche découpée, mais aucun visuel des dés dans la scène : " +
                                 "utilise « Lucky Number > Reconstruire la scène (déjà fait) > 6. Ajouter les visuels des mini-jeux », puis relance ce menu.");
                return;
            }

            var so = new SerializedObject(view);
            SetArray(so.FindProperty("faces"), faces);
            SetArray(so.FindProperty("tumbleFrames"), tumbles.Where(s => s != null).ToArray());
            so.FindProperty("tumbleTint").colorValue = MainColors.TryGetValue(color, out var tint) ? (Color)tint : Color.white;
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            Selection.activeObject = view;
            Debug.Log($"[Lucky Number] Dés « {color} » branchés : 6 faces et {tumbles.Count(s => s != null)} images de roulement. Pense à sauvegarder la scène.");
        }

        /// <summary>Découpe la planche en sprites nommés (rouge_1, tumble_3…). Renvoie false si la planche est absente.</summary>
        static bool Slice()
        {
            if (AssetImporter.GetAtPath(SheetPath) is not TextureImporter importer)
            {
                EditorUtility.DisplayDialog("Lucky Number", $"Planche introuvable : {SheetPath}", "OK");
                return false;
            }

            // Réglages pixel art, en mode « plusieurs sprites ».
            PixelArtImporter.Apply(importer);
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            // On garde les identifiants des sprites déjà découpés, pour ne pas casser les références existantes.
            var existing = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            var rects = new List<SpriteRect>();
            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Columns; col++)
                {
                    string name = row < Colors.Length ? $"{Colors[row]}_{col + 1}"
                        : row == Rows - 1 ? $"tumble_{col + 1}"
                        : $"blank_{Colors[(row - Colors.Length) * Columns + col]}";
                    rects.Add(new SpriteRect
                    {
                        name = name,
                        rect = new Rect(col * Cell, (Rows - 1 - row) * Cell, Cell, Cell), // l'origine est en bas à gauche
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        spriteID = existing.TryGetValue(name, out var id) ? id : GUID.Generate(),
                    });
                }
            }

            provider.SetSpriteRects(rects.ToArray());
            var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
            return true;
        }

        static void SetArray(SerializedProperty prop, Sprite[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
