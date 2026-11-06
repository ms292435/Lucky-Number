using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Interface de prototype en IMGUI : rend le jeu jouable sans aucun réglage de scène.
    /// À remplacer (ou désactiver) quand la vraie UI sera en place.
    /// </summary>
    public class DebugGameUI : MonoBehaviour
    {
        const float VirtualHeight = 720f;

        GameManager game;
        CroupierDialogue dialogue;
        GUIStyle bigStyle, titleStyle, panelTitleStyle;
        string lastEvent = "";
        float lastEventTime = -99f;

        void Awake()
        {
            game = GetComponentInParent<GameManager>();
            dialogue = GetComponentInParent<CroupierDialogue>();
            game.TicketScratched += won => Notify(won ? "TICKET GAGNANT ! Direction 776." : "Ticket perdant.");
            game.CoinFlipped += (side, won) => Notify($"La pièce tombe sur {side} : {(won ? "gagné" : "perdu, −50 %")}");
            game.LuckyDayStarted += () => Notify("Aujourd'hui, c'est votre jour de chance !");
        }

        void Notify(string text)
        {
            lastEvent = text;
            lastEventTime = Time.unscaledTime;
        }

        void InitStyles()
        {
            if (bigStyle != null) return;
            GUI.skin.label.fontSize = 18;
            GUI.skin.button.fontSize = 18;
            GUI.skin.label.wordWrap = true;
            bigStyle = new GUIStyle(GUI.skin.label) { fontSize = 72, fontStyle = FontStyle.Bold };
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
            panelTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        void OnGUI()
        {
            if (game == null || game.Upgrades == null) return;
            InitStyles();

            float scale = Screen.height / VirtualHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;

            DrawStatus();
            switch (game.CurrentScreen)
            {
                case GameScreen.Shop: DrawShop(width); break;
                case GameScreen.Scratch: DrawScratch(width); break;
                default: DrawOverlay(width); break;
            }
        }

        void DrawStatus()
        {
            GUILayout.BeginArea(new Rect(20, 20, 440, 680));
            GUILayout.Label("Lucky Number", titleStyle);
            GUILayout.Label($"{game.Counter} / {game.Config.target}", bigStyle);

            string status = game.State switch
            {
                GameState.Counting when game.IsPaused => "Temps en pause",
                GameState.Counting => $"Compte de {game.StepSize} en {game.StepSize} toutes les {game.CountInterval:0.##} s",
                GameState.Interrupted => "Interrompu par le Croupier",
                GameState.AwaitingFinal => "776 : l'heure du pile ou face",
                GameState.Won => "Victoire !",
                _ => ""
            };
            GUILayout.Label(status);
            GUILayout.HorizontalSlider(game.CountProgress, 0f, 1f);

            if (game.LuckyDay) GUILayout.Label("★ Jour de chance : plus d'interruptions");

            GUILayout.Space(16);
            GUILayout.Label($"Tickets de loto : {game.Lottery.Tickets}   (premiers ratés : {game.Lottery.MissedPrimes(game.HighestReached)})");
            GUI.enabled = game.CanOpenScreen && !game.IsPaused;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Améliorations", GUILayout.Height(48))) game.OpenScreen(GameScreen.Shop);
            if (GUILayout.Button("Tickets", GUILayout.Height(48))) game.OpenScreen(GameScreen.Scratch);
            GUILayout.EndHorizontal();
            GUI.enabled = true;

            GUILayout.Space(16);
            if (dialogue != null && dialogue.IsShowing)
                GUILayout.Label($"Croupier : « {dialogue.CurrentLine} »");
            if (Time.unscaledTime - lastEventTime < 3f)
                GUILayout.Label(lastEvent);
            GUILayout.EndArea();
        }

        void DrawShop(float width)
        {
            GUILayout.BeginArea(new Rect(width - 480, 20, 460, 680));
            GUILayout.Label("Améliorations", titleStyle);

            foreach (var def in game.Upgrades.Definitions)
            {
                int level = game.Upgrades.Level(def.type);
                bool maxed = game.Upgrades.IsMaxed(def.type);
                string effect = FormatValue(def.type, game.Upgrades.Value(def.type));
                if (!maxed) effect += " → " + FormatValue(def.type, game.Upgrades.ValueAt(def.type, level + 1));

                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label($"<b>{def.displayName}</b>  niv. {level}/{def.MaxLevel}\n{effect}", RichLabel(), GUILayout.Width(300));
                int price = game.Upgrades.NextPrice(def.type);
                GUI.enabled = !maxed && game.CanAfford(price);
                if (GUILayout.Button(maxed ? "MAX" : $"{price}", GUILayout.Height(48)))
                    game.TryBuyUpgrade(def.type);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Fermer (le temps reprend)", GUILayout.Height(48))) game.CloseScreen();
            GUILayout.EndArea();
        }

        void DrawScratch(float width)
        {
            GUILayout.BeginArea(new Rect(width - 480, 20, 460, 680));
            GUILayout.Label("Tickets de loto", titleStyle);
            int price = game.TicketPrice;
            GUILayout.Label($"Tickets : {game.Lottery.Tickets}");
            GUILayout.Label($"Prix du grattage : {price} pts   ·   Chance : {game.Config.ticketWinChance * 100f:0.#} %");
            GUI.enabled = game.Lottery.Tickets > 0 && game.CanAfford(price);
            if (GUILayout.Button("Gratter un ticket", GUILayout.Height(64))) game.TryScratchTicket();
            GUI.enabled = true;
            if (GUILayout.Button("Fermer (le temps reprend)", GUILayout.Height(48))) game.CloseScreen();
            GUILayout.EndArea();
        }

        GUIStyle richLabel;
        GUIStyle RichLabel() => richLabel ??= new GUIStyle(GUI.skin.label) { richText = true, fontSize = 16 };

        void DrawOverlay(float width)
        {
            var interruptions = game.Interruptions;
            bool showInterruption = game.State == GameState.Interrupted && interruptions != null && interruptions.IsActive;
            if (!showInterruption && game.State != GameState.AwaitingFinal && game.State != GameState.Won) return;

            var rect = new Rect(width / 2f - 300, 180, 600, 360);
            GUI.Box(rect, GUIContent.none);
            GUILayout.BeginArea(new Rect(rect.x + 20, rect.y + 20, rect.width - 40, rect.height - 40));

            if (showInterruption)
            {
                var mini = interruptions.Current;
                GUILayout.Label($"Le Croupier t'interrompt : {mini.DisplayName}", panelTitleStyle);
                if (interruptions.AwaitingChoice)
                {
                    float loss = game.Upgrades.Value(UpgradeType.BadLoser) * 100f;
                    GUILayout.Label($"Si tu perds, tu perds {loss:0} % de tes points.");
                    if (GUILayout.Button("Jouer", GUILayout.Height(56))) interruptions.Play();
                    if (interruptions.BribeUnlocked)
                    {
                        GUI.enabled = interruptions.CanBribe;
                        if (GUILayout.Button($"Payer le Croupier ({interruptions.BribeCost} pts)", GUILayout.Height(56)))
                            interruptions.PayBribe();
                        GUI.enabled = true;
                    }
                }
                else
                {
                    mini.DrawDebugGUI();
                }
            }
            else if (game.State == GameState.AwaitingFinal)
            {
                GUILayout.Label("776 ! Pile ou face contre le Croupier", panelTitleStyle);
                GUILayout.Label($"Gagne pour compter jusqu'à {game.Config.target}. Perds et tu perds {game.Config.coinFlipLossPercent * 100f:0} %.");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Pile", GUILayout.Height(64))) game.FlipCoin(CoinSide.Pile);
                if (GUILayout.Button("Face", GUILayout.Height(64))) game.FlipCoin(CoinSide.Face);
                GUILayout.EndHorizontal();
                GUILayout.Space(24);
                GUI.enabled = game.CanBuyTrap;
                if (GUILayout.Button($"{game.Config.trapName} — {game.Config.trapDescription} ({game.Config.trapPrice} pts)", GUILayout.Height(48)))
                    game.TryBuyTrap();
                GUI.enabled = true;
            }
            else
            {
                GUILayout.Label("777 ! Victoire !", panelTitleStyle);
                GUILayout.Label("Le Croupier a perdu son pile ou face.");
                if (GUILayout.Button("Rejouer", GUILayout.Height(56))) game.StartNewGame();
            }
            GUILayout.EndArea();
        }

        static string FormatValue(UpgradeType type, float v) => type switch
        {
            UpgradeType.Step => $"{v:0} par comptage",
            UpgradeType.Speed => $"{v:0.##} s",
            UpgradeType.Focus => $"{v * 100f:0.#} % d'interruption",
            UpgradeType.BadLoser => $"−{v * 100f:0} % en cas de défaite",
            UpgradeType.SmartScratch => v > 0 ? $"−{v:0} pts par ticket" : "aucune réduction",
            UpgradeType.Bribe => v > 0 ? $"payer {v:0} pts" : "verrouillé",
            UpgradeType.LuckySeven => v > 0 ? $"+{v:0} sur les multiples de 7" : "aucun bonus",
            _ => v.ToString("0.##")
        };
    }
}
