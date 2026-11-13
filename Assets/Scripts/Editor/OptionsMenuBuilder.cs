using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static LuckyNumber.EditorTools.GameUIBuilder;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Ajouter le menu des options (volume) » : dans les trois scènes (intro, jeu, fin), un menu
    /// qui s'ouvre avec Espace ou Échap, avec deux curseurs (musique, effets sonores) et un bouton RESUME.
    /// Style du jeu : cadre de la boîte de dialogue, police pixel, plaques dorées. Relancer le menu le recrée à neuf.
    /// Les scènes fermées sont ouvertes, modifiées et sauvegardées ; la scène ouverte est à sauvegarder soi-même.
    /// </summary>
    public static class OptionsMenuBuilder
    {
        const string FontPath = "Assets/Art/Fonts/Solidus_DEMO.ttf";
        static readonly Color Gold = new Color32(245, 214, 107, 255);
        static readonly Color Ivory = new Color32(236, 228, 207, 255);
        static readonly Color Ink = new Color32(20, 10, 6, 255);
        static readonly Color Track = new Color32(13, 7, 9, 255);

        static readonly string[] Scenes = { "Assets/Scenes/Intro.unity", "Assets/Scenes/SampleScene.unity", "Assets/Scenes/Ending.unity" };

        [MenuItem("Lucky Number/Ajouter le menu des options (volume)", false, 19)]
        static void BuildEverywhere()
        {
            int done = 0;
            foreach (var path in Scenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
                var scene = SceneManager.GetSceneByPath(path);
                bool wasOpen = scene.IsValid() && scene.isLoaded;
                if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                var root = FindCanvas(scene);
                if (root != null)
                {
                    Build(root);
                    EnsureInput(scene, root);
                    EditorSceneManager.MarkSceneDirty(scene);
                    done++;
                }
                else Debug.LogWarning($"[Lucky Number] Pas d'interface trouvée dans {path} : menu des options non ajouté.");

                if (!wasOpen)
                {
                    EditorSceneManager.SaveScene(scene);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
            Debug.Log($"[Lucky Number] Menu des options ajouté dans {done} scène(s) (Espace ou Échap). Pense à sauvegarder la scène ouverte.");
        }

        /// <summary>Le canvas principal de la scène : celui du jeu (GameUI), de l'intro (IntroScreen) ou de la fin (EndingScreen).</summary>
        static RectTransform FindCanvas(Scene scene)
        {
            foreach (var go in scene.GetRootGameObjects())
            {
                Component c = go.GetComponentInChildren<GameUI>(true);
                if (c == null) c = go.GetComponentInChildren<IntroScreen>(true);
                if (c == null) c = go.GetComponentInChildren<EndingScreen>(true);
                if (c != null) return c.transform as RectTransform;
            }
            return null;
        }

        /// <summary>Les curseurs ont besoin de clics : raycaster sur le canvas et EventSystem dans la scène.</summary>
        static void EnsureInput(Scene scene, RectTransform root)
        {
            var canvas = root.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
            foreach (var go in scene.GetRootGameObjects())
                if (go.GetComponentInChildren<EventSystem>(true) != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);
        }

        static void Build(RectTransform root)
        {
            var font = UpgradesPanelSkin.LoadPixelFont(FontPath);
            Undo.RegisterFullObjectHierarchyUndo(root.gameObject, "Ajouter le menu des options");
            var old = root.Find("Options");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var options = Node("Options", root);
            Stretch(options, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            options.SetAsLastSibling();

            // Fond assombri sur tout l'écran (bloque les clics derrière), cadre au centre.
            var panel = Node("Panel", options);
            Stretch(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            panel.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

            var frame = Node("Frame", panel);
            Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260, 136));
            var frameImage = frame.gameObject.AddComponent<Image>();
            frameImage.sprite = LoadSprite("Assets/Art/UI/Dialogue/dialogue_box.png", 8);
            frameImage.type = Image.Type.Sliced;

            var title = MakeText(frame, "Title", font, 14, Gold, TextAnchor.UpperCenter);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(240, 16));
            title.text = "OPTIONS";

            var music = MakeRow(frame, font, "MUSIC", -40);
            var effects = MakeRow(frame, font, "SOUND EFFECTS", -64);

            // Bouton RESUME.
            var resume = Node("ResumeButton", frame);
            Place(resume, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(64, 20));
            var resumeImage = resume.gameObject.AddComponent<Image>();
            resumeImage.sprite = LoadSprite("Assets/Art/UI/Upgrades/plaque_gold.png", 3);
            resumeImage.type = Image.Type.Sliced;
            var resumeButton = resume.gameObject.AddComponent<Button>();
            resumeButton.targetGraphic = resumeImage;
            resumeButton.transition = Selectable.Transition.SpriteSwap;
            resumeButton.spriteState = new SpriteState
            {
                highlightedSprite = LoadSprite("Assets/Art/UI/Upgrades/plaque_hover.png", 3),
                pressedSprite = LoadSprite("Assets/Art/UI/Upgrades/plaque_pressed.png", 3),
                selectedSprite = resumeImage.sprite,
            };
            var resumeLabel = MakeText(resume, "Label", font, 7, Ink, TextAnchor.MiddleCenter, shadow: false);
            Stretch(resumeLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            resumeLabel.text = "RESUME";

            var hint = MakeText(frame, "Hint", font, 7, Ivory, TextAnchor.LowerCenter);
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 8), new Vector2(240, 10));
            hint.text = "SPACE OR ESC TO CLOSE";

            var menu = options.gameObject.AddComponent<OptionsMenu>();
            var so = new SerializedObject(menu);
            so.FindProperty("panel").objectReferenceValue = panel.gameObject;
            so.FindProperty("musicSlider").objectReferenceValue = music;
            so.FindProperty("effectsSlider").objectReferenceValue = effects;
            so.FindProperty("resumeButton").objectReferenceValue = resumeButton;
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);

        }

        /// <summary>Une ligne : libellé à gauche, curseur à droite (rail sombre, remplissage or, poignée dorée).</summary>
        static Slider MakeRow(RectTransform frame, Font font, string label, float y)
        {
            var text = MakeText(frame, label.Replace(" ", "") + "Label", font, 7, Ivory, TextAnchor.MiddleLeft);
            Place(text.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16, y), new Vector2(100, 12));
            text.rectTransform.pivot = new Vector2(0f, 0.5f);
            text.text = label;

            var sliderRt = Node(label.Replace(" ", "") + "Slider", frame);
            Place(sliderRt, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-18, y), new Vector2(110, 10));
            var slider = sliderRt.gameObject.AddComponent<Slider>();

            var bg = Node("Background", sliderRt);
            Stretch(bg, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero);
            bg.gameObject.AddComponent<Image>().color = Track;

            var fillArea = Node("Fill Area", sliderRt);
            Stretch(fillArea, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero);
            var fill = Node("Fill", fillArea);
            Stretch(fill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.gameObject.AddComponent<Image>().color = Gold;

            var handleArea = Node("Handle Slide Area", sliderRt);
            Stretch(handleArea, Vector2.zero, Vector2.one, new Vector2(4, 0), new Vector2(-4, 0));
            var handle = Node("Handle", handleArea);
            handle.sizeDelta = new Vector2(8, 0);
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(0f, 1f);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.sprite = LoadSprite("Assets/Art/UI/Upgrades/plaque_gold.png", 3);
            handleImage.type = Image.Type.Sliced;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        static Text MakeText(Transform parent, string name, Font font, int size, Color color, TextAnchor align, bool shadow = true)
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
