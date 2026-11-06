using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Gère les interruptions du Croupier : tirage d'un mini-jeu, choix jouer / payer le pot-de-vin,
    /// application de la perte en cas de défaite.
    /// Les mini-jeux sont les MiniGameBase trouvés dans les enfants (ou assignés à la main).
    /// </summary>
    public class InterruptionSystem : MonoBehaviour
    {
        [SerializeField] List<MiniGameBase> miniGames = new List<MiniGameBase>();

        GameManager game;
        MiniGameBase lastPlayed;

        /// <summary>Mini-jeu en cours (null si pas d'interruption).</summary>
        public MiniGameBase Current { get; private set; }
        /// <summary>True tant que le joueur n'a pas choisi entre jouer et payer.</summary>
        public bool AwaitingChoice { get; private set; }
        public bool IsActive => Current != null;
        /// <summary>Points perdus lors de la dernière défaite.</summary>
        public int LastLoss { get; private set; }

        public int BribeCost => Mathf.RoundToInt(game.Upgrades.Value(UpgradeType.Bribe));
        public bool BribeUnlocked => BribeCost > 0;
        public bool CanBribe => AwaitingChoice && BribeUnlocked && game.CanAfford(BribeCost);

        void Awake()
        {
            game = GetComponentInParent<GameManager>();
            if (miniGames.Count == 0)
                miniGames.AddRange(GetComponentsInChildren<MiniGameBase>(true));
        }

        public void Trigger()
        {
            if (IsActive || miniGames.Count == 0) return;

            Current = PickMiniGame();
            AwaitingChoice = true;
            game.EnterInterruption();
            game.RaiseCroupier(CroupierEvent.MiniGameStart);
        }

        /// <summary>Le joueur accepte de jouer.</summary>
        public void Play()
        {
            if (!AwaitingChoice) return;
            AwaitingChoice = false;
            lastPlayed = Current;
            Current.Begin(OnMiniGameFinished);
        }

        /// <summary>Le joueur paie le Croupier pour éviter le mini-jeu.</summary>
        public void PayBribe()
        {
            if (!CanBribe || !game.TrySpend(BribeCost)) return;
            game.RaiseCroupier(CroupierEvent.BribePaid);
            End();
        }

        /// <summary>Annule l'interruption en cours sans pénalité (nouvelle partie, victoire…).</summary>
        public void Cancel()
        {
            if (Current != null && Current.IsRunning) Current.Abort();
            Current = null;
            AwaitingChoice = false;
        }

        void OnMiniGameFinished(bool playerWon)
        {
            if (playerWon)
            {
                LastLoss = 0;
                game.RaiseCroupier(CroupierEvent.PlayerWonMiniGame);
            }
            else
            {
                LastLoss = game.ApplyLoss(game.Upgrades.Value(UpgradeType.BadLoser));
                game.RaiseCroupier(CroupierEvent.PlayerLostMiniGame);
            }
            End();
        }

        void End()
        {
            Current = null;
            AwaitingChoice = false;
            game.ExitInterruption();
        }

        /// <summary>Tirage au hasard, en évitant de rejouer deux fois de suite le même mini-jeu.</summary>
        MiniGameBase PickMiniGame()
        {
            if (miniGames.Count == 1) return miniGames[0];
            MiniGameBase pick;
            do pick = miniGames[Random.Range(0, miniGames.Count)];
            while (pick == lastPlayed);
            return pick;
        }
    }
}
