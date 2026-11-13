using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static LuckyNumber.EditorTools.GameUIBuilder;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Ajouter l'écran de démarrage (intro) » : dans la scène Intro, un écran noir avec le titre
    /// du jeu et un bouton PLAY, affiché avant la façade. Le clic sur PLAY débloque le son du navigateur (WebGL),
    /// puis la façade apparaît en fondu avec son ambiance. Recréé à l'identique si on relance le menu.
    /// </summary>
    public static class StartScreenBuilder
    {
        const string IntroPath = "Assets/Scenes/Intro.unity";
        const string FontPath = "Assets/Art/Fonts/Solidus_DEMO.ttf";
        const string Plaques = "Assets/Art/UI/Upgrades";

        static readonly Color Gold = new Color32(245, 214, 107, 255);
        static readonly Color Ink = new Color32(20, 10, 6, 255);

        [MenuItem("Lucky Number/Ajouter l'écran de démarrage (intro)", false, 18)]
        static void Build()
        {
            var scene = SceneManager.GetSceneByPath(IntroPath);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(IntroPath) == null)
                {
                    EditorUtility.DisplayDialog("Lucky Number", "Scène d'intro introuvable : utilise d'abord « Créer la scène d'introduction ».", "OK");
                    return;
                }
                scene = EditorSceneManager.OpenScene(IntroPath, OpenSceneMode.Additive);
            }

            IntroScreen intro = null;
            foreach (var root in scene.GetRootGameObjects())
                if ((intro = root.GetComponentInChildren<IntroScreen>(true)) != null) break;
            if (intro == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Composant IntroScreen introuvable dans la scène d'intro.", "OK");
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
                return;
            }

            var font = UpgradesPanelSkin.LoadPixelFont(FontPath);
            var canvas = (RectTransform)intro.transform;
            var old = canvas.Find("StartScreen");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            // Écran noir qui couvre tout (et bloque les clics sur la façade).
            var screen = Node("StartScreen", canvas);
            Stretch(screen, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            screen.gameObject.AddComponent<Image>().color = Color.black;
            screen.SetAsLastSibling();

            var title = Node("Title", screen);
            Place(title, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 24), new Vector2(400, 20));
            var titleText = title.gameObject.AddComponent<Text>();
            titleText.font = font;
            titleText.fontSize = 14;
            titleText.color = Gold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            titleText.raycastTarget = false;
            titleText.text = "THE CROUPIER'S 777";
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Ink;
            shadow.effectDistance = new Vector2(1, -1);

            // Bouton PLAY, même style que les boutons du jeu (plaques dorées).
            var play = Node("PlayButton", screen);
            Place(play, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(64, 20));
            var image = play.gameObject.AddComponent<Image>();
            image.sprite = LoadSprite($"{Plaques}/plaque_gold.png", 3);
            image.type = Image.Type.Sliced;
            var button = play.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = LoadSprite($"{Plaques}/plaque_hover.png", 3),
                pressedSprite = LoadSprite($"{Plaques}/plaque_pressed.png", 3),
                selectedSprite = image.sprite,
            };
            var label = Node("Label", play);
            Stretch(label, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var labelText = label.gameObject.AddComponent<Text>();
            labelText.font = font;
            labelText.fontSize = 7;
            labelText.color = Ink;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.raycastTarget = false;
            labelText.text = "PLAY";

            var so = new SerializedObject(intro);
            so.FindProperty("startScreen").objectReferenceValue = screen.gameObject;
            so.FindProperty("startButton").objectReferenceValue = button;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasOpen)
            {
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.CloseScene(scene, true);
                Debug.Log("[Lucky Number] Écran de démarrage ajouté à la scène d'intro (sauvegardée).");
            }
            else
            {
                Selection.activeGameObject = screen.gameObject;
                Debug.Log("[Lucky Number] Écran de démarrage ajouté à la scène d'intro. Pense à sauvegarder la scène.");
            }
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
