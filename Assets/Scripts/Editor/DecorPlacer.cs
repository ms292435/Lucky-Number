using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Reconstruire la scène (déjà fait) > 3. Poser le décor » : met la table de casino et le fond de salle
    /// (Assets/Art/Decor) sur les rectangles provisoires « Table » et « Background » de la scène principale.
    /// Les sprites sont générés par Tools/decor/make_decor.py.
    /// Pose aussi la petite table ovale du jeu de dés (dice_table.png) dans la fenêtre des mini-jeux.
    /// </summary>
    public static class DecorPlacer
    {
        const string TablePath = "Assets/Art/Decor/casino_table.png";
        const string BackgroundPath = "Assets/Art/Decor/casino_background.png";

        // Hauteur du bas de la table au-dessus du bord bas de la scène :
        // 30 avec le joueur vu de dos devant, 4 avec le bandeau d'actions (le joueur a disparu).
        const float TableBottom = 30f;
        const float TableBottomWithActionBar = 4f;

        [MenuItem("Lucky Number/Reconstruire la scène (déjà fait)/3. Poser le décor (table et fond)", false, 102)]
        static void Place()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var main = ui != null ? ui.transform.Find("MainScene") : null;
            if (main == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Utilise d'abord « Lucky Number > Reconstruire la scène (déjà fait) > 2. Créer l'interface de base ».", "OK");
                return;
            }

            // Après « Lucky Number > Reconstruire la scène (déjà fait) > 7. Gros plan sur la table », le décor est rangé dans NormalScene.
            var scene = main.Find("NormalScene") ?? main;
            float tableBottom = scene != main ? TableBottomWithActionBar : TableBottom;

            int placed = 0;
            placed += Apply(scene.Find("Background"), BackgroundPath, null) ? 1 : 0;
            placed += Apply(scene.Find("Table"), TablePath, rt => rt.anchoredPosition = new Vector2(0f, tableBottom)) ? 1 : 0;
            placed += PlaceDiceTable(ui) ? 1 : 0;

            EditorSceneManager.MarkSceneDirty(main.gameObject.scene);
            Selection.activeGameObject = main.gameObject;
            Debug.Log($"[Lucky Number] Décor posé ({placed}/3). Pense à sauvegarder la scène.");
        }

        const string DiceTablePath = "Assets/Art/Decor/dice_table.png";

        /// <summary>Petite table ovale du jeu de dés, à la place du rectangle vert ; les dés visent l'ovale du tapis.</summary>
        static bool PlaceDiceTable(GameUI ui)
        {
            var host = GameUIBuilder.FindMiniGameHost(ui);
            var view = host != null ? host.GetComponentInChildren<DiceView>(true) : null;
            var table = view != null ? view.transform.Find("Content/Table") : null;
            if (table == null)
            {
                Debug.Log("[Lucky Number] Pas encore de visuel des dés : lance « Lucky Number > Reconstruire la scène (déjà fait) > 6. Ajouter les visuels des mini-jeux » puis relance ce menu pour leur table.");
                return false;
            }
            if (!Apply(table, DiceTablePath, null)) return false;

            var so = new SerializedObject(view);
            so.FindProperty("ovalTable").boolValue = true;
            so.FindProperty("ovalCenter").vector2Value = new Vector2(0, 8);   // tapis : centre à 52 px du haut d'une image de 120 px
            so.FindProperty("ovalRadii").vector2Value = new Vector2(147, 41);
            so.ApplyModifiedProperties();
            return true;
        }

        // ---------- Objets des mini-jeux sur la grande table ----------

        // Emplacement sur la table -> image provisoire (elle prend la taille de l'emplacement).
        // Les cartes et les dés sont composés à part, avec les mêmes assets que leurs mini-jeux.
        static readonly (string slot, string sprite)[] TableProps =
        {
            ("SlotMachine", "Assets/Art/PixelJackpot/Casino/SlotMachine.png"),
            ("Cups", "Assets/Art/UI/Table/cup.png"),
        };

        /// <summary>
        /// Menu « Lucky Number > Reconstruire la scène (déjà fait) > 9. Objets provisoires sur la table » : remplace les 4 carrés gris de la grande table
        /// (cartes, machine à sous, gobelets, dés) par des images provisoires, en attendant tes dessins.
        /// Pour mettre ton dessin : sélectionne l'objet sous Table, glisse ton sprite dans Source Image, puis Set Native Size.
        /// </summary>
        [MenuItem("Lucky Number/Reconstruire la scène (déjà fait)/9. Objets provisoires sur la table", false, 108)]
        static void PlaceTableProps()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var main = ui != null ? ui.transform.Find("MainScene") : null;
            var scene = main != null ? main.Find("NormalScene") ?? main : null;
            var table = scene != null ? scene.Find("Table") : null;
            if (table == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Grande table introuvable. Utilise d'abord « Lucky Number > Reconstruire la scène (déjà fait) > 2. Créer l'interface de base ».", "OK");
                return;
            }

            // La taille de chaque emplacement (Cards, SlotMachine, Cups, Dice) n'est jamais modifiée :
            // c'est toi qui la règles dans la scène, et l'image s'y adapte en gardant ses proportions.
            int placed = 0;
            foreach (var (slot, spritePath) in TableProps)
                if (SetSlotSprite(table.Find(slot), LoadSpriteAt(spritePath))) placed++;
            if (ComposeCards(table.Find("Cards"))) placed++;
            if (ComposeDice(table.Find("Dice"))) placed++;

            EditorSceneManager.MarkSceneDirty(table.gameObject.scene);
            Selection.activeGameObject = table.gameObject;
            Debug.Log($"[Lucky Number] Objets posés sur la table ({placed}/{TableProps.Length + 2}). " +
                      "Pour les redimensionner, change la taille de Cards, SlotMachine, Cups ou Dice. Pense à sauvegarder la scène.");
        }

        /// <summary>Une seule image : elle remplit l'emplacement sans le redimensionner, proportions gardées.</summary>
        static bool SetSlotSprite(Transform slot, Sprite sprite)
        {
            if (slot == null || sprite == null || !slot.TryGetComponent<Image>(out var image)) return false;
            ClearComposite(slot);
            Undo.RecordObject(image, "Objets de la table");
            image.enabled = true;
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return true;
        }

        /// <summary>Blackjack : un paquet face cachée (dos rouge) et deux cartes retournées, du pack de cartes pixel art.</summary>
        static bool ComposeCards(Transform slot)
        {
            var back = LoadSpriteAt("Assets/Art/Cards/backs/back_red.png");
            return Compose(slot, new List<(string, Sprite, Vector2, int)>
            {
                ("Deck1", back, new Vector2(-4, 3), 1),
                ("Deck2", back, new Vector2(-3, 2), 1),
                ("Card1", LoadSpriteAt("Assets/Art/Cards/Spades/Aspades.png"), new Vector2(22, 0), 1),
                ("Card2", LoadSpriteAt("Assets/Art/Cards/Hearts/Khearts.png"), new Vector2(40, -4), 1),
            });
        }

        /// <summary>Dés : deux dés rouges de la planche de dés (comme dans le mini-jeu).</summary>
        static bool ComposeDice(Transform slot)
        {
            const string sheet = "Assets/Art/Dice/six_sided_die.png";
            var faces = AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>().ToDictionary(s => s.name);
            faces.TryGetValue("red_5", out var five);
            faces.TryGetValue("red_3", out var three);
            if (five == null || three == null)
            {
                Debug.LogWarning("[Lucky Number] Dés rouges introuvables : lance « Lucky Number > Couleur des dés > Rouges » puis relance ce menu.");
                return false;
            }
            return Compose(slot, new List<(string, Sprite, Vector2, int)>
            {
                ("Die1", five, new Vector2(-12, 4), 2),
                ("Die2", three, new Vector2(12, -6), 2),
            });
        }

        /// <summary>
        /// Plusieurs images assemblées (positions et tailles relatives entre elles), dans un cadre « Props » qui
        /// s'ajuste à l'emplacement en gardant les proportions de l'ensemble : redimensionne l'emplacement,
        /// tout l'assemblage suit.
        /// </summary>
        static bool Compose(Transform slot, List<(string name, Sprite sprite, Vector2 pos, int scale)> parts)
        {
            if (slot == null || parts.Any(p => p.sprite == null)) return false;
            ClearComposite(slot);
            if (slot.TryGetComponent<Image>(out var slotImage)) { Undo.RecordObject(slotImage, "Objets de la table"); slotImage.enabled = false; }

            // Boîte englobante de l'assemblage, dans ses propres unités.
            var rects = parts.Select(p => new Rect(p.pos - p.sprite.rect.size * p.scale / 2f, p.sprite.rect.size * p.scale)).ToList();
            float xMin = rects.Min(r => r.xMin), yMin = rects.Min(r => r.yMin);
            float xMax = rects.Max(r => r.xMax), yMax = rects.Max(r => r.yMax);
            var size = new Vector2(xMax - xMin, yMax - yMin);

            var container = new GameObject("Props", typeof(RectTransform), typeof(AspectRatioFitter));
            Undo.RegisterCreatedObjectUndo(container, "Objets de la table");
            container.layer = slot.gameObject.layer;
            var crt = (RectTransform)container.transform;
            crt.SetParent(slot, false);
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
            var fitter = container.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = size.x / size.y;

            for (int i = 0; i < parts.Count; i++)
            {
                var go = new GameObject(parts[i].name, typeof(RectTransform), typeof(Image));
                go.layer = container.layer;
                var rt = (RectTransform)go.transform;
                rt.SetParent(crt, false);
                // Ancres en proportion du cadre : la pièce grandit et rétrécit avec lui.
                rt.anchorMin = new Vector2((rects[i].xMin - xMin) / size.x, (rects[i].yMin - yMin) / size.y);
                rt.anchorMax = new Vector2((rects[i].xMax - xMin) / size.x, (rects[i].yMax - yMin) / size.y);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var img = go.GetComponent<Image>();
                img.sprite = parts[i].sprite;
                img.raycastTarget = false;
            }
            return true;
        }

        /// <summary>Retire le texte provisoire et un ancien assemblage (y compris l'ancienne version à taille fixe).</summary>
        static void ClearComposite(Transform slot)
        {
            for (int i = slot.childCount - 1; i >= 0; i--)
            {
                var child = slot.GetChild(i);
                if (child.name == "Props" || child.name == "PlaceholderLabel" || child.name.StartsWith("Prop_"))
                    Undo.DestroyObjectImmediate(child.gameObject);
            }
        }

        static Sprite LoadSpriteAt(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null && AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                PixelArtImporter.Apply(importer);
                importer.SaveAndReimport();
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            if (sprite == null) Debug.LogWarning($"[Lucky Number] Sprite introuvable : {path}");
            return sprite;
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
