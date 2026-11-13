using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static LuckyNumber.EditorTools.GameUIBuilder;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Créer la scène d'introduction » : crée Assets/Scenes/Intro.unity (façade du casino,
    /// chevalet cliquable avec la présentation, porte cliquable pour entrer) et la place en premier dans la liste
    /// des scènes du build, avant la scène du jeu.
    /// </summary>
    public static class IntroSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Intro.unity";
        const string GameScenePath = "Assets/Scenes/SampleScene.unity";
        const string FontPath = "Assets/Art/Fonts/Solidus_DEMO.ttf";
        const string Decor = "Assets/Art/Decor";

        static readonly Color Gold = new Color32(245, 214, 107, 255);
        static readonly Color Ivory = new Color32(236, 228, 207, 255);
        static readonly Color Ink = new Color32(20, 10, 6, 255);

        const string IntroText =
            "A STRANGE LITTLE CASINO. ONE TABLE, ONE GAME, AND A CROUPIER...\n\n" +
            "THE HOUSE GIVES YOU POINTS. REACH 777 AND THE NIGHT IS YOURS.\n\n" +
            "NOBODY EVER HAS.";

        [MenuItem("Lucky Number/Créer la scène d'introduction", false, 18)]
        static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Lucky Number", $"{ScenePath} existe déjà. La recréer (tes modifications dedans seront perdues) ?", "Recréer", "Annuler"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var font = UpgradesPanelSkin.LoadPixelFont(FontPath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // Canvas identique à celui du jeu : 640×360, pixel perfect.
            var canvasGo = new GameObject("Intro", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640, 360);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGo.transform;

            // Façade.
            var bg = Node("Facade", root);
            Stretch(bg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bgImage = bg.gameObject.AddComponent<Image>();
            bgImage.sprite = Load($"{Decor}/casino_exterior.png");
            bgImage.raycastTarget = false;

            var door = MakeSpriteButton(root, "Door", $"{Decor}/intro_door.png", new Vector2(284, -206), new Vector2(72, 100));
            var sign = MakeSpriteButton(root, "Sign", $"{Decor}/intro_sign.png", new Vector2(196, -238), new Vector2(52, 70));

            // Indication en bas.
            var hint = MakeText(root, "Hint", font, 7, Ivory, TextAnchor.MiddleCenter);
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 14), new Vector2(400, 12));

            // Présentation : fond assombri cliquable + cadre de la boîte de dialogue.
            var panel = Node("IntroPanel", root);
            Stretch(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dim = panel.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f);
            var close = panel.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;

            var frame = Node("Frame", panel);
            Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(380, 150));
            var frameImage = frame.gameObject.AddComponent<Image>();
            frameImage.sprite = Load("Assets/Art/UI/Dialogue/dialogue_box.png", border: 8);
            frameImage.type = Image.Type.Sliced;
            frameImage.raycastTarget = false;

            // Pas de titre : juste le texte de présentation.
            var body = MakeText(frame, "Body", font, 7, Ivory, TextAnchor.UpperCenter);
            Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -18), new Vector2(340, 90));
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.text = IntroText;
            var footer = MakeText(frame, "Footer", font, 7, Gold, TextAnchor.LowerCenter);
            Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 10), new Vector2(340, 10));
            footer.text = "CLICK TO CLOSE";

            // Fondu au noir (au-dessus de tout).
            var fade = Node("Fader", root);
            Stretch(fade, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fade.gameObject.AddComponent<Image>().color = Color.black;
            var fader = fade.gameObject.AddComponent<CanvasGroup>();

            var intro = canvasGo.AddComponent<IntroScreen>();
            var so = new SerializedObject(intro);
            so.FindProperty("signButton").objectReferenceValue = sign;
            so.FindProperty("doorButton").objectReferenceValue = door;
            so.FindProperty("introPanel").objectReferenceValue = panel.gameObject;
            so.FindProperty("closePanelButton").objectReferenceValue = close;
            so.FindProperty("hintText").objectReferenceValue = hint;
            so.FindProperty("fader").objectReferenceValue = fader;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild();
            Selection.activeGameObject = canvasGo;
            Debug.Log($"[Lucky Number] Scène d'introduction créée : {ScenePath} (première scène du build). Lance-la avec Play pour tester.");
        }

        /// <summary>Intro en premier dans la liste des scènes, le jeu juste après.</summary>
        static void AddToBuild()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath && s.path != GameScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(GameScenePath, true));
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static Button MakeSpriteButton(RectTransform parent, string name, string spritePath, Vector2 topLeft, Vector2 size)
        {
            var rt = Node(name, parent);
            Place(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, size);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = Load(spritePath);
            var button = rt.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color(0.85f, 0.85f, 0.85f);   // un peu sombre au repos, pleine lumière au survol
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            button.colors = colors;
            return button;
        }

        static Text MakeText(Transform parent, string name, Font font, int size, Color color, TextAnchor align)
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
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Ink;
            shadow.effectDistance = new Vector2(1, -1);
            return text;
        }

        static Sprite Load(string path, int border = 0)
        {
            AssetDatabase.ImportAsset(path);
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
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning($"[Lucky Number] Sprite introuvable : {path}");
            return sprite;
        }
    }
}
