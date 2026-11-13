using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static LuckyNumber.EditorTools.GameUIBuilder;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Ajouter l'aide du blackjack » : un petit bouton « ? » en haut à droite du tapis du blackjack,
    /// qui ouvre une fenêtre avec les règles en quelques lignes (un clic la referme). Visible seulement pendant le blackjack.
    /// Relancer le menu recrée l'aide (le texte se modifie ensuite sur Help > Panel > Frame > Rules).
    /// </summary>
    public static class BlackjackHelpBuilder
    {
        const string FontPath = "Assets/Art/Fonts/Solidus_DEMO.ttf";

        static readonly Color Gold = new Color32(245, 214, 107, 255);
        static readonly Color Ivory = new Color32(236, 228, 207, 255);
        static readonly Color Ink = new Color32(20, 10, 6, 255);

        const string Rules =
            "GET CLOSER TO 21 THAN THE CROUPIER, WITHOUT GOING OVER.\n\n" +
            "CARDS 2 TO 10 ARE WORTH THEIR NUMBER. J, Q AND K ARE WORTH 10. AN ACE IS WORTH 1 OR 11.\n\n" +
            "HIT: TAKE ONE MORE CARD.\n" +
            "STAND: KEEP YOUR HAND. THE CROUPIER THEN DRAWS UNTIL HE HAS AT LEAST 17.\n\n" +
            "OVER 21, YOU LOSE. A TIE MEANS A NEW HAND.";

        [MenuItem("Lucky Number/Ajouter l'aide du blackjack", false, 19)]
        static void Build()
        {
            var view = Object.FindAnyObjectByType<BlackjackView>(FindObjectsInactive.Include);
            var content = view != null ? view.transform.Find("Content") as RectTransform : null;
            if (content == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Blackjack introuvable (BlackjackView > Content).", "OK");
                return;
            }
            var font = UpgradesPanelSkin.LoadPixelFont(FontPath);
            Undo.RegisterFullObjectHierarchyUndo(content.gameObject, "Ajouter l'aide du blackjack");
            var old = content.Find("Help");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var help = Node("Help", content);
            Stretch(help, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            help.SetAsLastSibling();

            // Bouton « ? », plaque dorée comme les autres boutons.
            var button = Node("HelpButton", help);
            Place(button, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14, -26), new Vector2(18, 18));
            var buttonImage = button.gameObject.AddComponent<Image>();
            buttonImage.sprite = LoadSprite("Assets/Art/UI/Upgrades/plaque_gold.png", 3);
            buttonImage.type = Image.Type.Sliced;
            var openButton = button.gameObject.AddComponent<Button>();
            openButton.targetGraphic = buttonImage;
            openButton.transition = Selectable.Transition.SpriteSwap;
            openButton.spriteState = new SpriteState
            {
                highlightedSprite = LoadSprite("Assets/Art/UI/Upgrades/plaque_hover.png", 3),
                pressedSprite = LoadSprite("Assets/Art/UI/Upgrades/plaque_pressed.png", 3),
                selectedSprite = buttonImage.sprite,
            };
            var mark = MakeText(button, "Label", font, 7, Ink, TextAnchor.MiddleCenter, false);
            Stretch(mark.rectTransform, Vector2.zero, Vector2.one, new Vector2(1, 0), Vector2.zero);
            mark.text = "?";

            // Fenêtre : fond assombri sur tout le tapis (clic = fermer), cadre de la boîte de dialogue, règles.
            var panel = Node("Panel", help);
            Stretch(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dim = panel.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);
            var closeButton = panel.gameObject.AddComponent<Button>();
            closeButton.transition = Selectable.Transition.None;

            var frame = Node("Frame", panel);
            Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 196));
            var frameImage = frame.gameObject.AddComponent<Image>();
            frameImage.sprite = LoadSprite("Assets/Art/UI/Dialogue/dialogue_box.png", 8);
            frameImage.type = Image.Type.Sliced;
            frameImage.raycastTarget = false;

            var title = MakeText(frame, "Title", font, 14, Gold, TextAnchor.UpperCenter, true);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(290, 16));
            title.text = "BLACKJACK";
            var rules = MakeText(frame, "Rules", font, 7, Ivory, TextAnchor.UpperLeft, true);
            Place(rules.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -32), new Vector2(290, 130));
            rules.horizontalOverflow = HorizontalWrapMode.Wrap;
            rules.text = Rules;
            var footer = MakeText(frame, "Footer", font, 7, Gold, TextAnchor.LowerCenter, true);
            Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 10), new Vector2(290, 10));
            footer.text = "CLICK TO CLOSE";

            var popup = help.gameObject.AddComponent<HelpPopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("openButton").objectReferenceValue = openButton;
            so.FindProperty("panel").objectReferenceValue = panel.gameObject;
            so.FindProperty("closeButton").objectReferenceValue = closeButton;
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(content.gameObject.scene);
            Selection.activeGameObject = button.gameObject;
            Debug.Log("[Lucky Number] Aide du blackjack ajoutée (bouton « ? » en haut à droite du tapis). Pense à sauvegarder la scène.");
        }

        static Text MakeText(Transform parent, string name, Font font, int size, Color color, TextAnchor align, bool shadow)
        {
            var rt = Node(name, parent);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            if (shadow)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = Ink;
                s.effectDistance = new Vector2(1, -1);
            }
            return text;
        }

        static Sprite LoadSprite(string path, int border)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                var wanted = new Vector4(border, border, border, border);
                if (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != wanted)
                {
                    PixelArtImporter.Apply(importer);
                    importer.spriteBorder = wanted;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
