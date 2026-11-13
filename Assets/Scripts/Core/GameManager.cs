using System;
using UnityEngine;

namespace LuckyNumber
{
    public enum GameState
    {
        Counting,       // le personnage compte (en pause si un écran spécial est ouvert)
        Interrupted,    // le Croupier a lancé un mini-jeu
        AwaitingFinal,  // compteur au seuil final (777) : pile ou face
        Won
    }

    /// <summary>Écrans spéciaux : tant que l'un d'eux est ouvert, le temps est en pause.
    /// Les améliorations n'en font pas partie : elles restent au premier plan, sans pause.</summary>
    public enum GameScreen { None, Scratch }

    public enum CoinSide { Heads, Tails }

    /// <summary>
    /// Cœur du jeu : compteur (qui sert aussi d'argent), comptage automatique,
    /// achats, tickets, pile ou face. Les autres scripts passent par lui.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] GameConfig config;
        [SerializeField] InterruptionSystem interruptions;

        public GameConfig Config => config;
        public InterruptionSystem Interruptions => interruptions;
        public UpgradeSystem Upgrades { get; private set; }
        public LotterySystem Lottery { get; private set; }

        public int Counter { get; private set; }
        public int HighestReached { get; private set; }
        /// <summary>Total des points gagnés en comptant depuis le début (les dépenses et pertes ne le font pas baisser).</summary>
        public int TotalEarned { get; private set; }
        /// <summary>Le Croupier ne peut interrompre qu'une fois ce total atteint.</summary>
        public bool InterruptionsUnlocked => TotalEarned >= config.interruptionGracePoints;
        public GameState State { get; private set; }
        public bool LuckyDay { get; private set; }

        public GameScreen CurrentScreen { get; private set; }
        /// <summary>Le Croupier explique les règles : le temps est en pause.</summary>
        public bool TutorialActive { get; set; }
        /// <summary>Menu des options ouvert : le temps est en pause.</summary>
        public bool MenuOpen { get; set; }
        public bool IsPaused => CurrentScreen != GameScreen.None || holdTimer > 0f || TutorialActive || MenuOpen;
        /// <summary>Acheter et ouvrir un écran : impossible pendant un mini-jeu ou après la victoire.</summary>
        public bool CanShop => State == GameState.Counting || State == GameState.AwaitingFinal;
        public bool CanOpenScreen => CanShop;
        public int StepSize => Mathf.Max(1, Mathf.RoundToInt(Upgrades.Value(UpgradeType.Step)));
        public float CountInterval => Mathf.Max(0.05f, Upgrades.Value(UpgradeType.Speed));
        /// <summary>Avancement vers le prochain comptage (0 à 1), pour une barre ou une animation.</summary>
        public float CountProgress => State == GameState.Counting && !IsPaused ? Mathf.Clamp01(countTimer / CountInterval) : 0f;
        public int TicketPrice => Lottery.GetPrice(Mathf.RoundToInt(Upgrades.Value(UpgradeType.SmartScratch)));

        public event Action<int, int> CounterChanged;          // ancienne valeur, nouvelle valeur
        public event Action<GameState> StateChanged;
        public event Action<GameScreen> ScreenChanged;
        public event Action<CroupierEvent> CroupierEventRaised;
        public event Action<int> TicketGained;                 // nombre premier franchi
        public event Action<bool> TicketScratched;             // gagnant ?
        public event Action<UpgradeType, int> UpgradeBought;   // type, nouveau niveau
        public event Action<int, int> LuckySevenBonus;         // multiple de 7 franchi, points gagnés
        public event Action<CoinSide, bool> CoinFlipped;       // côté tombé, gagné ?
        public event Action GameWon;
        public event Action NewGameStarted;                    // après la remise à zéro

        static readonly (int value, CroupierEvent evt)[] Milestones =
        {
            (100, CroupierEvent.Milestone100),
            (300, CroupierEvent.Milestone300),
            (500, CroupierEvent.Milestone500),
            (700, CroupierEvent.Milestone700),
        };

        float countTimer;
        float holdTimer;
        int nextMilestone;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("[GameManager] Il y a deux GameManager dans la scène.", this);
                return;
            }
            Instance = this;

            if (config == null)
            {
                Debug.LogError("[GameManager] Aucun GameConfig assigné. Utilise le menu Lucky Number > Reconstruire la scène (déjà fait) > 1. Configurer le jeu.", this);
                enabled = false;
                return;
            }
            if (interruptions == null) interruptions = GetComponentInChildren<InterruptionSystem>();
            InitSystems();
        }

        void Start() => StartNewGame();

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void InitSystems()
        {
            Upgrades = new UpgradeSystem(config.upgrades);
            Lottery = new LotterySystem(config);
        }

        /// <summary>Remet tout à zéro sans recharger la scène.</summary>
        public void StartNewGame()
        {
            if (interruptions != null) interruptions.Cancel();
            InitSystems();
            countTimer = 0f;
            holdTimer = 0f;
            ScratchPending = false;
            SetScreen(GameScreen.None);
            nextMilestone = 0;
            LuckyDay = false;
            JackpotAnnounced = false;
            HighestReached = 0;
            TotalEarned = 0;
            SetCounter(0);
            SetState(GameState.Counting);
            NewGameStarted?.Invoke();
            // Pas de réplique de bienvenue : c'est le Croupier du tutoriel qui accueille le joueur.
        }

        /// <summary>Met le comptage en pause quelques secondes (le temps d'une animation, ex. la pièce).</summary>
        /// <summary>Pile ou face : secondes entre le lancer et le moment où la pièce retombe (réglé par GameUI).</summary>
        public float CoinLandsAfter { get; set; } = 1.2f;
        /// <summary>Pile ou face : secondes pendant lesquelles le résultat reste affiché une fois la pièce retombée.</summary>
        public float CoinResultShownFor { get; set; } = 2f;

        public void HoldFor(float seconds) => holdTimer = Mathf.Max(holdTimer, seconds);

        void Update()
        {
            if (holdTimer > 0f) holdTimer -= Time.deltaTime;
            if (State != GameState.Counting || IsPaused) return;

            countTimer += Time.deltaTime;
            if (countTimer >= CountInterval)
            {
                countTimer -= CountInterval;
                CountOnce();
            }
        }

        void CountOnce()
        {
            int threshold = config.finalThreshold;
            int start = Counter;
            int target = Mathf.Min(Counter + StepSize, threshold);
            int bonus = Mathf.RoundToInt(Upgrades.Value(UpgradeType.LuckySeven));

            // Chaque nombre franchi compte, même s'il est sauté par le pas ou par un bonus :
            // nombre premier = ticket (une seule fois), multiple de 7 = bonus Sept porte-bonheur.
            for (int n = start + 1; n <= target; n++)
            {
                if (Lottery.TryGrantTicket(n))
                    TicketGained?.Invoke(n);

                if (bonus > 0 && n % 7 == 0)
                {
                    int newTarget = Mathf.Min(target + bonus, threshold);
                    if (newTarget > target) LuckySevenBonus?.Invoke(n, newTarget - target);
                    target = newTarget;
                }
            }

            TotalEarned += target - start;
            SetCounter(target);
            CheckMilestones();

            if (Counter >= threshold)
            {
                countTimer = 0f;
                SetState(GameState.AwaitingFinal);
                RaiseCroupier(CroupierEvent.CoinFlipStart);
                return;
            }

            float chance = LuckyDay || !InterruptionsUnlocked ? 0f : Upgrades.Value(UpgradeType.Focus);
            if (interruptions != null && UnityEngine.Random.value < chance)
                interruptions.Trigger();
        }

        void CheckMilestones()
        {
            while (nextMilestone < Milestones.Length && HighestReached >= Milestones[nextMilestone].value)
            {
                RaiseCroupier(Milestones[nextMilestone].evt);
                nextMilestone++;
            }
        }

        // ---------- Tests (fenêtre « Lucky Number > Tests en jeu ») ----------

        /// <summary>
        /// Met le score à une valeur précise, comme si le joueur y était arrivé : paliers (répliques, tête du Croupier),
        /// jetons sur la table, et pile ou face si on atteint le seuil final. Pour tester, pas pour le jeu.
        /// </summary>
        public void DebugSetScore(int value)
        {
            if (State == GameState.Won || State == GameState.Interrupted) return;
            int threshold = config.finalThreshold;
            value = Mathf.Clamp(value, 0, threshold);
            if (value > Counter) TotalEarned += value - Counter;
            countTimer = 0f;
            SetCounter(value);
            CheckMilestones();

            if (Counter >= threshold && State == GameState.Counting)
            {
                SetState(GameState.AwaitingFinal);
                RaiseCroupier(CroupierEvent.CoinFlipStart);
            }
            else if (Counter < threshold && State == GameState.AwaitingFinal)
                SetState(GameState.Counting);
        }

        /// <summary>Victoire immédiate (pour tester la fin) : 777 points, puis la suite comme une vraie victoire.</summary>
        public void DebugWin()
        {
            if (State == GameState.Won) return;
            SetCounter(config.target);
            RaiseCroupier(CroupierEvent.CoinFlipWon);
            Win();
        }

        /// <summary>Le Croupier interrompt tout de suite avec un mini-jeu (pour tester).</summary>
        /// <param name="miniGame">Mini-jeu voulu (ex. le blackjack) ; null = au hasard.</param>
        public void DebugInterrupt(MiniGameBase miniGame = null)
        {
            if (State == GameState.Counting && CurrentScreen == GameScreen.None && interruptions != null)
                interruptions.Trigger(miniGame);
        }

        // ---------- Argent ----------

        /// <summary>Retire des points si le joueur en a assez.</summary>
        public bool TrySpend(int amount)
        {
            if (amount <= 0 || Counter < amount) return false;
            SetCounter(Counter - amount);

            // Dépenser au seuil final relance le comptage.
            if (State == GameState.AwaitingFinal && Counter < config.finalThreshold)
                SetState(GameState.Counting);
            return true;
        }

        /// <summary>Retire un pourcentage du compteur et renvoie le nombre de points perdus.</summary>
        public int ApplyLoss(float percent)
        {
            int loss = Mathf.RoundToInt(Counter * Mathf.Clamp01(percent));
            SetCounter(Counter - loss);
            return loss;
        }

        // ---------- Écrans spéciaux (temps en pause) ----------

        public bool OpenScreen(GameScreen screen)
        {
            if (screen == GameScreen.None) { CloseScreen(); return true; }
            if (!CanOpenScreen) return false;
            SetScreen(screen);
            return true;
        }

        public void CloseScreen()
        {
            // Fermer avec un ticket pas fini de gratter : le résultat (déjà tiré) s'applique quand même.
            if (ScratchPending) RevealScratch();
            SetScreen(GameScreen.None);
        }

        void SetScreen(GameScreen screen)
        {
            if (CurrentScreen == screen) return;
            CurrentScreen = screen;
            ScreenChanged?.Invoke(screen);
        }

        // ---------- Améliorations (toujours visibles, sans pause) ----------

        public bool CanAfford(int price) => price > 0 && Counter >= price;

        public bool CanBuyUpgrade(UpgradeType type) =>
            CanShop && !Upgrades.IsMaxed(type) && CanAfford(Upgrades.NextPrice(type));

        public bool TryBuyUpgrade(UpgradeType type)
        {
            if (!CanBuyUpgrade(type)) return false;
            if (!TrySpend(Upgrades.NextPrice(type))) return false;

            Upgrades.LevelUp(type);
            UpgradeBought?.Invoke(type, Upgrades.Level(type));

            return true;
        }

        // ---------- Tickets (écran Scratch) ----------

        /// <summary>Un ticket acheté mais pas encore entièrement gratté (résultat tiré, pas encore appliqué).</summary>
        public bool ScratchPending { get; private set; }
        bool pendingWin;

        /// <summary>
        /// Achète un ticket : paie et tire le résultat tout de suite (gagnant ou non), mais ne l'applique
        /// qu'à RevealScratch(), quand le joueur a fini de gratter.
        /// </summary>
        public bool TryBuyScratch(out bool winning)
        {
            winning = false;
            if (CurrentScreen != GameScreen.Scratch || ScratchPending || Lottery.Tickets <= 0) return false;
            if (!TrySpend(TicketPrice)) return false;

            pendingWin = Lottery.Scratch();
            ScratchPending = true;
            winning = pendingWin;
            return true;
        }

        /// <summary>Achat et grattage en une fois (sans animation).</summary>
        public bool TryScratchTicket()
        {
            if (!TryBuyScratch(out _)) return false;
            RevealScratch();
            return true;
        }

        /// <summary>
        /// Jackpot au ticket : le joueur saute au seuil final, mais voit d'abord « CONGRATS, YOU WON THE JACKPOT! »
        /// avant le pile ou face (AcknowledgeJackpot).
        /// </summary>
        public bool JackpotAnnounced { get; private set; }

        /// <summary>Le joueur a lu le message du jackpot : place au pile ou face.</summary>
        public void AcknowledgeJackpot() => JackpotAnnounced = false;

        /// <summary>Le ticket est entièrement gratté : applique le résultat (jackpot = droit au pile ou face).</summary>
        public void RevealScratch()
        {
            if (!ScratchPending) return;
            ScratchPending = false;
            bool won = pendingWin;
            TicketScratched?.Invoke(won);

            if (won)
            {
                // Jackpot : droit au pile ou face final, annoncé d'abord par un message.
                RaiseCroupier(CroupierEvent.TicketWon);
                SetCounter(config.finalThreshold);
                CheckMilestones();
                CloseScreen();
                countTimer = 0f;
                JackpotAnnounced = true;
                SetState(GameState.AwaitingFinal);
            }
            else
            {
                RaiseCroupier(CroupierEvent.TicketLost);
            }
        }

        // ---------- Fin de partie ----------


        public void FlipCoin(CoinSide choice)
        {
            if (State != GameState.AwaitingFinal || JackpotAnnounced) return;

            // Toujours un vrai 50/50.
            CoinSide result = UnityEngine.Random.value < 0.5f ? CoinSide.Heads : CoinSide.Tails;
            bool won = result == choice;
            CoinFlipped?.Invoke(result, won);

            if (won)
            {
                SetCounter(config.target);
                RaiseCroupier(CroupierEvent.CoinFlipWon);
                Win();
            }
            else
            {
                ApplyLoss(config.coinFlipLossPercent);
                RaiseCroupier(CroupierEvent.CoinFlipLost);
                SetState(GameState.Counting);
            }
        }

        void Win()
        {
            if (interruptions != null) interruptions.Cancel();
            SetScreen(GameScreen.None);
            SetState(GameState.Won);
            GameWon?.Invoke();
        }

        // ---------- Appelés par InterruptionSystem ----------

        internal void EnterInterruption() => SetState(GameState.Interrupted);

        internal void ExitInterruption()
        {
            if (State != GameState.Interrupted) return;
            countTimer = 0f;
            SetState(GameState.Counting);
        }

        // ---------- Utilitaires ----------

        public void RaiseCroupier(CroupierEvent evt) => CroupierEventRaised?.Invoke(evt);

        void SetCounter(int value)
        {
            int old = Counter;
            Counter = Mathf.Max(0, value);
            if (Counter > HighestReached) HighestReached = Counter;
            if (old != Counter) CounterChanged?.Invoke(old, Counter);
        }

        void SetState(GameState state)
        {
            if (State == state) return;
            State = state;
            if (state != GameState.AwaitingFinal) JackpotAnnounced = false;   // le message du jackpot ne survit pas au pile ou face
            StateChanged?.Invoke(state);
        }
    }
}
