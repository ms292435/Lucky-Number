using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Interface principale : bandeau (compteur), widget des tickets, messages,
    /// et ouverture / fermeture des fenêtres selon l'état du jeu.
    /// Les lignes d'amélioration, le Croupier et la bulle ont leurs propres scripts.
    /// Toutes les références sont optionnelles : une fenêtre absente est simplement ignorée.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        [Header("Bandeau")]
        public Text counterText;

        [Header("Tickets (scène principale)")]
        public Text ticketCountText;
        public Button openTicketsButton;

        [Header("Message temporaire (jackpot, pièce…)")]
        public Text messageText;
        public float messageDuration = 3f;

        [Header("Fenêtre : interruption du Croupier")]
        public GameObject interruptionWindow;
        public Text interruptionTitle;
        public Text interruptionInfo;
        public Button playButton;
        public Button bribeButton;
        public Text bribeText;

        [Header("Fenêtre : mini-jeu en cours")]
        public GameObject miniGameWindow;
        public Text miniGameTitle;

        [Header("Fenêtre : tickets (temps en pause)")]
        public GameObject ticketsWindow;
        public Text ticketsInfo;
        public Button scratchButton;
        public Button closeTicketsButton;

        [Header("Fenêtre : pile ou face à 776")]
        public GameObject finalWindow;
        public Text finalInfo;
        public Button headsButton;
        public Button tailsButton;
        public Button trapButton;
        public Text trapText;

        [Header("Fenêtre : victoire")]
        public GameObject winWindow;
        public Button playAgainButton;

        GameManager game;
        float messageLeft;

        void Start()
        {
            game = GameManager.Instance;
            if (game == null)
            {
                Debug.LogError("[GameUI] Aucun GameManager dans la scène.", this);
                enabled = false;
                return;
            }

            Bind(openTicketsButton, () => game.OpenScreen(GameScreen.Scratch));
            Bind(closeTicketsButton, game.CloseScreen);
            Bind(scratchButton, () => game.TryScratchTicket());
            Bind(playButton, () => game.Interruptions.Play());
            Bind(bribeButton, () => game.Interruptions.PayBribe());
            Bind(headsButton, () => game.FlipCoin(CoinSide.Heads));
            Bind(tailsButton, () => game.FlipCoin(CoinSide.Tails));
            Bind(trapButton, () => game.TryBuyTrap());
            Bind(playAgainButton, game.StartNewGame);

            game.TicketScratched += won => ShowMessage(won ? "JACKPOT! Straight to 776." : "No luck this time.");
            game.CoinFlipped += (side, won) => ShowMessage($"{side}! {(won ? "You win!" : "You lose half your points.")}");
            game.LuckyDayStarted += () => ShowMessage("Today is your lucky day!");

            if (messageText != null) messageText.text = "";
        }

        static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null) button.onClick.AddListener(action);
        }

        public void ShowMessage(string text)
        {
            if (messageText == null) return;
            messageText.text = text;
            messageLeft = messageDuration;
        }

        void Update()
        {
            // Bandeau et tickets
            if (counterText != null) counterText.text = $"{game.Counter:000} / {game.Config.target}";
            if (ticketCountText != null) ticketCountText.text = $"x{game.Lottery.Tickets}";
            if (openTicketsButton != null) openTicketsButton.interactable = game.CanOpenScreen && !game.IsPaused;

            if (messageLeft > 0f)
            {
                messageLeft -= Time.unscaledDeltaTime;
                if (messageLeft <= 0f && messageText != null) messageText.text = "";
            }

            // Fenêtres
            var interruptions = game.Interruptions;
            bool interrupted = game.State == GameState.Interrupted && interruptions != null && interruptions.IsActive;
            bool choosing = interrupted && interruptions.AwaitingChoice;

            SetActive(interruptionWindow, choosing);
            SetActive(miniGameWindow, interrupted && !choosing);
            SetActive(ticketsWindow, game.CurrentScreen == GameScreen.Scratch);
            SetActive(finalWindow, game.State == GameState.AwaitingFinal && game.CurrentScreen == GameScreen.None);
            SetActive(winWindow, game.State == GameState.Won);

            if (choosing) UpdateInterruption(interruptions);
            if (interrupted && !choosing && miniGameTitle != null) miniGameTitle.text = interruptions.Current.DisplayName;
            if (game.CurrentScreen == GameScreen.Scratch) UpdateTickets();
            if (game.State == GameState.AwaitingFinal) UpdateFinal();
        }

        void UpdateInterruption(InterruptionSystem interruptions)
        {
            if (interruptionTitle != null) interruptionTitle.text = interruptions.Current.DisplayName;
            if (interruptionInfo != null)
                interruptionInfo.text = $"Lose and you lose {game.Upgrades.Value(UpgradeType.BadLoser) * 100f:0}% of your points.";
            if (bribeButton != null)
            {
                SetActive(bribeButton.gameObject, interruptions.BribeUnlocked);
                bribeButton.interactable = interruptions.CanBribe;
            }
            if (bribeText != null) bribeText.text = $"Bribe ({interruptions.BribeCost})";
        }

        void UpdateTickets()
        {
            int price = game.TicketPrice;
            if (ticketsInfo != null)
                ticketsInfo.text = $"Tickets: {game.Lottery.Tickets}\nCost: {price} pts\nChance: {game.Config.ticketWinChance * 100f:0.#}%";
            if (scratchButton != null) scratchButton.interactable = game.Lottery.Tickets > 0 && game.CanAfford(price);
        }

        void UpdateFinal()
        {
            if (finalInfo != null)
                finalInfo.text = $"Win to reach {game.Config.target}.\nLose and you lose {game.Config.coinFlipLossPercent * 100f:0}%.";
            if (trapText != null) trapText.text = $"{game.Config.trapName} ({game.Config.trapPrice})";
            if (trapButton != null) trapButton.interactable = game.CanBuyTrap;
        }

        static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }
    }
}
