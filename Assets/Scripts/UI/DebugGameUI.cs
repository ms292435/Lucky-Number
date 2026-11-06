using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Interface de prototype en IMGUI : rend le jeu jouable sans aucun réglage de scène.
    /// À remplacer (ou désactiver) quand la vraie UI sera en place.
    /// Textes affichés en anglais (langue principale du jeu).
    /// </summary>
    public class DebugGameUI : MonoBehaviour
    {
        const float VirtualHeight = 720f;

        [Tooltip("Avec la vraie interface (GameUI) : ne dessine que le contenu du mini-jeu en cours, en attendant ses visuels.")]
        [SerializeField] bool miniGamesOnly;

        GameManager game;
        CroupierDialogue dialogue;
        GUIStyle bigStyle, titleStyle, panelTitleStyle;
        string lastEvent = "";
        float lastEventTime = -99f;

        void Awake()
        {
            game = GetComponentInParent<GameManager>();
            dialogue = GetComponentInParent<CroupierDialogue>();
            game.TicketScratched += won => Notify(won ? "JACKPOT! Straight to 776." : "No luck this time.");
            game.CoinFlipped += (side, won) => Notify($"The coin lands on {side}: {(won ? "you win" : "you lose, −50%")}");
            game.LuckyDayStarted += () => Notify("Today is your lucky day!");
        }

        /// <summary>Contenu du mini-jeu seul, centré, par-dessus la fenêtre MiniGameWindow de GameUI.</summary>
        void DrawMiniGameOnly(float width)
        {
            var interruptions = game.Interruptions;
            if (game.State != GameState.Interrupted || interruptions == null || !interruptions.IsActive || interruptions.AwaitingChoice)
                return;
            if (interruptions.Current.HasCustomView) return;

            GUILayout.BeginArea(new Rect(width / 2f - 280, 230, 560, 300));
            interruptions.Current.DrawDebugGUI();
            GUILayout.EndArea();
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

            if (miniGamesOnly)
            {
                DrawMiniGameOnly(width);
                return;
            }

            DrawStatus();
            DrawShop(width);
            if (game.CurrentScreen == GameScreen.Scratch) DrawScratch(width);
            else DrawOverlay(width);
        }

        void DrawStatus()
        {
            GUILayout.BeginArea(new Rect(20, 20, 440, 680));
            GUILayout.Label("Lucky Number", titleStyle);
            GUILayout.Label($"{game.Counter} / {game.Config.target}", bigStyle);

            string status = game.State switch
            {
                GameState.Counting when game.IsPaused => "Time paused",
                GameState.Counting => $"Counting by {game.StepSize} every {game.CountInterval:0.##} s",
                GameState.Interrupted => "Interrupted by the Croupier",
                GameState.AwaitingFinal => "776: time for the coin flip",
                GameState.Won => "Victory!",
                _ => ""
            };
            GUILayout.Label(status);
            GUILayout.HorizontalSlider(game.CountProgress, 0f, 1f);

            if (game.LuckyDay) GUILayout.Label("★ Lucky day: no more interruptions");

            GUILayout.Space(16);
            GUILayout.Label($"Lottery tickets: {game.Lottery.Tickets}");
            GUI.enabled = game.CanOpenScreen && !game.IsPaused;
            if (GUILayout.Button("Scratch tickets (pauses time)", GUILayout.Height(48))) game.OpenScreen(GameScreen.Scratch);
            GUI.enabled = true;

            GUILayout.Space(16);
            if (dialogue != null && dialogue.IsShowing)
                GUILayout.Label($"Croupier: “{dialogue.CurrentLine}”");
            if (Time.unscaledTime - lastEventTime < 3f)
                GUILayout.Label(lastEvent);
            GUILayout.EndArea();
        }

        void DrawShop(float width)
        {
            GUILayout.BeginArea(new Rect(width - 480, 20, 460, 680));
            GUILayout.Label("Upgrades", titleStyle);

            foreach (var def in game.Upgrades.Definitions)
            {
                int level = game.Upgrades.Level(def.type);
                bool maxed = game.Upgrades.IsMaxed(def.type);
                string effect = FormatValue(def.type, game.Upgrades.Value(def.type));
                if (!maxed) effect += " → " + FormatValue(def.type, game.Upgrades.ValueAt(def.type, level + 1));

                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label($"<b>{def.displayName}</b>  lv. {level}/{def.MaxLevel}\n{effect}", RichLabel(), GUILayout.Width(300));
                int price = game.Upgrades.NextPrice(def.type);
                GUI.enabled = game.CanBuyUpgrade(def.type);
                if (GUILayout.Button(maxed ? "MAX" : $"{price}", GUILayout.Height(48)))
                    game.TryBuyUpgrade(def.type);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
        }

        void DrawScratch(float width)
        {
            var rect = new Rect(width / 2f - 300, 180, 600, 360);
            GUI.Box(rect, GUIContent.none);
            GUILayout.BeginArea(new Rect(rect.x + 20, rect.y + 20, rect.width - 40, rect.height - 40));
            GUILayout.Label("Lottery tickets — time paused", panelTitleStyle);
            int price = game.TicketPrice;
            GUILayout.Label($"Tickets: {game.Lottery.Tickets}");
            GUILayout.Label($"Scratch cost: {price} pts   ·   Chance: {game.Config.ticketWinChance * 100f:0.#}%");
            GUI.enabled = game.Lottery.Tickets > 0 && game.CanAfford(price);
            if (GUILayout.Button("Scratch a ticket", GUILayout.Height(64))) game.TryScratchTicket();
            GUI.enabled = true;
            if (GUILayout.Button("Close (time resumes)", GUILayout.Height(48))) game.CloseScreen();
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
                GUILayout.Label($"The Croupier interrupts you: {mini.DisplayName}", panelTitleStyle);
                if (interruptions.AwaitingChoice)
                {
                    float loss = game.Upgrades.Value(UpgradeType.BadLoser) * 100f;
                    GUILayout.Label($"If you lose, you lose {loss:0}% of your points.");
                    if (GUILayout.Button("Play", GUILayout.Height(56))) interruptions.Play();
                    if (interruptions.BribeUnlocked)
                    {
                        GUI.enabled = interruptions.CanBribe;
                        if (GUILayout.Button($"Bribe the Croupier ({interruptions.BribeCost} pts)", GUILayout.Height(56)))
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
                GUILayout.Label("776! Heads or tails against the Croupier", panelTitleStyle);
                GUILayout.Label($"Win to count to {game.Config.target}. Lose and you lose {game.Config.coinFlipLossPercent * 100f:0}%.");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Heads", GUILayout.Height(64))) game.FlipCoin(CoinSide.Heads);
                if (GUILayout.Button("Tails", GUILayout.Height(64))) game.FlipCoin(CoinSide.Tails);
                GUILayout.EndHorizontal();
                GUILayout.Space(24);
                GUI.enabled = game.CanBuyTrap;
                if (GUILayout.Button($"{game.Config.trapName} — {game.Config.trapDescription} ({game.Config.trapPrice} pts)", GUILayout.Height(48)))
                    game.TryBuyTrap();
                GUI.enabled = true;
            }
            else
            {
                GUILayout.Label("777! Victory!", panelTitleStyle);
                GUILayout.Label("The Croupier lost the coin flip.");
                if (GUILayout.Button("Play again", GUILayout.Height(56))) game.StartNewGame();
            }
            GUILayout.EndArea();
        }

        static string FormatValue(UpgradeType type, float v) => type switch
        {
            UpgradeType.Step => $"{v:0} per count",
            UpgradeType.Speed => $"{v:0.##} s",
            UpgradeType.Focus => $"{v * 100f:0.#}% interruption",
            UpgradeType.BadLoser => $"−{v * 100f:0}% on a loss",
            UpgradeType.SmartScratch => v > 0 ? $"−{v:0} pts per ticket" : "no discount",
            UpgradeType.Bribe => v > 0 ? $"pay {v:0} pts" : "locked",
            UpgradeType.LuckySeven => v > 0 ? $"+{v:0} on multiples of 7" : "no bonus",
            _ => v.ToString("0.##")
        };
    }
}
