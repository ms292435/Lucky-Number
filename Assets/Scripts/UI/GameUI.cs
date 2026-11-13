using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Interface principale. À chaque image, décide :
    /// - scène normale ou gros plan sur la table (TableStage) ;
    /// - le titre et le texte affichés sur le tapis ;
    /// - les boutons du bandeau d'actions (ActionBar).
    /// Gros plan pendant : choix Play / Bribe, mini-jeu, tickets, pile ou face (avec animation de la pièce), victoire.
    /// Les mini-jeux fournissent leurs propres boutons (IActionProvider).
    /// Textes en majuscules : la police pixel n'a pas de minuscules.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        [Header("Bandeau du haut")]
        public Text counterText;
        [Tooltip("{0} = compteur, {1} = objectif. Accepte le texte enrichi (<size>, <color>).")]
        public string counterFormat = "{0:000} / {1}";

        [Header("Tickets (scène normale)")]
        [Tooltip("Ticket doré cliquable dans la scène : ouvre les tickets à gratter.")]
        public Button ticketsButton;
        public Text ticketsCountText;

        [Header("Boutons sur la table et gros plan")]
        public ActionBar actionBar;
        [Tooltip("Boutons dans la boîte de dialogue (offre de pot-de-vin, scène normale). Vide = tout sur la table.")]
        public ActionBar choiceBar;
        public TableStage stage;
        public Text tableTitle;
        public Text tableInfo;

        [Header("Objets posés sur le tapis")]
        public Image coinImage;
        public Sprite headsSprite;
        public Sprite tailsSprite;
        public Image ticketImage;
        [Tooltip("Ticket à gratter avec la pièce (remplace le simple bouton Scratch).")]
        public ScratchTicketView scratchView;
        [Tooltip("Pile ou face : secondes pendant lesquelles la pièce tourne avant de retomber. " +
                 "Le son du résultat et la réplique du Croupier se calent dessus.")]
        public float coinSpinDuration = 1.2f;
        [Tooltip("Pile ou face : secondes pendant lesquelles le résultat (« YOU WIN THE TOSS! »…) reste affiché.")]
        public float coinResultHold = 2f;

        [Header("Message temporaire (jackpot, jour de chance…)")]
        public Text messageText;
        public float messageDuration = 3f;

        GameManager game;
        readonly List<ActionSpec> actions = new List<ActionSpec>();
        CroupierTutorial tutorial;
        static readonly List<ActionSpec> NoActions = new List<ActionSpec>();
        readonly List<IActionProvider> providers = new List<IActionProvider>();
        float messageLeft;

        // Animation de la pièce (après FlipCoin).
        float coinTimer;
        CoinSide coinResult;
        bool coinWon;

        void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CoinLandsAfter = coinSpinDuration;
                GameManager.Instance.CoinResultShownFor = coinResultHold;
            }
            game = GameManager.Instance;
            if (game == null)
            {
                Debug.LogError("[GameUI] Aucun GameManager dans la scène.", this);
                enabled = false;
                return;
            }

            GetComponentsInChildren(true, providers);
            tutorial = GetComponent<CroupierTutorial>();
            if (tutorial == null) tutorial = gameObject.AddComponent<CroupierTutorial>();
            if (GetComponent<VictoryTransition>() == null) gameObject.AddComponent<VictoryTransition>();   // fondu vers la scène de fin
            if (GetComponent<SceneFadeIn>() == null) gameObject.AddComponent<SceneFadeIn>();               // fondu d'arrivée dans le casino
            if (ticketsButton != null)
                ticketsButton.onClick.AddListener(() => game.OpenScreen(GameScreen.Scratch));   // clic sonore : SoundManager

            game.CoinFlipped += OnCoinFlipped;

            if (messageText != null) messageText.text = "";
            SetVisible(coinImage, false);
            SetVisible(ticketImage, false);
        }

        public void ShowMessage(string text)
        {
            if (messageText == null) return;
            messageText.text = text;
            messageLeft = messageDuration;
        }

        void OnCoinFlipped(CoinSide side, bool won)
        {
            coinResult = side;
            coinWon = won;
            game.CoinLandsAfter = coinSpinDuration;
            game.CoinResultShownFor = coinResultHold;
            coinTimer = coinSpinDuration + coinResultHold;
            game.HoldFor(coinTimer); // le comptage attend la fin de l'animation et du résultat
        }

        void Update()
        {
            if (counterText != null) counterText.text = string.Format(counterFormat, game.Counter, game.Config.target);

            if (messageLeft > 0f)
            {
                messageLeft -= Time.unscaledDeltaTime;
                if (messageLeft <= 0f && messageText != null) messageText.text = "";
            }

            actions.Clear();
            string title = "", info = "";
            bool closeup = true, showCoin = false, showTicket = false, dialogueChoices = false;
            var interruptions = game.Interruptions;

            if (coinTimer > 0f)
            {
                // Pile ou face en cours : la pièce tourne, puis le résultat s'affiche.
                coinTimer -= Time.deltaTime;
                showCoin = true;
                bool spinning = coinTimer > coinResultHold;
                AnimateCoin(spinning);
                title = spinning ? "THE COIN IS SPINNING..." : $"{(coinResult == CoinSide.Heads ? "HEADS" : "TAILS")}!";
                info = spinning ? "" : coinWon ? "YOU WIN THE TOSS!" : $"YOU LOSE {game.Config.coinFlipLossPercent * 100f:0}% OF YOUR POINTS.";
            }
            else if (tutorial != null && tutorial.Active)
            {
                // Le Croupier explique les règles : scène normale, boutons dans la boîte de dialogue.
                closeup = false;
                dialogueChoices = true;
                // Pas de SKIP : l'explication des règles se lit jusqu'au bout.
                actions.Add(new ActionSpec(tutorial.OnLastLine ? "LET'S PLAY" : "NEXT", tutorial.Next));
            }
            else if (game.State == GameState.Won)
            {
                title = $"{game.Config.target}! VICTORY!";
                info = "THE CROUPIER LOST THE COIN FLIP.";
                // Pas de bouton : VictoryTransition enchaîne sur la scène de fin.
            }
            else if (game.State == GameState.Interrupted && interruptions != null && interruptions.IsActive)
            {
                var mini = interruptions.Current;
                if (interruptions.Phase == InterruptionPhase.BribeOffer && choiceBar != null)
                {
                    // Le Croupier tend la main dans la scène normale ; les choix sont dans la boîte de dialogue.
                    closeup = false;
                    dialogueChoices = true;
                    actions.Add(new ActionSpec($"BRIBE ({interruptions.BribeCost})", interruptions.PayBribe, interruptions.CanBribe));
                    actions.Add(new ActionSpec("NO", interruptions.RefuseBribe));
                }
                else if (interruptions.AwaitingChoice)
                {
                    title = mini.DisplayName.ToUpperInvariant();
                    info = ""; // la perte en cas de défaite est expliquée par le Croupier et affichée sur Sore Loser
                    if (interruptions.Phase == InterruptionPhase.BribeOffer)   // pas de boîte de choix : tout sur la table
                    {
                        actions.Add(new ActionSpec($"BRIBE ({interruptions.BribeCost})", interruptions.PayBribe, interruptions.CanBribe));
                        actions.Add(new ActionSpec("NO", interruptions.RefuseBribe));
                    }
                    else actions.Add(new ActionSpec("PLAY", interruptions.Play));
                }
                else
                {
                    foreach (var p in providers)
                        if (p.MiniGame == mini) { p.CollectActions(actions); break; }
                }
            }
            else if (game.CurrentScreen == GameScreen.Scratch && scratchView != null)
            {
                // Ticket à gratter : il occupe la table et fournit ses boutons.
                scratchView.CollectActions(actions);
            }
            else if (game.CurrentScreen == GameScreen.Scratch)
            {
                int price = game.TicketPrice;
                showTicket = true;
                title = "LOTTERY TICKETS";
                info = $"TICKETS: {game.Lottery.Tickets}  -  COST: {price}  -  CHANCE: {game.Config.ticketWinChance * 100f:0.#}%";
                actions.Add(new ActionSpec($"SCRATCH ({price})", () => game.TryScratchTicket(), game.Lottery.Tickets > 0 && game.CanAfford(price)));
                actions.Add(new ActionSpec("CLOSE", game.CloseScreen));
            }
            else if (game.State == GameState.AwaitingFinal && game.JackpotAnnounced)
            {
                // Jackpot au ticket : on l'annonce avant de passer au pile ou face (texte seul).
                title = "JACKPOT!";
                info = "CONGRATS, YOU WON THE JACKPOT! TIME TO FLIP A COIN!";
                actions.Add(new ActionSpec("FLIP THE COIN", game.AcknowledgeJackpot));
            }
            else if (game.State == GameState.AwaitingFinal)
            {
                showCoin = true;
                AnimateCoin(spinning: false, idle: true);
                title = $"{game.Config.finalThreshold}! HEADS OR TAILS";
                info = $"WIN AND YOU WALK OUT. LOSE AND YOU LOSE {game.Config.coinFlipLossPercent * 100f:0}%.";
                actions.Add(new ActionSpec("HEADS", () => game.FlipCoin(CoinSide.Heads)));
                actions.Add(new ActionSpec("TAILS", () => game.FlipCoin(CoinSide.Tails)));
            }
            else
            {
                // Scène normale : le comptage continue ; les tickets s'ouvrent en cliquant le ticket doré.
                closeup = false;
                if (actionBar == null || ticketsButton == null)   // ancienne disposition : bouton dans le bandeau
                    actions.Add(new ActionSpec($"TICKETS ({game.Lottery.Tickets})", () => game.OpenScreen(GameScreen.Scratch), game.CanOpenScreen));
            }

            if (ticketsButton != null) ticketsButton.interactable = !closeup && game.CanOpenScreen;
            if (ticketsCountText != null) ticketsCountText.text = $"X{game.Lottery.Tickets}";

            if (stage != null) stage.Open = closeup;
            if (tableTitle != null) tableTitle.text = title;
            if (tableInfo != null) tableInfo.text = info;
            SetVisible(coinImage, showCoin);
            SetVisible(ticketImage, showTicket);

            // Pas de boutons tant que le zoom n'est pas terminé (évite les clics pendant la transition).
            if (stage != null && closeup && !stage.FullyOpen) actions.Clear();
            if (choiceBar != null) choiceBar.Show(dialogueChoices ? actions : NoActions);
            if (actionBar != null) actionBar.Show(dialogueChoices ? NoActions : actions);
        }

        /// <summary>La pièce tourne sur elle-même (aplatie / retournée) puis montre le côté tombé.</summary>
        void AnimateCoin(bool spinning, bool idle = false)
        {
            if (coinImage == null) return;
            var rt = coinImage.rectTransform;
            if (idle)
            {
                coinImage.sprite = headsSprite;
                rt.localScale = Vector3.one;
                return;
            }
            if (spinning)
            {
                float phase = Time.time * 14f;
                float sx = Mathf.Cos(phase);
                coinImage.sprite = sx >= 0f ? headsSprite : tailsSprite;
                rt.localScale = new Vector3(Mathf.Max(0.08f, Mathf.Abs(sx)), 1f, 1f);
            }
            else
            {
                coinImage.sprite = coinResult == CoinSide.Heads ? headsSprite : tailsSprite;
                rt.localScale = Vector3.one;
            }
        }

        static void SetVisible(Component c, bool visible)
        {
            if (c != null && c.gameObject.activeSelf != visible) c.gameObject.SetActive(visible);
        }
    }
}
