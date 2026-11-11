using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Reconstruire la scène (déjà fait) > 2. Créer l'interface de base » : construit l'écran de jeu d'après le croquis
    /// (bandeau, améliorations à droite, scène centrale, fenêtres), avec des rectangles provisoires
    /// étiquetés « nom + taille conseillée » à remplacer par les sprites.
    /// Résolution de référence : 640×360 (pixel art, agrandi ×3 en 1920×1080).
    /// </summary>
    public static class GameUIBuilder
    {
        const float RefWidth = 640f, RefHeight = 360f;
        const float BannerHeight = 40f, UpgradesWidth = 170f;

        static readonly Color BannerColor = new Color(0.55f, 0.45f, 0.30f, 1f);
        static readonly Color PanelColor = new Color(0.35f, 0.35f, 0.40f, 1f);
        static readonly Color SceneColor = new Color(0.22f, 0.25f, 0.22f, 1f);
        static readonly Color PropColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        static readonly Color WindowColor = new Color(0.15f, 0.15f, 0.18f, 0.95f);
        static readonly Color ButtonColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        static readonly Color LabelColor = new Color(0f, 0f, 0f, 0.55f);

        static Font font;
        static int uiLayer;

        /// <summary>Police et calque utilisés par les briques ci-dessous (à appeler avant de construire).</summary>
        internal static void InitStyle()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            uiLayer = LayerMask.NameToLayer("UI");
        }

        [MenuItem("Lucky Number/Reconstruire la scène (déjà fait)/2. Créer l'interface de base", false, 101)]
        static void Build()
        {
            var game = Object.FindAnyObjectByType<GameManager>();
            if (game == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Utilise d'abord « Lucky Number > Reconstruire la scène (déjà fait) > 1. Configurer le jeu ».", "OK");
                return;
            }

            var existing = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                if (!EditorUtility.DisplayDialog("Lucky Number",
                        "Une interface existe déjà. La supprimer et la reconstruire ? (Les sprites déjà posés dessus seront perdus.)",
                        "Reconstruire", "Annuler"))
                    return;
                Undo.DestroyObjectImmediate(existing.gameObject);
            }

            InitStyle();

            EnsureEventSystem();

            // Canvas
            var canvasGo = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Créer l'interface");
            canvasGo.layer = uiLayer;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;
            var ui = canvasGo.AddComponent<GameUI>();

            // ---------- Scène principale (au fond) ----------
            var main = Node("MainScene", root);
            Stretch(main, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-UpgradesWidth, -BannerHeight));

            Placeholder(main, "Background", "Background (room)  470×320", SceneColor, stretch: true);

            var croupier = Placeholder(main, "Croupier", "Croupier  96×96", PropColor,
                anchor: new Vector2(0.5f, 1f), pivot: new Vector2(0.5f, 1f), pos: new Vector2(0, -36), size: new Vector2(96, 96));
            var croupierView = croupier.gameObject.AddComponent<CroupierView>();
            SetRef(croupierView, "image", croupier.GetComponent<Image>());

            var table = Placeholder(main, "Table", "Table  400×110", PropColor * 0.8f,
                anchor: new Vector2(0.5f, 0f), pivot: new Vector2(0.5f, 0f), pos: new Vector2(0, 44), size: new Vector2(400, 110));
            string[] props = { "Cards", "SlotMachine", "Cups", "Dice" };
            for (int i = 0; i < props.Length; i++)
                Placeholder(table, props[i], $"{props[i]}\n48×48", PropColor,
                    anchor: new Vector2(0.5f, 0.5f), pivot: new Vector2(0.5f, 0.5f), pos: new Vector2(-150 + i * 100, 8), size: new Vector2(48, 48));

            Placeholder(main, "Player", "Player (from behind)  96×72", PropColor,
                anchor: new Vector2(0.5f, 0f), pivot: new Vector2(0.5f, 0f), pos: Vector2.zero, size: new Vector2(96, 72));

            // Tickets en haut à gauche de la scène
            var ticketsButton = MakeButton(main, "TicketsButton", "Tickets  80×40", out _,
                anchor: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f), pos: new Vector2(8, -8), size: new Vector2(80, 40));
            var ticketCount = Label(ticketsButton.transform, "Count", "x0", 14, TextAnchor.LowerRight, Color.black);
            Stretch(ticketCount.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 2), new Vector2(-4, -2));

            // Bulle de dialogue (le script reste sur le parent, toujours actif)
            var bubbleHolder = Node("DialogueBubble", main);
            Place(bubbleHolder, new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(54, -24), new Vector2(150, 48));
            var bubble = Placeholder(bubbleHolder, "Bubble", "", Color.white, stretch: true);
            var bubbleText = Label(bubble, "Line", "...", 10, TextAnchor.MiddleCenter, Color.black);
            Stretch(bubbleText.rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 4), new Vector2(-6, -4));
            var bubbleComp = bubbleHolder.gameObject.AddComponent<DialogueBubble>();
            SetRef(bubbleComp, "bubble", bubble.gameObject);
            SetRef(bubbleComp, "lineText", bubbleText);

            var message = Label(main, "Message", "", 14, TextAnchor.MiddleCenter, Color.white);
            Place(message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(320, 24));

            // ---------- Bandeau ----------
            var banner = Node("Banner", root);
            Stretch(banner, new Vector2(0, 1), Vector2.one, new Vector2(0, -BannerHeight), Vector2.zero);
            Placeholder(banner, "BannerBackground", "Banner  640×40", BannerColor, stretch: true);
            var counter = Label(banner, "Counter", "000 / 777", 24, TextAnchor.MiddleLeft, Color.white);
            Place(counter.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12, 0), new Vector2(160, 32));
            Placeholder(banner, "Suits", "Card suits row  200×28", PropColor,
                anchor: new Vector2(0.5f, 0.5f), pivot: new Vector2(0.5f, 0.5f), pos: new Vector2(-31, 0), size: new Vector2(200, 28)); // centrée entre le compteur et le panneau

            // ---------- Améliorations ----------
            var upgrades = Node("UpgradesPanel", root);
            Stretch(upgrades, new Vector2(1, 0), Vector2.one, new Vector2(-UpgradesWidth, 0), new Vector2(0, -BannerHeight));
            Placeholder(upgrades, "PanelBackground", "", PanelColor, stretch: true);
            var upTitle = Label(upgrades, "Title", "UPGRADES", 12, TextAnchor.MiddleCenter, Color.white);
            Place(upTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -2), new Vector2(160, 18));

            var types = (UpgradeType[])System.Enum.GetValues(typeof(UpgradeType));
            for (int i = 0; i < types.Length; i++)
                BuildUpgradeRow(upgrades, types[i], 22 + i * 42);

            // ---------- Fenêtres (centrées sur l'écran, au premier plan) ----------
            var windowPos = new Vector2(0, -20);

            var interruption = Window(root, "InterruptionWindow", new Vector2(260, 150), windowPos, out var intTitle);
            var intInfo = Label(interruption, "Info", "", 10, TextAnchor.UpperCenter, Color.white);
            Place(intInfo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(230, 40));
            var playButton = MakeButton(interruption, "PlayButton", "Play", out _,
                anchor: new Vector2(0.5f, 0f), pivot: new Vector2(0.5f, 0f), pos: new Vector2(-60, 12), size: new Vector2(100, 28));
            var bribeButton = MakeButton(interruption, "BribeButton", "Bribe", out var bribeText,
                anchor: new Vector2(0.5f, 0f), pivot: new Vector2(0.5f, 0f), pos: new Vector2(60, 12), size: new Vector2(100, 28));

            var miniGame = Window(root, "MiniGameWindow", new Vector2(300, 200), windowPos, out var miniTitle);
            var miniHint = Label(miniGame, "ContentHint", "Mini-game visuals go here", 9, TextAnchor.LowerCenter, LabelColor * 2f);
            Stretch(miniHint.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));

            var tickets = Window(root, "TicketsWindow", new Vector2(240, 160), windowPos, out _, "LOTTERY TICKETS");
            var ticketsInfo = Label(tickets, "Info", "", 11, TextAnchor.UpperCenter, Color.white);
            Place(ticketsInfo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -32), new Vector2(220, 50));
            var scratchButton = MakeButton(tickets, "ScratchButton", "Scratch", out _,
                anchor: new Vector2(0.5f, 0f), pivot: new Vector2(0.5f, 0f), pos: new Vector2(-55, 12), size: new Vector2(90, 28));
            var closeButton = MakeButton(tickets, "CloseButton", "Close", out _,
                anchor: new Vector2(0.5f, 0f), pivot: new Vector2(0.5f, 0f), pos: new Vector2(55, 12), size: new Vector2(90, 28));

            var final = Window(root, "FinalWindow", new Vector2(280, 170), windowPos, out _, "776! HEADS OR TAILS");
            var finalInfo = Label(final, "Info", "", 10, TextAnchor.UpperCenter, Color.white);
            Place(finalInfo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -32), new Vector2(250, 30));
            var heads = MakeButton(final, "HeadsButton", "Heads", out _,
                anchor: new Vector2(0.5f, 0.5f), pivot: new Vector2(0.5f, 0.5f), pos: new Vector2(-60, -6), size: new Vector2(100, 32));
            var tails = MakeButton(final, "TailsButton", "Tails", out _,
                anchor: new Vector2(0.5f, 0.5f), pivot: new Vector2(0.5f, 0.5f), pos: new Vector2(60, -6), size: new Vector2(100, 32));
            var trap = MakeButton(final, "TrapButton", "???", out var trapText,
                anchor: new Vector2(0.5f, 0f), pivot: new Vector2(0.5f, 0f), pos: new Vector2(0, 10), size: new Vector2(140, 24));

            var win = Window(root, "WinWindow", new Vector2(240, 120), windowPos, out _, "777! VICTORY!");
            var playAgain = MakeButton(win, "PlayAgainButton", "Play again", out _,
                anchor: new Vector2(0.5f, 0f), pivot: new Vector2(0.5f, 0f), pos: new Vector2(0, 14), size: new Vector2(120, 30));

            foreach (var w in new[] { interruption, miniGame, tickets, final, win })
                w.gameObject.SetActive(false);

            // ---------- Câblage de GameUI ----------
            var so = new SerializedObject(ui);
            SetIfExists(so, "counterText", counter);
            SetIfExists(so, "ticketCountText", ticketCount);
            SetIfExists(so, "openTicketsButton", ticketsButton);
            SetIfExists(so, "messageText", message);
            SetIfExists(so, "interruptionWindow", interruption.gameObject);
            SetIfExists(so, "interruptionTitle", intTitle);
            SetIfExists(so, "interruptionInfo", intInfo);
            SetIfExists(so, "playButton", playButton);
            SetIfExists(so, "bribeButton", bribeButton);
            SetIfExists(so, "bribeText", bribeText);
            SetIfExists(so, "miniGameWindow", miniGame.gameObject);
            SetIfExists(so, "miniGameTitle", miniTitle);
            SetIfExists(so, "ticketsWindow", tickets.gameObject);
            SetIfExists(so, "ticketsInfo", ticketsInfo);
            SetIfExists(so, "scratchButton", scratchButton);
            SetIfExists(so, "closeTicketsButton", closeButton);
            SetIfExists(so, "finalWindow", final.gameObject);
            SetIfExists(so, "finalInfo", finalInfo);
            SetIfExists(so, "headsButton", heads);
            SetIfExists(so, "tailsButton", tails);
            SetIfExists(so, "trapButton", trap);
            SetIfExists(so, "trapText", trapText);
            SetIfExists(so, "winWindow", win.gameObject);
            SetIfExists(so, "playAgainButton", playAgain);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Le prototype ne dessine plus que le contenu des mini-jeux.
            var debugUi = game.GetComponentInChildren<DebugGameUI>(true);
            if (debugUi != null)
            {
                var dso = new SerializedObject(debugUi);
                dso.FindProperty("miniGamesOnly").boolValue = true;
                dso.ApplyModifiedProperties();
            }

            EditorSceneManager.MarkSceneDirty(canvasGo.scene);
            Selection.activeGameObject = canvasGo;
            Debug.Log("[Lucky Number] Interface créée. Remplace les rectangles gris par tes sprites (Image > Source Image), puis sauvegarde la scène.", canvasGo);
        }

        // ---------- Briques ----------

        static void BuildUpgradeRow(RectTransform panel, UpgradeType type, float y)
        {
            var row = Node($"Upgrade_{type}", panel);
            row.anchorMin = new Vector2(0, 1);
            row.anchorMax = new Vector2(1, 1);
            row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0, -y);
            row.sizeDelta = new Vector2(-8, 40);
            AddImage(row, PropColor * 0.9f, raycast: false);

            var icon = Placeholder(row, "Icon", "24", PropColor * 0.6f,
                anchor: new Vector2(0f, 0.5f), pivot: new Vector2(0f, 0.5f), pos: new Vector2(4, 0), size: new Vector2(24, 24));
            var name = Label(row, "Name", type.ToString(), 10, TextAnchor.UpperLeft, Color.black);
            Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -2), new Vector2(92, 13));
            var level = Label(row, "Level", "Lv 0/4", 8, TextAnchor.UpperLeft, Color.black);
            Place(level.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -15), new Vector2(92, 11));
            var effect = Label(row, "Effect", "", 8, TextAnchor.UpperLeft, Color.black);
            Place(effect.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -26), new Vector2(92, 11));
            var buy = MakeButton(row, "BuyButton", "0", out var price,
                anchor: new Vector2(1f, 0.5f), pivot: new Vector2(1f, 0.5f), pos: new Vector2(-4, 0), size: new Vector2(34, 28));

            var comp = row.gameObject.AddComponent<UpgradeRow>();
            comp.type = type;
            comp.icon = icon.GetComponent<Image>();
            comp.nameText = name;
            comp.levelText = level;
            comp.effectText = effect;
            comp.buyButton = buy;
            comp.priceText = price;
        }

        static RectTransform Window(Transform root, string name, Vector2 size, Vector2 pos, out Text title, string titleText = "")
        {
            var w = Node(name, root);
            Place(w, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            AddImage(w, WindowColor, raycast: true); // bloque les clics derrière la fenêtre
            title = Label(w, "Title", titleText, 16, TextAnchor.MiddleCenter, Color.white);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -6), new Vector2(size.x - 16, 22));
            return w;
        }

        /// <summary>Rectangle provisoire avec une étiquette « nom + taille conseillée ».</summary>
        static RectTransform Placeholder(Transform parent, string name, string label, Color color,
            bool stretch = false, Vector2 anchor = default, Vector2 pivot = default, Vector2 pos = default, Vector2 size = default)
        {
            var rt = Node(name, parent);
            if (stretch) Stretch(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            else Place(rt, anchor, pivot, pos, size);
            AddImage(rt, color, raycast: false);
            if (!string.IsNullOrEmpty(label))
            {
                var t = Label(rt, "PlaceholderLabel", label, 9, TextAnchor.MiddleCenter, LabelColor);
                Stretch(t.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
            return rt;
        }

        internal static Button MakeButton(Transform parent, string name, string label, out Text labelText,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = Node(name, parent);
            Place(rt, anchor, pivot, pos, size);
            var image = AddImage(rt, ButtonColor, raycast: true);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            labelText = Label(rt, "Label", label, 10, TextAnchor.MiddleCenter, Color.black);
            Stretch(labelText.rectTransform, Vector2.zero, Vector2.one, new Vector2(2, 1), new Vector2(-2, -1));
            return button;
        }

        internal static Text Label(Transform parent, string name, string text, int fontSize, TextAnchor align, Color color)
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        internal static Image AddImage(RectTransform rt, Color color, bool raycast)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        internal static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = uiLayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        internal static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        internal static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        internal static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Remplit un champ s'il existe (les anciens champs de GameUI ont disparu avec le gros plan).</summary>
        static void SetIfExists(SerializedObject so, string field, Object value)
        {
            var prop = so.FindProperty(field);
            if (prop != null) prop.objectReferenceValue = value;
        }

        /// <summary>
        /// Où se jouent les mini-jeux : le tapis du gros plan (MainScene/Closeup/Felt) s'il existe,
        /// sinon l'ancienne fenêtre MiniGameWindow. Null si aucun des deux.
        /// </summary>
        internal static RectTransform FindMiniGameHost(GameUI ui)
        {
            if (ui == null) return null;
            var felt = ui.transform.Find("MainScene/Closeup/Felt") as RectTransform;
            if (felt != null) return felt;
            return ui.transform.Find("MiniGameWindow") as RectTransform;
        }

        static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Créer l'EventSystem");
        }
    }
}
