using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>Étapes d'une interruption.</summary>
    public enum InterruptionPhase
    {
        None,
        BribeOffer, // le Croupier tend la main : payer ou refuser (seulement si Bribe est débloqué)
        Ready,      // le mini-jeu attend que le joueur appuie sur PLAY
        Playing,    // le mini-jeu est en cours
    }

    /// <summary>
    /// Gère les interruptions du Croupier : tirage d'un mini-jeu, offre de pot-de-vin (si Bribe est débloqué), bouton PLAY,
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
        public InterruptionPhase Phase { get; private set; }
        /// <summary>True tant que le mini-jeu n'a pas commencé (offre de pot-de-vin ou attente de PLAY).</summary>
        public bool AwaitingChoice => Phase == InterruptionPhase.BribeOffer || Phase == InterruptionPhase.Ready;
        public bool IsActive => Current != null;
        /// <summary>Points perdus lors de la dernière défaite.</summary>
        public int LastLoss { get; private set; }

        public int BribeCost => Mathf.RoundToInt(game.Upgrades.Value(UpgradeType.Bribe));
        public bool BribeUnlocked => BribeCost > 0;
        public bool CanBribe => Phase == InterruptionPhase.BribeOffer && BribeUnlocked && game.CanAfford(BribeCost);

        void Awake()
        {
            game = GetComponentInParent<GameManager>();
            if (miniGames.Count == 0)
                miniGames.AddRange(GetComponentsInChildren<MiniGameBase>(true));
        }

        /// <param name="forced">Mini-jeu imposé (tests) ; null = tirage au hasard.</param>
        public void Trigger(MiniGameBase forced = null)
        {
            if (IsActive || miniGames.Count == 0) return;

            Current = forced != null ? forced : PickMiniGame();
            game.EnterInterruption();
            if (BribeUnlocked)
            {
                // Le Croupier tend d'abord la main : on peut le soudoyer avant de jouer.
                Phase = InterruptionPhase.BribeOffer;
                game.RaiseCroupier(CroupierEvent.BribeOffer);
            }
            else
            {
                Phase = InterruptionPhase.Ready;
                game.RaiseCroupier(CroupierEvent.MiniGameStart);
            }
        }

        /// <summary>Le joueur refuse de payer : le Croupier répond, puis le mini-jeu attend PLAY.</summary>
        public void RefuseBribe()
        {
            if (Phase != InterruptionPhase.BribeOffer) return;
            Phase = InterruptionPhase.Ready;
            game.RaiseCroupier(CroupierEvent.BribeRefused);
        }

        /// <summary>Le joueur lance le mini-jeu.</summary>
        public void Play()
        {
            if (!AwaitingChoice) return;
            Phase = InterruptionPhase.Playing;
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
            Phase = InterruptionPhase.None;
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
            Phase = InterruptionPhase.None;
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
