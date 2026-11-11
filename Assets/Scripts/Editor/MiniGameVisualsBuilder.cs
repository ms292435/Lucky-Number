using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static LuckyNumber.EditorTools.GameUIBuilder;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Reconstruire la scène (déjà fait) > 6. Ajouter les visuels des mini-jeux » : construit dans la fenêtre MiniGameWindow
    /// les visuels du blackjack (cartes de Assets/Art/Cards) et de la machine à sous
    /// (symboles de Assets/Art/PixelJackpot/Slot_Symbols), et y branche les sprites.
    /// Peut être relancé : les anciens visuels sont remplacés.
    /// </summary>
    public static class MiniGameVisualsBuilder
    {
        const string CardsFolder = "Assets/Art/Cards";
        const string SlotFolder = "Assets/Art/PixelJackpot/Slot_Symbols";
        static readonly Vector2 WindowSize = new Vector2(360, 260);

        static readonly Color ReelColor = new Color(0.08f, 0.08f, 0.1f, 1f);
        static readonly Color PaylineColor = new Color(0.9f, 0.15f, 0.15f, 0.8f);

        // Ordre des couleurs dans BlackjackMiniGame : 0 pique, 1 cœur, 2 carreau, 3 trèfle.
        static readonly string[] SuitFolders = { "Spades", "Hearts", "Diamonds", "Clubs" };

        // Symboles texte du mini-jeu -> fichiers du pack Pixel Jackpot.
        static readonly Dictionary<string, string> SlotSprites = new Dictionary<string, string>
        {
            { "7", "LuckySeven" }, { "Cherry", "Cherries" }, { "Bell", "Bell" }, { "BAR", "Bar" }, { "Lemon", "Lemon" },
        };

        [MenuItem("Lucky Number/Reconstruire la scène (déjà fait)/6. Ajouter les visuels des mini-jeux", false, 105)]
        static void Build()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var host = FindMiniGameHost(ui);
            if (host == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Utilise d'abord « Lucky Number > Reconstruire la scène (déjà fait) > 2. Créer l'interface de base ».", "OK");
                return;
            }

            var blackjack = Object.FindAnyObjectByType<BlackjackMiniGame>(FindObjectsInactive.Include);
            var slots = Object.FindAnyObjectByType<SlotMachineMiniGame>(FindObjectsInactive.Include);
            var dice = Object.FindAnyObjectByType<DiceMiniGame>(FindObjectsInactive.Include);
            if (blackjack == null || slots == null || dice == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "Mini-jeux introuvables. Relance « Lucky Number > Reconstruire la scène (déjà fait) > 1. Configurer le jeu ».", "OK");
                return;
            }

            InitStyle();
            var window = host;
            bool onTable = window.name == "Felt";
            Undo.RecordObject(window, "Visuels des mini-jeux");
            if (!onTable) window.sizeDelta = WindowSize; // ancienne fenêtre : on l'agrandit pour les cartes

            var hint = window.Find("ContentHint");
            if (hint != null) Undo.DestroyObjectImmediate(hint.gameObject);

            // On n'ajoute que les visuels absents : ceux déjà là (et tes réglages) ne sont pas touchés.
            // Pour reconstruire un visuel, supprime-le dans la Hierarchy puis relance ce menu.
            int missing = 0;
            var added = new List<string>();
            if (window.Find("BlackjackView") == null) { BuildBlackjack(window, blackjack, ref missing); added.Add("blackjack"); }
            if (window.Find("SlotMachineView") == null) { BuildSlotMachine(window, slots, ref missing); added.Add("machine à sous"); }
            if (window.Find("DiceView") == null) { BuildDice(window, dice); added.Add("dés"); }

            // Sur le tapis du gros plan : bonneteau visuel, boutons déplacés dans le bandeau, police pixel.
            if (onTable)
            {
                if (TableStageBuilder.EnsureShellGameView(window)) added.Add("bonneteau");
                TableStageBuilder.AdaptViewsToTable(window);
            }

            EditorSceneManager.MarkSceneDirty(window.gameObject.scene);
            Selection.activeGameObject = window.gameObject;
            if (missing > 0)
                Debug.LogWarning($"[Lucky Number] {missing} sprite(s) introuvable(s). Vérifie que les packs sont bien dans Assets/Art.");
            Debug.Log(added.Count > 0
                ? $"[Lucky Number] Visuels ajoutés : {string.Join(", ", added)}. Pense à sauvegarder la scène."
                : "[Lucky Number] Tous les visuels sont déjà là. Pour en reconstruire un, supprime-le dans la Hierarchy et relance le menu.");
        }

        // ---------- Dés ----------

        static readonly Color FeltColor = new Color(0.12f, 0.35f, 0.2f, 1f);

        static void BuildDice(RectTransform window, DiceMiniGame miniGame)
        {
            var holder = Node("DiceView", window);
            Stretch(holder, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Undo.RegisterCreatedObjectUndo(holder.gameObject, "Visuel dés");
            var content = Node("Content", holder);
            Stretch(content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var hint = Label(content, "Hint", "", 11, TextAnchor.MiddleCenter, Color.white);
            Place(hint.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(330, 14));

            // Table (tapis) : zone d'atterrissage, à remplacer par ton sprite.
            var table = Node("Table", content);
            Place(table, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(320, 120));
            AddImage(table, FeltColor, raycast: false);

            var roll = Label(content, "Roll", "", 11, TextAnchor.MiddleCenter, Color.white);
            Place(roll.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 58), new Vector2(340, 14));
            var result = Label(content, "Result", "", 12, TextAnchor.MiddleCenter, Color.white);
            Place(result.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 42), new Vector2(330, 16));

            // Boutons des sommes 2 à 12.
            var guessPanel = Node("GuessButtons", content);
            Place(guessPanel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(340, 26));
            var buttons = new Button[11];
            for (int i = 0; i < 11; i++)
                buttons[i] = MakeButton(guessPanel, $"Guess{i + 2}", (i + 2).ToString(), out _,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * 31, 0), new Vector2(28, 26));

            var cont = MakeButton(content, "ContinueButton", "Continue", out _,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(120, 28));
            cont.gameObject.SetActive(false);

            var view = holder.gameObject.AddComponent<DiceView>();
            var so = new SerializedObject(view);
            so.FindProperty("miniGame").objectReferenceValue = miniGame;
            so.FindProperty("content").objectReferenceValue = content.gameObject;
            so.FindProperty("guessPanel").objectReferenceValue = guessPanel.gameObject;
            var guessProp = so.FindProperty("guessButtons");
            guessProp.arraySize = 11;
            for (int i = 0; i < 11; i++) guessProp.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
            so.FindProperty("tableArea").objectReferenceValue = table;
            so.FindProperty("hintText").objectReferenceValue = hint;
            so.FindProperty("rollText").objectReferenceValue = roll;
            so.FindProperty("resultText").objectReferenceValue = result;
            so.FindProperty("continueButton").objectReferenceValue = cont;
            so.ApplyModifiedPropertiesWithoutUndo();

            MarkCustomView(miniGame);
            content.gameObject.SetActive(false);
        }

        // ---------- Blackjack ----------

        static void BuildBlackjack(RectTransform window, BlackjackMiniGame miniGame, ref int missing)
        {
            var holder = Node("BlackjackView", window);
            Stretch(holder, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Undo.RegisterCreatedObjectUndo(holder.gameObject, "Visuel blackjack");
            var content = Node("Content", holder);
            Stretch(content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var croupierTotal = Label(content, "CroupierTotal", "Croupier: ?", 11, TextAnchor.MiddleLeft, Color.white);
            Place(croupierTotal.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -30), new Vector2(200, 14));
            var croupierRow = Node("CroupierHand", content);
            Place(croupierRow, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -46), new Vector2(330, 64));

            var playerTotal = Label(content, "PlayerTotal", "You: 0", 11, TextAnchor.MiddleLeft, Color.white);
            Place(playerTotal.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -114), new Vector2(200, 14));
            var playerRow = Node("PlayerHand", content);
            Place(playerRow, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(330, 64));

            var result = Label(content, "Result", "", 12, TextAnchor.MiddleCenter, Color.white);
            Place(result.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 44), new Vector2(330, 16));

            var hit = MakeButton(content, "HitButton", "Hit", out _,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-55, 10), new Vector2(90, 28));
            var stand = MakeButton(content, "StandButton", "Stand", out _,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(55, 10), new Vector2(90, 28));
            var cont = MakeButton(content, "ContinueButton", "Continue", out _,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(120, 28));
            cont.gameObject.SetActive(false);

            var view = holder.gameObject.AddComponent<BlackjackView>();
            var so = new SerializedObject(view);
            so.FindProperty("miniGame").objectReferenceValue = miniGame;
            so.FindProperty("content").objectReferenceValue = content.gameObject;
            so.FindProperty("croupierRow").objectReferenceValue = croupierRow;
            so.FindProperty("playerRow").objectReferenceValue = playerRow;
            so.FindProperty("croupierTotal").objectReferenceValue = croupierTotal;
            so.FindProperty("playerTotal").objectReferenceValue = playerTotal;
            so.FindProperty("resultText").objectReferenceValue = result;
            so.FindProperty("hitButton").objectReferenceValue = hit;
            so.FindProperty("standButton").objectReferenceValue = stand;
            so.FindProperty("continueButton").objectReferenceValue = cont;

            var cards = so.FindProperty("cardSprites");
            cards.arraySize = 52;
            for (int suit = 0; suit < 4; suit++)
            {
                for (int rank = 1; rank <= 13; rank++)
                {
                    string rankName = rank switch { 1 => "A", 11 => "J", 12 => "Q", 13 => "K", _ => rank.ToString() };
                    string folder = SuitFolders[suit];
                    var sprite = LoadSprite($"{CardsFolder}/{folder}/{rankName}{folder.ToLowerInvariant()}.png", ref missing);
                    cards.GetArrayElementAtIndex(suit * 13 + rank - 1).objectReferenceValue = sprite;
                }
            }
            so.FindProperty("backSprite").objectReferenceValue = LoadSprite($"{CardsFolder}/backs/back_red.png", ref missing);
            so.ApplyModifiedPropertiesWithoutUndo();

            MarkCustomView(miniGame);
            content.gameObject.SetActive(false);
        }

        // ---------- Machine à sous ----------

        static void BuildSlotMachine(RectTransform window, SlotMachineMiniGame miniGame, ref int missing)
        {
            var holder = Node("SlotMachineView", window);
            Stretch(holder, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Undo.RegisterCreatedObjectUndo(holder.gameObject, "Visuel machine à sous");
            var content = Node("Content", holder);
            Stretch(content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var hint = Label(content, "Hint", "", 11, TextAnchor.MiddleCenter, Color.white);
            Place(hint.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -32), new Vector2(330, 14));

            var reelsProp = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                var reel = Node($"Reel{i + 1}", content);
                Place(reel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-80 + i * 80, 14), new Vector2(64, 80));
                AddImage(reel, ReelColor, raycast: false);
                reel.gameObject.AddComponent<RectMask2D>();
                reelsProp[i] = reel;
            }

            var payline = Node("Payline", content);
            Place(payline, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(240, 2));
            AddImage(payline, PaylineColor, raycast: false);

            var result = Label(content, "Result", "", 12, TextAnchor.MiddleCenter, Color.white);
            Place(result.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 44), new Vector2(330, 16));

            var stop = MakeButton(content, "StopButton", "Stop", out var stopLabel,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(120, 28));
            var cont = MakeButton(content, "ContinueButton", "Continue", out _,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(120, 28));
            cont.gameObject.SetActive(false);

            var view = holder.gameObject.AddComponent<SlotMachineView>();
            var so = new SerializedObject(view);
            so.FindProperty("miniGame").objectReferenceValue = miniGame;
            so.FindProperty("content").objectReferenceValue = content.gameObject;
            var reels = so.FindProperty("reels");
            reels.arraySize = 3;
            for (int i = 0; i < 3; i++) reels.GetArrayElementAtIndex(i).objectReferenceValue = reelsProp[i];
            so.FindProperty("hintText").objectReferenceValue = hint;
            so.FindProperty("resultText").objectReferenceValue = result;
            so.FindProperty("stopButton").objectReferenceValue = stop;
            so.FindProperty("stopLabel").objectReferenceValue = stopLabel;
            so.FindProperty("continueButton").objectReferenceValue = cont;

            // Sprites dans l'ordre des symboles du mini-jeu.
            var symbols = new SerializedObject(miniGame).FindProperty("symbols");
            var sprites = so.FindProperty("symbolSprites");
            sprites.arraySize = symbols.arraySize;
            for (int i = 0; i < symbols.arraySize; i++)
            {
                string symbol = symbols.GetArrayElementAtIndex(i).stringValue;
                Sprite sprite = null;
                if (SlotSprites.TryGetValue(symbol, out var file))
                    sprite = LoadSprite($"{SlotFolder}/{file}.png", ref missing);
                else
                {
                    Debug.LogWarning($"[Lucky Number] Pas de sprite connu pour le symbole « {symbol} » : assigne-le à la main dans SlotMachineView.");
                    missing++;
                }
                sprites.GetArrayElementAtIndex(i).objectReferenceValue = sprite;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            MarkCustomView(miniGame);
            content.gameObject.SetActive(false);
        }

        // ---------- Utilitaires ----------

        static void MarkCustomView(MiniGameBase miniGame)
        {
            var so = new SerializedObject(miniGame);
            so.FindProperty("hasCustomView").boolValue = true;
            so.ApplyModifiedProperties();
        }

        /// <summary>Charge un sprite, en corrigeant ses réglages d'import si l'image n'est pas encore en mode Sprite.</summary>
        static Sprite LoadSprite(string path, ref int missing)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null && AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                PixelArtImporter.Apply(importer);
                importer.SaveAndReimport();
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            if (sprite == null)
            {
                Debug.LogWarning($"[Lucky Number] Sprite introuvable : {path}");
                missing++;
            }
            return sprite;
        }
    }
}
