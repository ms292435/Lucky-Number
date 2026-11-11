using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static LuckyNumber.EditorTools.GameUIBuilder;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Reconstruire la scène (déjà fait) > 7. Gros plan sur la table » : transforme la scène existante
    /// (sans perdre tes sprites ni tes réglages) :
    /// - retire le joueur et le bouton Tickets de la scène ;
    /// - ajoute le bandeau d'actions en bas de la scène (tous les boutons de choix y apparaissent) ;
    /// - ajoute le gros plan sur la table (zoom) où se jouent mini-jeux, tickets, pile ou face et victoire ;
    /// - déplace les visuels des mini-jeux sur le tapis du gros plan et ajoute le bonneteau ;
    /// - supprime les anciennes fenêtres.
    /// Peut être relancé sans risque.
    /// </summary>
    public static class TableStageBuilder
    {
        const string FontPath = "Assets/Art/Fonts/Solidus_DEMO.ttf";
        const float BarHeight = 40f, SceneWidth = 470f, TableBottom = 4f;

        static readonly Color Gold = new Color32(245, 214, 107, 255);
        static readonly Color Ivory = new Color32(236, 228, 207, 255);
        static readonly Color Ink = new Color32(20, 10, 6, 255);

        static readonly string[] OldWindows = { "InterruptionWindow", "MiniGameWindow", "TicketsWindow", "FinalWindow", "WinWindow" };

        [MenuItem("Lucky Number/Reconstruire la scène (déjà fait)/7. Gros plan sur la table", false, 106)]
        static void Migrate()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var main = ui != null ? ui.transform.Find("MainScene") as RectTransform : null;
            if (main == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Utilise d'abord « Lucky Number > Reconstruire la scène (déjà fait) > 2. Créer l'interface de base ».", "OK");
                return;
            }
            var font = UpgradesPanelSkin.LoadPixelFont(FontPath);
            if (font == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", $"Police introuvable : {FontPath}", "OK");
                return;
            }

            InitStyle();
            Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, "Bandeau d'actions et gros plan");

            // 1) Le joueur et l'ancien bouton Tickets disparaissent (les boutons vont dans le bandeau).
            DestroyChild(main, "Player");
            DestroyChild(main, "TicketsButton");

            // 2) La scène laisse la place au bandeau et découpe ce qui dépasse (zoom).
            main.offsetMin = new Vector2(0f, BarHeight);
            GetOrAdd<RectMask2D>(main);

            // 3) Scène normale regroupée, pour pouvoir zoomer dessus.
            var normal = FindOrCreate(main, "NormalScene");
            Stretch(normal, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var keep = new HashSet<string> { "NormalScene", "Closeup", "DialogueBubble", "Message" };
            var toMove = new List<Transform>();
            foreach (Transform child in main) if (!keep.Contains(child.name)) toMove.Add(child);
            foreach (var child in toMove) child.SetParent(normal, false);
            normal.SetAsFirstSibling();

            var background = normal.Find("Background") as RectTransform;
            if (background != null) KeepNativeHeight(background, 320f); // pas écrasé par la scène plus basse
            var table = normal.Find("Table") as RectTransform;
            if (table != null) table.anchoredPosition = new Vector2(0f, TableBottom);
            // Centre du zoom : le milieu de la grande table (bas à 4 px, 176 px de haut, scène de 280 px).
            normal.pivot = new Vector2(0.5f, (TableBottom + 88f) / (320f - BarHeight));

            // 4) Gros plan sur la table.
            var closeup = BuildCloseup(main, font, out var title, out var info, out var coin, out var ticket);

            // 5) Visuels des mini-jeux : de l'ancienne fenêtre vers le tapis du gros plan.
            var felt = closeup.Find("Felt") as RectTransform;
            var oldWindow = ui.transform.Find("MiniGameWindow");
            if (oldWindow != null)
            {
                foreach (var name in new[] { "BlackjackView", "SlotMachineView", "DiceView" })
                {
                    var view = oldWindow.Find(name) as RectTransform;
                    if (view == null) continue;
                    view.SetParent(felt, false);
                    Stretch(view, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                }
            }
            EnsureShellGameView(felt);
            AdaptViewsToTable(felt);

            // 6) Les anciennes fenêtres disparaissent.
            foreach (var name in OldWindows) DestroyChild(ui.transform, name);

            // 7) Bandeau d'actions, juste au-dessus de la scène.
            var bar = BuildActionBar(ui.transform, font);
            bar.transform.SetSiblingIndex(main.GetSiblingIndex() + 1);

            // 8) Bulle du Croupier et messages au-dessus du gros plan.
            var bubble = main.Find("DialogueBubble");
            if (bubble != null) bubble.SetAsLastSibling();
            var message = main.Find("Message")?.GetComponent<Text>();
            if (message != null)
            {
                message.transform.SetAsLastSibling();
                Style(message, font, 7, Gold, TextAnchor.MiddleCenter);
                SetShadow(message);
            }

            // 9) Zoom et câblage de GameUI.
            var stage = GetOrAdd<TableStage>(main);
            var stageSo = new SerializedObject(stage);
            stageSo.FindProperty("normalScene").objectReferenceValue = normal;
            stageSo.FindProperty("closeup").objectReferenceValue = closeup.GetComponent<CanvasGroup>();
            stageSo.ApplyModifiedPropertiesWithoutUndo();

            Undo.RecordObject(ui, "Bandeau d'actions et gros plan");
            ui.actionBar = bar;
            ui.stage = stage;
            ui.tableTitle = title;
            ui.tableInfo = info;
            ui.coinImage = coin;
            ui.ticketImage = ticket;
            ui.headsSprite = LoadSprite("Assets/Art/PixelJackpot/Coins_Cash/GoldCoin.png");
            ui.tailsSprite = LoadSprite("Assets/Art/PixelJackpot/Coins_Cash/SilverCoin.png");
            if (message != null) ui.messageText = message;
            EditorUtility.SetDirty(ui);

            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            Selection.activeGameObject = main.gameObject;
            Debug.Log("[Lucky Number] Bandeau d'actions et gros plan en place. Pense à sauvegarder la scène.");
        }

        // ---------- Dialogues en bas, boutons sur la table ----------

        /// <summary>
        /// Menu « Lucky Number > Reconstruire la scène (déjà fait) > 8. Dialogues en bas, boutons sur la table » (après le menu du gros plan) :
        /// - le bandeau du bas devient la boîte de dialogue du Croupier (texte écrit lettre par lettre) ;
        /// - les boutons de choix passent sur la table du gros plan ;
        /// - un ticket doré cliquable, en haut à gauche de la scène, ouvre les tickets ;
        /// - le Croupier passe devant la grande table, un peu plus bas, comme accoudé.
        /// Peut être relancé sans risque.
        /// </summary>
        [MenuItem("Lucky Number/Reconstruire la scène (déjà fait)/8. Dialogues en bas, boutons sur la table", false, 107)]
        static void DialogueAndTableButtons()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var main = ui != null ? ui.transform.Find("MainScene") as RectTransform : null;
            var closeup = main != null ? main.Find("Closeup") as RectTransform : null;
            var normal = main != null ? main.Find("NormalScene") as RectTransform : null;
            if (closeup == null || normal == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Utilise d'abord « Lucky Number > Reconstruire la scène (déjà fait) > 7. Gros plan sur la table ».", "OK");
                return;
            }
            var font = UpgradesPanelSkin.LoadPixelFont(FontPath);
            InitStyle();
            Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, "Dialogues en bas, boutons sur la table");

            // 1) Les boutons de choix vont sur la table, en bas du gros plan.
            var bar = closeup.Find("TableActions") as RectTransform ?? ui.transform.Find("ActionBar") as RectTransform;
            if (bar != null)
            {
                bar.SetParent(closeup, false);
                bar.name = "TableActions";
                bar.SetAsLastSibling();
                Place(bar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 12), new Vector2(440, 24));
                var barImage = bar.GetComponent<Image>();
                if (barImage != null) { barImage.enabled = false; barImage.raycastTarget = false; }
            }

            // 2) Boîte de dialogue à la place de l'ancien bandeau.
            var box = FindOrCreate(ui.transform, "DialogueBox");
            Place(box, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(SceneWidth, BarHeight));
            box.SetSiblingIndex(main.GetSiblingIndex() + 1);
            var boxImage = GetOrAdd<Image>(box);
            boxImage.sprite = LoadSprite("Assets/Art/UI/Banner/action_bar.png");
            boxImage.color = Color.white;
            boxImage.raycastTarget = true;
            var boxButton = GetOrAdd<Button>(box);
            boxButton.transition = Selectable.Transition.None; // clic = afficher la réplique entière

            var speaker = FindOrCreate(box, "Speaker");
            Place(speaker, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -6), new Vector2(120, 10));
            var speakerText = GetOrAdd<Text>(speaker);
            Style(speakerText, font, 7, Gold, TextAnchor.UpperLeft);
            speakerText.text = "CROUPIER";
            speakerText.raycastTarget = false;
            SetShadow(speakerText);

            var line = FindOrCreate(box, "Line");
            Place(line, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -17), new Vector2(450, 20));
            var lineText = GetOrAdd<Text>(line);
            Style(lineText, font, 7, Ivory, TextAnchor.UpperLeft);
            lineText.horizontalOverflow = HorizontalWrapMode.Wrap;
            lineText.raycastTarget = false;
            lineText.text = "";

            var dialogueBox = GetOrAdd<DialogueBox>(box);
            var dso = new SerializedObject(dialogueBox);
            dso.FindProperty("lineText").objectReferenceValue = lineText;
            dso.ApplyModifiedPropertiesWithoutUndo();

            // L'ancienne bulle au-dessus du Croupier n'est plus utile.
            var bubble = main.Find("DialogueBubble");
            if (bubble != null) bubble.gameObject.SetActive(false);

            // 3) Ticket doré cliquable en haut à gauche de la scène.
            var tickets = FindOrCreate(normal, "TicketsButton");
            tickets.SetAsLastSibling();
            Place(tickets, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -8), new Vector2(72, 34));
            var hit = GetOrAdd<Image>(tickets);
            hit.color = new Color(0, 0, 0, 0); // zone cliquable invisible
            hit.raycastTarget = true;

            var icon = FindOrCreate(tickets, "Icon");
            Place(icon, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(32, 32)); // 16×16 ×2
            var iconImage = GetOrAdd<Image>(icon);
            iconImage.sprite = LoadSprite("Assets/Art/PixelJackpot/Jackpot_Bonus/GoldenTicket.png");
            iconImage.raycastTarget = false;

            var count = FindOrCreate(tickets, "Count");
            Place(count, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(40, 16));
            var countText = GetOrAdd<Text>(count);
            Style(countText, font, 14, Gold, TextAnchor.MiddleLeft);
            countText.raycastTarget = false;
            SetShadow(countText);

            var ticketsButton = GetOrAdd<Button>(tickets);
            ticketsButton.targetGraphic = iconImage;
            ticketsButton.transition = Selectable.Transition.ColorTint;
            var colors = ticketsButton.colors;
            colors.highlightedColor = new Color(1f, 1f, 0.8f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            ticketsButton.colors = colors;

            // 4) Le Croupier passe devant la grande table, un peu plus bas.
            var croupier = normal.Find("Croupier") as RectTransform;
            var table = normal.Find("Table");
            if (croupier != null && table != null)
            {
                croupier.SetSiblingIndex(table.GetSiblingIndex()); // juste après la table (elle recule d'un rang)
                if (croupier.GetSiblingIndex() < table.GetSiblingIndex()) croupier.SetSiblingIndex(table.GetSiblingIndex() + 1);
                croupier.anchoredPosition = new Vector2(croupier.anchoredPosition.x, -50f);
            }

            // 5) Câblage.
            Undo.RecordObject(ui, "Dialogues en bas, boutons sur la table");
            if (bar != null) ui.actionBar = bar.GetComponent<ActionBar>();
            ui.ticketsButton = ticketsButton;
            ui.ticketsCountText = countText;
            EditorUtility.SetDirty(ui);

            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            Selection.activeGameObject = box.gameObject;
            Debug.Log("[Lucky Number] Dialogues en bas, boutons sur la table, Croupier devant la table. Pense à sauvegarder la scène.");
        }

        // ---------- Habillage de la boîte de dialogue ----------

        const string DialogueFolder = "Assets/Art/UI/Dialogue";

        /// <summary>
        /// Menu « Lucky Number > Habiller la boîte de dialogue » : écran noir à cadre or (9-slice), étiquette « CROUPIER »
        /// à cheval sur le bord haut, pointe de bulle vers le Croupier.
        /// Ne change ni la taille ni la position de la boîte. Peut être relancé sans risque.
        /// </summary>
        [MenuItem("Lucky Number/Habiller la boîte de dialogue", false, 19)]
        static void SkinDialogueBox()
        {
            var dialogueBox = Object.FindAnyObjectByType<DialogueBox>(FindObjectsInactive.Include);
            if (dialogueBox == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Boîte de dialogue introuvable : utilise d'abord « Reconstruire la scène (déjà fait) > 8. Dialogues en bas, boutons sur la table ».", "OK");
                return;
            }
            foreach (var name in new[] { "dialogue_box", "name_plate", "dialogue_tail" })
                AssetDatabase.ImportAsset($"{DialogueFolder}/{name}.png");

            var font = UpgradesPanelSkin.LoadPixelFont(FontPath);
            InitStyle();
            var box = (RectTransform)dialogueBox.transform;
            Undo.RegisterFullObjectHierarchyUndo(box.gameObject, "Habiller la boîte de dialogue");

            // Fond : cadre or étiré sans déformer les coins, à la taille actuelle de la boîte.
            var boxImage = GetOrAdd<Image>(box);
            boxImage.sprite = LoadSprite($"{DialogueFolder}/dialogue_box.png", border: 8);
            boxImage.type = Image.Type.Sliced;
            boxImage.color = Color.white;

            // Pointe de bulle au centre du bord haut (ses 4 px du bas recouvrent le liseré).
            var tail = FindOrCreate(box, "Tail");
            bool tailIsNew = tail.GetComponent<Image>() == null;
            var tailImage = GetOrAdd<Image>(tail);
            tailImage.sprite = LoadSprite($"{DialogueFolder}/dialogue_tail.png");
            tailImage.raycastTarget = false;
            if (tailIsNew) Place(tail, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0, -4), new Vector2(18, 13));

            // Étiquette du nom, à cheval sur le bord haut, avec le texte « CROUPIER » dedans.
            var plate = FindOrCreate(box, "NamePlate");
            bool plateIsNew = plate.GetComponent<Image>() == null;
            var plateImage = GetOrAdd<Image>(plate);
            plateImage.sprite = LoadSprite($"{DialogueFolder}/name_plate.png", border: 3);
            plateImage.type = Image.Type.Sliced;
            plateImage.raycastTarget = false;
            if (plateIsNew) Place(plate, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10, 7), new Vector2(64, 14));

            var speaker = box.Find("Speaker") as RectTransform ?? plate.Find("Speaker") as RectTransform ?? FindOrCreate(plate, "Speaker");
            speaker.SetParent(plate, false);
            speaker.anchorMin = Vector2.zero;
            speaker.anchorMax = Vector2.one;
            speaker.offsetMin = new Vector2(0, 1); // police 7 px : centrée visuellement sur l'étiquette
            speaker.offsetMax = Vector2.zero;
            var speakerText = GetOrAdd<Text>(speaker);
            Style(speakerText, font, 7, Gold, TextAnchor.MiddleCenter);
            speakerText.text = "CROUPIER";
            speakerText.raycastTarget = false;
            SetShadow(speakerText);
            plate.SetAsLastSibling();

            // La réplique descend un peu sous l'étiquette (seulement au premier habillage, pour garder tes réglages).
            var line = box.Find("Line") as RectTransform;
            if (line != null && plateIsNew) Place(line, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -13), new Vector2(446, 22));

            // Plus de flèche « suite » (retirée à la demande) : on supprime celle d'un ancien habillage.
            var next = box.Find("Next");
            if (next != null) Undo.DestroyObjectImmediate(next.gameObject);

            EditorSceneManager.MarkSceneDirty(box.gameObject.scene);
            Selection.activeGameObject = box.gameObject;
            Debug.Log("[Lucky Number] Boîte de dialogue habillée. Pense à sauvegarder la scène.");
        }

        // ---------- Offre de pot-de-vin ----------

        const string BribePosePath = "Assets/Art/croupier_bribe.png";

        /// <summary>
        /// Menu « Lucky Number > Installer l'offre de pot-de-vin » : le Croupier prend la pose croupier_bribe (main tendue)
        /// quand il propose le pot-de-vin, et les boutons BRIBE / NO apparaissent à droite de la boîte de dialogue
        /// (copie des boutons de la table, même style). Ne touche pas aux objets déjà en place. Peut être relancé sans risque.
        /// </summary>
        [MenuItem("Lucky Number/Installer l'offre de pot-de-vin", false, 19)]
        static void InstallBribeOffer()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var dialogueBox = Object.FindAnyObjectByType<DialogueBox>(FindObjectsInactive.Include);
            var croupier = Object.FindAnyObjectByType<CroupierView>(FindObjectsInactive.Include);
            if (ui == null || dialogueBox == null || ui.actionBar == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Boîte de dialogue ou boutons de la table introuvables : utilise d'abord « Reconstruire la scène (déjà fait) > 8. Dialogues en bas, boutons sur la table ».", "OK");
                return;
            }
            AssetDatabase.ImportAsset(BribePosePath);
            var box = (RectTransform)dialogueBox.transform;
            Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, "Installer l'offre de pot-de-vin");

            // 1) Pose « main tendue ».
            if (croupier != null)
            {
                var pose = LoadSprite(BribePosePath);
                var cso = new SerializedObject(croupier);
                cso.FindProperty("bribePose").objectReferenceValue = pose;
                cso.ApplyModifiedProperties();
            }
            else Debug.LogWarning("[Lucky Number] CroupierView introuvable : la pose main tendue n'est pas assignée.");

            // 2) Boutons de choix dans la boîte de dialogue (copie des boutons de la table, créée une seule fois).
            var choices = box.Find("Choices") as RectTransform;
            if (choices == null)
            {
                var source = (RectTransform)ui.actionBar.transform;
                choices = (RectTransform)Object.Instantiate(source.gameObject, box, false).transform;
                choices.name = "Choices";
                foreach (Transform child in choices.Cast<Transform>().ToList())
                    if (child.name.StartsWith("Action")) Object.DestroyImmediate(child.gameObject); // boutons créés en jeu
                Undo.RegisterCreatedObjectUndo(choices.gameObject, "Installer l'offre de pot-de-vin");
                Place(choices, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10, -3), new Vector2(150, 24));
            }
            choices.SetAsLastSibling();

            Undo.RecordObject(ui, "Installer l'offre de pot-de-vin");
            ui.choiceBar = choices.GetComponent<ActionBar>();
            EditorUtility.SetDirty(ui);

            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            Selection.activeGameObject = choices.gameObject;
            Debug.Log("[Lucky Number] Offre de pot-de-vin installée. Pense à sauvegarder la scène.");
        }

        // ---------- Ticket à gratter ----------

        const string TicketPath = "Assets/Art/UI/Table/lottery_ticket.png";
        const float TicketScale = 3f;

        /// <summary>
        /// Menu « Lucky Number > Mettre à jour le ticket à gratter » : pose sur la table le ticket (ton dessin,
        /// Assets/Art/UI/Table/lottery_ticket.png) et la pièce pour gratter. Les ronds gris à gratter sont
        /// détectés automatiquement dans l'image : si tu redessines le ticket, relance simplement ce menu.
        /// </summary>
        [MenuItem("Lucky Number/Mettre à jour le ticket à gratter", false, 20)]
        static void InstallScratchTicket()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var closeup = ui != null ? ui.transform.Find("MainScene/Closeup") as RectTransform : null;
            if (closeup == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Utilise d'abord « Lucky Number > Reconstruire la scène (déjà fait) > 7. Gros plan sur la table ».", "OK");
                return;
            }

            var areas = DetectGreyCircles(TicketPath);
            if (areas.Count == 0)
            {
                EditorUtility.DisplayDialog("Lucky Number",
                    $"Aucun rond gris trouvé dans {TicketPath}. Les ronds à gratter doivent être gris (environ 180, 180, 180).", "OK");
                return;
            }

            var font = UpgradesPanelSkin.LoadPixelFont(FontPath);
            var ticketSprite = LoadSprite(TicketPath);
            InitStyle();
            Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, "Ticket à gratter");

            var holder = FindOrCreate(closeup, "ScratchTicket");
            Stretch(holder, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var actions = closeup.Find("TableActions");
            holder.SetSiblingIndex(actions != null ? actions.GetSiblingIndex() : closeup.childCount - 1);
            var content = FindOrCreate(holder, "Content");
            Stretch(content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var info = FindOrCreate(content, "Info");
            Place(info, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 98), new Vector2(420, 12));
            var infoText = GetOrAdd<Text>(info);
            Style(infoText, font, 7, Ivory, TextAnchor.MiddleCenter);
            infoText.raycastTarget = false;
            SetShadow(infoText);

            var ticket = FindOrCreate(content, "Ticket");
            Vector2 ticketSize = ticketSprite != null ? ticketSprite.rect.size * TicketScale : new Vector2(300, 300);
            Place(ticket, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24, 0), ticketSize);
            var ticketImage = GetOrAdd<Image>(ticket);
            ticketImage.sprite = ticketSprite;
            ticketImage.raycastTarget = false;

            var hint = FindOrCreate(content, "Hint");
            Place(hint, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -88), new Vector2(420, 12));
            var hintText = GetOrAdd<Text>(hint);
            Style(hintText, font, 7, Gold, TextAnchor.MiddleCenter);
            hintText.raycastTarget = false;
            SetShadow(hintText);

            // La pièce, posée à droite du ticket.
            var coin = FindOrCreate(content, "Coin");
            coin.SetAsLastSibling();
            Place(coin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(158, -6), new Vector2(32, 32)); // 16×16 ×2
            var coinImage = GetOrAdd<Image>(coin);
            coinImage.sprite = LoadSprite("Assets/Art/PixelJackpot/Coins_Cash/GoldCoin.png");
            coinImage.raycastTarget = true;

            var view = GetOrAdd<ScratchTicketView>(holder);
            var coinComp = GetOrAdd<ScratchCoin>(coin);
            var cso = new SerializedObject(coinComp);
            cso.FindProperty("view").objectReferenceValue = view;
            cso.ApplyModifiedPropertiesWithoutUndo();

            var so = new SerializedObject(view);
            so.FindProperty("content").objectReferenceValue = content.gameObject;
            so.FindProperty("ticket").objectReferenceValue = ticket;
            so.FindProperty("ticketImage").objectReferenceValue = ticketImage;
            so.FindProperty("coin").objectReferenceValue = coin;
            so.FindProperty("infoText").objectReferenceValue = infoText;
            so.FindProperty("hintText").objectReferenceValue = hintText;
            so.FindProperty("scale").floatValue = TicketScale;
            so.FindProperty("sevenSprite").objectReferenceValue = LoadSprite("Assets/Art/UI/Table/ticket_seven.png");
            so.FindProperty("crossSprite").objectReferenceValue = LoadSprite("Assets/Art/UI/Table/ticket_cross.png");
            var areasProp = so.FindProperty("scratchAreas");
            areasProp.arraySize = areas.Count;
            for (int i = 0; i < areas.Count; i++) areasProp.GetArrayElementAtIndex(i).rectValue = areas[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            content.gameObject.SetActive(false);

            // L'ancien ticket doré au centre de la table n'est plus utile pendant les tickets.
            Undo.RecordObject(ui, "Ticket à gratter");
            ui.scratchView = view;
            EditorUtility.SetDirty(ui);

            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            Selection.activeGameObject = holder.gameObject;
            Debug.Log($"[Lucky Number] Ticket à gratter installé : {areas.Count} rond(s) gris détecté(s). Pense à sauvegarder la scène.");
        }

        /// <summary>
        /// Trouve les ronds gris (environ 180, 180, 180) de l'image du ticket.
        /// Rectangles en pixels de l'image, origine en bas à gauche, triés de gauche à droite.
        /// </summary>
        static List<Rect> DetectGreyCircles(string path)
        {
            var result = new List<Rect>();
            if (!System.IO.File.Exists(path)) return result;
            var tex = new Texture2D(2, 2);
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(path))) return result;

            int w = tex.width, h = tex.height;
            var pixels = tex.GetPixels32();
            var grey = new bool[w * h];
            for (int i = 0; i < pixels.Length; i++)
            {
                var c = pixels[i];
                grey[i] = c.a > 200 && c.r > 140 && c.r < 215 && Mathf.Abs(c.r - c.g) < 15 && Mathf.Abs(c.g - c.b) < 15;
            }

            var seen = new bool[w * h];
            var stack = new Stack<int>();
            for (int start = 0; start < grey.Length; start++)
            {
                if (!grey[start] || seen[start]) continue;
                int minX = w, minY = h, maxX = 0, maxY = 0, count = 0;
                seen[start] = true;
                stack.Push(start);
                while (stack.Count > 0)
                {
                    int i = stack.Pop(), x = i % w, y = i / w;
                    count++;
                    minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                    foreach (int n in new[] { i - 1, i + 1, i - w, i + w })
                    {
                        if (n < 0 || n >= grey.Length || seen[n] || !grey[n]) continue;
                        if ((n == i - 1 && x == 0) || (n == i + 1 && x == w - 1)) continue;
                        seen[n] = true;
                        stack.Push(n);
                    }
                }
                if (count >= 20) result.Add(new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1));
            }
            Object.DestroyImmediate(tex);
            result.Sort((a, b) => a.x.CompareTo(b.x));
            return result;
        }

        // ---------- Gros plan ----------

        static RectTransform BuildCloseup(RectTransform main, Font font, out Text title, out Text info, out Image coin, out Image ticket)
        {
            var closeup = FindOrCreate(main, "Closeup");
            Stretch(closeup, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            closeup.SetSiblingIndex(1); // juste après la scène normale
            var group = GetOrAdd<CanvasGroup>(closeup);
            group.alpha = 0f;
            group.blocksRaycasts = false;

            // Fond de salle (plus sombre) puis la table vue de près.
            var bg = FindOrCreate(closeup, "CloseupBackground");
            KeepNativeHeight(bg, 320f);
            var bgImage = GetOrAdd<Image>(bg);
            bgImage.sprite = LoadSprite("Assets/Art/Decor/casino_background.png");
            bgImage.color = new Color(0.7f, 0.7f, 0.7f, 1f);
            bgImage.raycastTarget = true; // bloque les clics vers la scène derrière

            var table = FindOrCreate(closeup, "CloseupTable");
            Place(table, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 276));
            var tableImage = GetOrAdd<Image>(table);
            tableImage.sprite = LoadSprite("Assets/Art/Decor/table_closeup.png");
            tableImage.raycastTarget = false;

            // Zone de jeu sur le tapis (même taille que l'ancienne fenêtre : les visuels s'y replacent tels quels).
            var felt = FindOrCreate(closeup, "Felt");
            Place(felt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(360, 260));

            title = MakeText(closeup, "TableTitle", new Vector2(0, 42), new Vector2(400, 16), font, 14, Gold);
            SetShadow(title);
            info = MakeText(closeup, "TableInfo", new Vector2(0, 18), new Vector2(340, 24), font, 7, Ivory);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;

            coin = MakeIcon(closeup, "Coin", "Assets/Art/PixelJackpot/Coins_Cash/GoldCoin.png", new Vector2(0, -34));
            ticket = MakeIcon(closeup, "TicketIcon", "Assets/Art/PixelJackpot/Jackpot_Bonus/GoldenTicket.png", new Vector2(0, -34));
            closeup.gameObject.SetActive(false);
            return closeup;
        }

        static Text MakeText(Transform parent, string name, Vector2 pos, Vector2 size, Font font, int fontSize, Color color)
        {
            var rt = FindOrCreate(parent, name);
            Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var t = GetOrAdd<Text>(rt);
            Style(t, font, fontSize, color, TextAnchor.MiddleCenter);
            t.raycastTarget = false;
            return t;
        }

        static Image MakeIcon(Transform parent, string name, string spritePath, Vector2 pos)
        {
            var rt = FindOrCreate(parent, name);
            Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(64, 64)); // 16×16 agrandi ×4
            var img = GetOrAdd<Image>(rt);
            img.sprite = LoadSprite(spritePath);
            img.raycastTarget = false;
            rt.gameObject.SetActive(false);
            return img;
        }

        // ---------- Bandeau d'actions ----------

        static ActionBar BuildActionBar(Transform canvasRoot, Font font)
        {
            var bar = FindOrCreate(canvasRoot, "ActionBar");
            Place(bar, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(SceneWidth, BarHeight));
            var bg = GetOrAdd<Image>(bar);
            bg.sprite = LoadSprite("Assets/Art/UI/Banner/action_bar.png");
            bg.color = Color.white;
            bg.raycastTarget = true;

            var row = FindOrCreate(bar, "Buttons");
            Stretch(row, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var comp = GetOrAdd<ActionBar>(bar);
            var so = new SerializedObject(comp);
            so.FindProperty("buttonRow").objectReferenceValue = row;
            so.FindProperty("font").objectReferenceValue = font;
            so.FindProperty("normalSprite").objectReferenceValue = LoadSprite("Assets/Art/UI/Upgrades/plaque_gold.png", 3);
            so.FindProperty("hoverSprite").objectReferenceValue = LoadSprite("Assets/Art/UI/Upgrades/plaque_hover.png", 3);
            so.FindProperty("pressedSprite").objectReferenceValue = LoadSprite("Assets/Art/UI/Upgrades/plaque_pressed.png", 3);
            so.FindProperty("disabledSprite").objectReferenceValue = LoadSprite("Assets/Art/UI/Upgrades/plaque_dark.png", 3);
            so.ApplyModifiedPropertiesWithoutUndo();
            return comp;
        }

        // ---------- Mini-jeux sur le tapis ----------

        /// <summary>Crée le visuel du bonneteau sur le tapis s'il n'existe pas. Renvoie true s'il vient d'être créé.</summary>
        internal static bool EnsureShellGameView(RectTransform felt)
        {
            if (felt == null || felt.Find("ShellGameView") != null) return false;
            var miniGame = Object.FindAnyObjectByType<ShellGameMiniGame>(FindObjectsInactive.Include);
            if (miniGame == null) return false;

            InitStyle();
            var holder = Node("ShellGameView", felt);
            Stretch(holder, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Undo.RegisterCreatedObjectUndo(holder.gameObject, "Visuel bonneteau");
            var content = Node("Content", holder);
            Stretch(content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var hint = Label(content, "Hint", "", 7, TextAnchor.MiddleCenter, Color.white);
            Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(330, 14));
            var cups = Node("Cups", content);
            Place(cups, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(300, 100));
            var result = Label(content, "Result", "", 7, TextAnchor.MiddleCenter, Color.white);
            Place(result.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(330, 16));

            var view = holder.gameObject.AddComponent<ShellGameView>();
            var so = new SerializedObject(view);
            so.FindProperty("miniGame").objectReferenceValue = miniGame;
            so.FindProperty("content").objectReferenceValue = content.gameObject;
            so.FindProperty("cupArea").objectReferenceValue = cups;
            so.FindProperty("cupSprite").objectReferenceValue = LoadSprite("Assets/Art/UI/Table/cup.png");
            so.FindProperty("ballSprite").objectReferenceValue = LoadSprite("Assets/Art/UI/Table/ball.png");
            so.FindProperty("hintText").objectReferenceValue = hint;
            so.FindProperty("resultText").objectReferenceValue = result;
            so.ApplyModifiedPropertiesWithoutUndo();

            var mso = new SerializedObject(miniGame);
            mso.FindProperty("hasCustomView").boolValue = true;
            mso.ApplyModifiedProperties();
            content.gameObject.SetActive(false);
            return true;
        }

        /// <summary>
        /// Adapte les visuels posés sur le tapis : leurs boutons disparaissent (le bandeau les remplace),
        /// la petite table des dés s'efface (on est déjà sur la table), les textes passent en police pixel.
        /// </summary>
        internal static void AdaptViewsToTable(RectTransform felt)
        {
            if (felt == null) return;

            foreach (var v in felt.GetComponentsInChildren<BlackjackView>(true))
                RemoveButtons(v, "Content", new[] { "HitButton", "StandButton", "ContinueButton" },
                    new[] { "hitButton", "standButton", "continueButton" });
            foreach (var v in felt.GetComponentsInChildren<SlotMachineView>(true))
                RemoveButtons(v, "Content", new[] { "StopButton", "ContinueButton" },
                    new[] { "stopButton", "stopLabel", "continueButton" });
            foreach (var v in felt.GetComponentsInChildren<DiceView>(true))
            {
                RemoveButtons(v, "Content", new[] { "GuessButtons", "ContinueButton" }, new[] { "guessPanel", "continueButton" });
                var so = new SerializedObject(v);
                so.FindProperty("guessButtons").arraySize = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                var smallTable = v.transform.Find("Content/Table")?.GetComponent<Image>();
                if (smallTable != null) smallTable.enabled = false; // la zone reste : c'est là que les dés atterrissent
            }

            var font = UpgradesPanelSkin.LoadPixelFont(FontPath);
            if (font == null) return;
            foreach (var text in felt.GetComponentsInChildren<Text>(true))
            {
                text.font = font;
                text.fontSize = 7;
                text.resizeTextForBestFit = false;
                EditorUtility.SetDirty(text);
            }
        }

        static void RemoveButtons(Component view, string contentPath, string[] objectNames, string[] fields)
        {
            var content = view.transform.Find(contentPath);
            if (content != null)
                foreach (var name in objectNames) DestroyChild(content, name);
            var so = new SerializedObject(view);
            foreach (var f in fields)
            {
                var prop = so.FindProperty(f);
                if (prop != null) prop.objectReferenceValue = null;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Utilitaires ----------

        static void DestroyChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }

        /// <summary>Étiré en largeur, collé en haut, hauteur fixe : l'image n'est pas écrasée si la zone rétrécit.</summary>
        static void KeepNativeHeight(RectTransform rt, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
        }

        static RectTransform FindOrCreate(Transform parent, string name)
        {
            var found = parent.Find(name) as RectTransform;
            return found != null ? found : Node(name, parent);
        }

        static T GetOrAdd<T>(Component c) where T : Component
        {
            var existing = c.GetComponent<T>();
            return existing != null ? existing : c.gameObject.AddComponent<T>();
        }

        static void Style(Text text, Font font, int size, Color color, TextAnchor align)
        {
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.resizeTextForBestFit = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            EditorUtility.SetDirty(text);
        }

        static void SetShadow(Text text)
        {
            var shadow = text.GetComponent<Shadow>();
            if (shadow == null || shadow is Outline) shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Ink;
            shadow.effectDistance = new Vector2(1, -1);
        }

        static Sprite LoadSprite(string path, int border = 0)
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
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning($"[Lucky Number] Sprite introuvable : {path}");
            return sprite;
        }
    }
}
