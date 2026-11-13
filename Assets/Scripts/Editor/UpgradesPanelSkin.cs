using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Reconstruire la scène (déjà fait) > 4. Habiller le panneau des améliorations » : applique au panneau existant
    /// les sprites de Assets/Art/UI/Upgrades (générés par Tools/ui/make_upgrade_ui.py), la police pixel Solidus,
    /// les icônes Pixel Jackpot et la disposition de l'aperçu Tools/ui/apercu_ameliorations.png.
    /// Peut être relancé sans risque.
    /// </summary>
    public static class UpgradesPanelSkin
    {
        const string UiFolder = "Assets/Art/UI/Upgrades";
        const string FontPath = "Assets/Art/Fonts/Solidus_DEMO.ttf";
        const string IconFolder = "Assets/Art/PixelJackpot";

        // Solidus est dessinée sur une grille de 7 px : nette en 7 et en 14.
        const int SmallSize = 7, TitleSize = 14;

        static readonly Color Gold = new Color32(245, 214, 107, 255);
        static readonly Color Ivory = new Color32(236, 228, 207, 255);
        static readonly Color Ink = new Color32(20, 10, 6, 255);

        // Icône Pixel Jackpot de chaque amélioration.
        static readonly Dictionary<UpgradeType, string> Icons = new Dictionary<UpgradeType, string>
        {
            { UpgradeType.Step, "Jackpot_Bonus/MultiplierX2" },
            { UpgradeType.Speed, "Lucky_Charms/Star" },
            { UpgradeType.Focus, "Lucky_Charms/Horseshoe" },
            { UpgradeType.BadLoser, "Lucky_Charms/Heart" },
            { UpgradeType.SmartScratch, "Jackpot_Bonus/ScratchCard" },
            { UpgradeType.Bribe, "Coins_Cash/MoneyBag" },
            { UpgradeType.LuckySeven, "Slot_Symbols/LuckySeven" },
        };

        class Sprites
        {
            public Sprite frame, plate, signA, signB, slot, gold, hover, pressed, dark, max, pipOn, pipOff;
        }

        [MenuItem("Lucky Number/Reconstruire la scène (déjà fait)/4. Habiller le panneau des améliorations", false, 103)]
        static void Skin()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var panel = ui != null ? ui.transform.Find("UpgradesPanel") as RectTransform : null;
            if (panel == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Utilise d'abord « Lucky Number > Reconstruire la scène (déjà fait) > 2. Créer l'interface de base ».", "OK");
                return;
            }

            var font = LoadPixelFont(FontPath);
            var s = new Sprites
            {
                frame = LoadSprite("panel_frame", border: 10),
                plate = LoadSprite("row_plate", border: 6),
                signA = LoadSprite("sign_a"),
                signB = LoadSprite("sign_b"),
                slot = LoadSprite("icon_slot"),
                gold = LoadSprite("plaque_gold", border: 3),
                hover = LoadSprite("plaque_hover", border: 3),
                pressed = LoadSprite("plaque_pressed", border: 3),
                dark = LoadSprite("plaque_dark", border: 3),
                max = LoadSprite("plaque_max", border: 3),
                pipOn = LoadSprite("pip_on"),
                pipOff = LoadSprite("pip_off"),
            };
            if (font == null || s.frame == null || s.plate == null || s.gold == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Police ou sprites introuvables dans Assets/Art (Fonts, UI/Upgrades).", "OK");
                return;
            }

            GameUIBuilder.InitStyle();
            Undo.RegisterFullObjectHierarchyUndo(panel.gameObject, "Habiller le panneau des améliorations");

            // Fond : cadre bois + liseré or + tapis (9-slice).
            var bg = panel.Find("PanelBackground")?.GetComponent<Image>();
            if (bg != null) SetSprite(bg, s.frame, sliced: true);

            // Enseigne lumineuse + titre.
            var sign = FindOrCreate(panel, "Sign");
            sign.SetSiblingIndex(bg != null ? bg.transform.GetSiblingIndex() + 1 : 0);
            GameUIBuilder.Place(sign, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -3), new Vector2(162, 26));
            var signImage = GetOrAdd<Image>(sign);
            SetSprite(signImage, s.signA, sliced: false);
            signImage.raycastTarget = false;
            var blinkSo = new SerializedObject(GetOrAdd<MarqueeBlink>(sign));
            var frames = blinkSo.FindProperty("frames");
            frames.arraySize = 2;
            frames.GetArrayElementAtIndex(0).objectReferenceValue = s.signA;
            frames.GetArrayElementAtIndex(1).objectReferenceValue = s.signB;
            blinkSo.ApplyModifiedPropertiesWithoutUndo();

            var title = panel.Find("Title")?.GetComponent<Text>();
            if (title != null)
            {
                title.transform.SetSiblingIndex(sign.GetSiblingIndex() + 1);
                GameUIBuilder.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -3), new Vector2(162, 26));
                Style(title, font, TitleSize, Gold, TextAnchor.MiddleCenter);
                title.text = "UPGRADES";
                SetShadow(title);
            }

            var rows = panel.GetComponentsInChildren<UpgradeRow>(true);
            for (int i = 0; i < rows.Length; i++) SkinRow(rows[i], i, font, s);

            BuildTooltip(ui.transform, font, s);
            LuckyNumberSetup.RefreshUpgradeTexts(); // descriptions affichées dans la bulle

            EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
            Selection.activeGameObject = panel.gameObject;
            Debug.Log("[Lucky Number] Panneau des améliorations habillé. Pense à sauvegarder la scène.");
        }

        /// <summary>
        /// Disposition d'une ligne (162×38) : icône à gauche ; à droite, le nom en haut,
        /// les lumières de niveau et la plaque du prix au milieu, l'effet en bas.
        /// </summary>
        static void SkinRow(UpgradeRow row, int index, Font font, Sprites s)
        {
            var rt = (RectTransform)row.transform;
            rt.anchoredPosition = new Vector2(0, -(32 + index * 40));
            rt.sizeDelta = new Vector2(-8, 38);
            var plateImage = row.GetComponent<Image>();
            if (plateImage != null)
            {
                SetSprite(plateImage, s.plate, sliced: true);
                plateImage.raycastTarget = true; // nécessaire pour détecter le survol (bulle d'explication)
            }

            // Vitrine de l'icône.
            var iconHolder = rt.Find("Icon") as RectTransform;
            if (iconHolder != null)
            {
                var label = iconHolder.Find("PlaceholderLabel");
                if (label != null) Object.DestroyImmediate(label.gameObject);
                GameUIBuilder.Place(iconHolder, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(5, 0), new Vector2(24, 24));
                SetSprite(iconHolder.GetComponent<Image>(), s.slot, sliced: false);

                var glyph = FindOrCreate(iconHolder, "Glyph");
                GameUIBuilder.Place(glyph, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16));
                var glyphImage = GetOrAdd<Image>(glyph);
                glyphImage.raycastTarget = false;
                if (Icons.TryGetValue(row.type, out var iconPath))
                    glyphImage.sprite = LoadAnySprite($"{IconFolder}/{iconPath}.png");
                row.icon = glyphImage;
            }

            if (row.nameText != null)
            {
                GameUIBuilder.Place(row.nameText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -3), new Vector2(124, 10));
                Style(row.nameText, font, SmallSize, Gold, TextAnchor.UpperLeft);
                SetShadow(row.nameText);
            }
            if (row.levelText != null) row.levelText.gameObject.SetActive(false);

            var pips = FindOrCreate(rt, "Pips");
            GameUIBuilder.Place(pips, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(34, -17), new Vector2(40, 5));
            row.pipContainer = pips;
            row.pipOn = s.pipOn;
            row.pipOff = s.pipOff;

            if (row.effectText != null)
            {
                GameUIBuilder.Place(row.effectText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -25), new Vector2(124, 10));
                Style(row.effectText, font, SmallSize, Ivory, TextAnchor.UpperLeft);
            }

            // Plaque du prix.
            if (row.buyButton != null)
            {
                var b = row.buyButton;
                GameUIBuilder.Place((RectTransform)b.transform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-5 - 17, -12 - 7), new Vector2(34, 14));
                SetSprite(b.image, s.gold, sliced: true);
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState
                {
                    highlightedSprite = s.hover, pressedSprite = s.pressed, selectedSprite = s.gold, disabledSprite = s.dark,
                };
                row.maxedSprite = s.max;
            }
            if (row.priceText != null)
            {
                Style(row.priceText, font, SmallSize, Ink, TextAnchor.MiddleCenter);
                var outline = row.priceText.GetComponent<Outline>();
                if (outline != null) Object.DestroyImmediate(outline); // contour de l'ancien jeton
                GameUIBuilder.Stretch(row.priceText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            row.pulseAmount = 0.04f;
            row.uppercaseNames = true;
            EditorUtility.SetDirty(row);
        }

        // ---------- Bannière du haut ----------

        const string BannerFolder = "Assets/Art/UI/Banner";

        /// <summary>
        /// Menu « Lucky Number > Reconstruire la scène (déjà fait) > 5. Habiller la bannière » : velours et liserés or, compteur dans un écran
        /// à cadre doré (police Solidus), rangée de mini-cartes, titre du jeu à droite.
        /// Sprites générés par Tools/ui/make_banner.py. Peut être relancé sans risque.
        /// </summary>
        [MenuItem("Lucky Number/Reconstruire la scène (déjà fait)/5. Habiller la bannière", false, 104)]
        static void SkinBanner()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var banner = ui != null ? ui.transform.Find("Banner") as RectTransform : null;
            if (banner == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Utilise d'abord « Lucky Number > Reconstruire la scène (déjà fait) > 2. Créer l'interface de base ».", "OK");
                return;
            }

            var font = LoadPixelFont(FontPath);
            var bgSprite = LoadSpriteAt($"{BannerFolder}/banner_bg.png");
            var plateSprite = LoadSpriteAt($"{BannerFolder}/counter_plate.png", border: 4);
            var suitsSprite = LoadSpriteAt($"{BannerFolder}/suits_strip.png");
            if (font == null || bgSprite == null || plateSprite == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Police ou sprites introuvables (Assets/Art/Fonts, Assets/Art/UI/Banner).", "OK");
                return;
            }

            GameUIBuilder.InitStyle();
            Undo.RegisterFullObjectHierarchyUndo(banner.gameObject, "Habiller la bannière");
            Undo.RecordObject(ui, "Habiller la bannière");

            // Fond : velours et liserés or, étiré sur toute la largeur.
            var bg = banner.Find("BannerBackground");
            if (bg != null)
            {
                var label = bg.Find("PlaceholderLabel");
                if (label != null) Object.DestroyImmediate(label.gameObject);
                SetSprite(bg.GetComponent<Image>(), bgSprite, sliced: false);
            }

            // Écran du compteur, juste derrière le texte.
            var counter = banner.Find("Counter")?.GetComponent<Text>();
            var plate = FindOrCreate(banner, "CounterPlate");
            plate.SetSiblingIndex(bg != null ? bg.GetSiblingIndex() + 1 : 0);
            GameUIBuilder.Place(plate, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8, 0), new Vector2(96, 30));
            var plateImage = GetOrAdd<Image>(plate);
            SetSprite(plateImage, plateSprite, sliced: true);
            plateImage.raycastTarget = false;
            if (counter != null)
            {
                counter.transform.SetSiblingIndex(plate.GetSiblingIndex() + 1);
                GameUIBuilder.Place(counter.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(17, 0), new Vector2(84, 30));
                Style(counter, font, TitleSize, Gold, TextAnchor.MiddleLeft);
                counter.supportRichText = true;
                SetShadow(counter);

                ui.counterFormat = "{0:000} / {1}"; // tout à la même taille, comme le texte d'exemple de l'éditeur
                EditorUtility.SetDirty(ui);
            }

            // Rangée de mini-cartes.
            var suits = banner.Find("Suits");
            if (suits != null && suitsSprite != null)
            {
                var label = suits.Find("PlaceholderLabel");
                if (label != null) Object.DestroyImmediate(label.gameObject);
                var suitsImage = suits.GetComponent<Image>();
                SetSprite(suitsImage, suitsSprite, sliced: false);
                suitsImage.SetNativeSize();
            }

            // Titre du jeu à droite (au-dessus du panneau des améliorations).
            var title = FindOrCreate(banner, "GameTitle");
            title.SetAsLastSibling();
            GameUIBuilder.Place(title, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6, 0), new Vector2(160, 32));
            var titleText = GetOrAdd<Text>(title);
            Style(titleText, font, TitleSize, Gold, TextAnchor.MiddleRight);
            // Nom du jeu sur deux lignes : « THE CROUPIER'S » en petit, « 777 » en grand.
            titleText.supportRichText = true;
            titleText.text = "<size=7>THE CROUPIER'S</size>\n777";
            titleText.raycastTarget = false;
            SetShadow(titleText);

            EditorSceneManager.MarkSceneDirty(banner.gameObject.scene);
            Selection.activeGameObject = banner.gameObject;
            Debug.Log("[Lucky Number] Bannière habillée. Pense à sauvegarder la scène.");
        }

        /// <summary>Bulle d'explication (150×76) : nom, description, niveau et prix. Au premier plan, ne bloque pas les clics.</summary>
        static void BuildTooltip(Transform canvasRoot, Font font, Sprites s)
        {
            var holder = FindOrCreate(canvasRoot, "UpgradeTooltip");
            GameUIBuilder.Stretch(holder, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            holder.SetAsLastSibling();

            var box = FindOrCreate(holder, "Box");
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
            box.pivot = new Vector2(1f, 0.5f);
            box.sizeDelta = new Vector2(150, 76);
            var boxImage = GetOrAdd<Image>(box);
            SetSprite(boxImage, s.plate, sliced: true);
            boxImage.raycastTarget = false;

            Text MakeText(string name, Vector2 pos, Vector2 size, Color color)
            {
                var rt = FindOrCreate(box, name);
                GameUIBuilder.Place(rt, new Vector2(0, 1), new Vector2(0, 1), pos, size);
                var t = GetOrAdd<Text>(rt);
                Style(t, font, SmallSize, color, TextAnchor.UpperLeft);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.raycastTarget = false;
                return t;
            }

            var title = MakeText("Title", new Vector2(8, -6), new Vector2(134, 10), Gold);
            SetShadow(title);
            var body = MakeText("Body", new Vector2(8, -19), new Vector2(134, 40), Ivory);
            var footer = MakeText("Footer", new Vector2(8, -63), new Vector2(134, 10), Gold);

            var tooltip = GetOrAdd<UpgradeTooltip>(holder);
            var so = new SerializedObject(tooltip);
            so.FindProperty("box").objectReferenceValue = box;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("footerText").objectReferenceValue = footer;
            so.ApplyModifiedPropertiesWithoutUndo();
            box.gameObject.SetActive(false);
        }

        // ---------- Utilitaires ----------

        static void Style(Text text, Font font, int size, Color color, TextAnchor align)
        {
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.resizeTextForBestFit = false; // une police pixel doit garder sa taille exacte
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 1f;
            EditorUtility.SetDirty(text);
        }

        static void SetShadow(Text text)
        {
            var shadow = text.GetComponent<Shadow>();
            if (shadow == null || shadow is Outline) shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Ink;
            shadow.effectDistance = new Vector2(1, -1);
        }

        static void SetSprite(Image image, Sprite sprite, bool sliced)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = Color.white;
            EditorUtility.SetDirty(image);
        }

        static RectTransform FindOrCreate(Transform parent, string name)
        {
            var found = parent.Find(name) as RectTransform;
            return found != null ? found : GameUIBuilder.Node(name, parent);
        }

        static T GetOrAdd<T>(Component c) where T : Component
        {
            var existing = c.GetComponent<T>();
            return existing != null ? existing : c.gameObject.AddComponent<T>();
        }

        /// <summary>Police pixel : rendu sans anticrénelage, pour des lettres nettes.</summary>
        internal static Font LoadPixelFont(string path)
        {
            if (AssetImporter.GetAtPath(path) is TrueTypeFontImporter importer
                && importer.fontRenderingMode != FontRenderingMode.HintedRaster)
            {
                importer.fontRenderingMode = FontRenderingMode.HintedRaster;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Font>(path);
        }

        /// <summary>Charge un sprite du panneau et règle ses bords 9-slice si demandé.</summary>
        static Sprite LoadSprite(string name, int border = 0) => LoadSpriteAt($"{UiFolder}/{name}.png", border);

        static Sprite LoadSpriteAt(string path, int border = 0)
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
            return LoadAnySprite(path);
        }

        static Sprite LoadAnySprite(string path)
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
    }
}
