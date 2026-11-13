using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static LuckyNumber.EditorTools.GameUIBuilder;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Créer la scène de fin » : crée Assets/Scenes/Ending.unity (le casino au lever du jour,
    /// l'épilogue sur fond noir, THE END) et l'ajoute à la liste des scènes du build, après la scène du jeu.
    /// Les phrases et les durées se règlent ensuite sur l'objet « Ending » (composant EndingScreen).
    /// </summary>
    public static class EndingSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Ending.unity";
        const string IntroPath = "Assets/Scenes/Intro.unity";
        const string GamePath = "Assets/Scenes/SampleScene.unity";
        const string FontPath = "Assets/Art/Fonts/Solidus_DEMO.ttf";
        const string DawnPath = "Assets/Art/Decor/casino_dawn.png";
        const string AmbiencePath = "Assets/Audio/outside_intro.wav";

        static readonly Color Gold = new Color32(245, 214, 107, 255);
        static readonly Color Ivory = new Color32(236, 228, 207, 255);

        [MenuItem("Lucky Number/Créer la scène de fin", false, 18)]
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

            var canvasGo = new GameObject("Ending", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640, 360);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGo.transform;

            // Fond noir sur tout l'écran.
            var black = Node("Black", root);
            Stretch(black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            black.gameObject.AddComponent<Image>().color = Color.black;

            // Le casino au lever du jour (même cadrage que la façade de l'intro).
            var dawn = Node("Dawn", root);
            Stretch(dawn, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dawnImage = dawn.gameObject.AddComponent<Image>();
            dawnImage.sprite = LoadSprite(DawnPath);
            dawnImage.raycastTarget = false;
            var dawnGroup = dawn.gameObject.AddComponent<CanvasGroup>();
            dawnGroup.alpha = 0f;

            var epilogue = MakeText(root, "Epilogue", font, 7, Ivory, new Vector2(0, 0), new Vector2(420, 40));
            epilogue.horizontalOverflow = HorizontalWrapMode.Wrap;
            var theEnd = MakeText(root, "TheEnd", font, 14, Gold, new Vector2(0, 0), new Vector2(300, 20));
            theEnd.text = "THE END";
            var thanks = MakeText(root, "Thanks", font, 7, Ivory, new Vector2(0, -34), new Vector2(420, 40));
            thanks.horizontalOverflow = HorizontalWrapMode.Wrap;
            thanks.alignment = TextAnchor.UpperCenter;
            var hint = MakeText(root, "Hint", font, 7, Ivory, new Vector2(0, -150), new Vector2(300, 12));
            hint.text = "CLICK TO PLAY AGAIN";

            var ending = canvasGo.AddComponent<EndingScreen>();
            var so = new SerializedObject(ending);
            so.FindProperty("dawn").objectReferenceValue = dawnGroup;
            so.FindProperty("epilogueText").objectReferenceValue = epilogue;
            so.FindProperty("theEndText").objectReferenceValue = theEnd;
            so.FindProperty("hintText").objectReferenceValue = hint;
            so.FindProperty("thanksText").objectReferenceValue = thanks;
            so.FindProperty("ambience").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbiencePath);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild();
            Selection.activeGameObject = canvasGo;
            Debug.Log($"[Lucky Number] Scène de fin créée : {ScenePath}. Ouvre-la et lance Play pour la voir, ou gagne une partie.");
        }

        /// <summary>Ordre du build : intro, jeu, fin (les autres scènes éventuelles ensuite).</summary>
        static void AddToBuild()
        {
            var others = EditorBuildSettings.scenes.Where(s => s.path != IntroPath && s.path != GamePath && s.path != ScenePath);
            var scenes = new[] { IntroPath, GamePath, ScenePath }
                .Where(p => AssetDatabase.LoadAssetAtPath<SceneAsset>(p) != null)
                .Select(p => new EditorBuildSettingsScene(p, true))
                .Concat(others)
                .ToArray();
            EditorBuildSettings.scenes = scenes;
        }

        static Text MakeText(Transform parent, string name, Font font, int size, Color color, Vector2 pos, Vector2 boxSize)
        {
            var rt = Node(name, parent);
            Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, boxSize);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = new Color(color.r, color.g, color.b, 0f);
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        static Sprite LoadSprite(string path)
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
