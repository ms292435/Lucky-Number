using System;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    public enum CroupierEvent
    {
        GameStart,
        Milestone100,
        Milestone300,
        Milestone500,
        Milestone700,
        MiniGameStart,
        PlayerWonMiniGame,
        PlayerLostMiniGame,
        BribePaid,
        TicketLost,
        TicketWon,
        LuckyDay,
        TrapBought,
        CoinFlipStart,
        CoinFlipWon,
        CoinFlipLost
    }

    /// <summary>
    /// Les répliques du Croupier, une liste par moment du jeu. Une réplique est tirée au hasard.
    /// </summary>
    [CreateAssetMenu(menuName = "Lucky Number/Croupier Lines", fileName = "CroupierLines")]
    public class CroupierLines : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public CroupierEvent trigger;
            [TextArea] public string[] lines;
        }

        public List<Entry> entries = new List<Entry>();

        public string GetRandomLine(CroupierEvent trigger)
        {
            foreach (var e in entries)
            {
                if (e.trigger != trigger || e.lines == null || e.lines.Length == 0) continue;
                return e.lines[UnityEngine.Random.Range(0, e.lines.Length)];
            }
            return null;
        }

        void Reset() => ApplyDefaults();

        /// <summary>Répliques d'exemple de la fiche de game design, à remplacer par les vrais dialogues.</summary>
        public void ApplyDefaults()
        {
            entries = new List<Entry>
            {
                E(CroupierEvent.GameStart, "777 ? Personne n'y arrive jamais."),
                E(CroupierEvent.Milestone100, "Tiens, tu tiens encore debout ?"),
                E(CroupierEvent.Milestone300, "Hmm. Pas mal, pour un débutant."),
                E(CroupierEvent.Milestone500, "Tu commences à m'agacer."),
                E(CroupierEvent.Milestone700, "On se calme, on se calme…"),
                E(CroupierEvent.MiniGameStart, "Une petite partie ? Tu n'as pas le choix.", "Pause ! On joue."),
                E(CroupierEvent.PlayerWonMiniGame, "Coup de chance."),
                E(CroupierEvent.PlayerLostMiniGame, "Merci pour les points !"),
                E(CroupierEvent.BribePaid, "On peut toujours s'arranger."),
                E(CroupierEvent.TicketLost, "Encore un ?"),
                E(CroupierEvent.TicketWon, "Jackpot… Direction 776. Mais la pièce, c'est moi qui la lance."),
                E(CroupierEvent.LuckyDay, "Aujourd'hui c'est ton jour. Je ne t'interromps plus… mais la pièce, on la jouera."),
                E(CroupierEvent.TrapBought, "Tu viens vraiment de faire ça ?"),
                E(CroupierEvent.CoinFlipStart, "Pile ou face. Tout se joue maintenant."),
                E(CroupierEvent.CoinFlipWon, "Non… non, non, non !"),
                E(CroupierEvent.CoinFlipLost, "La moitié pour moi. Recommence."),
            };
        }

        static Entry E(CroupierEvent trigger, params string[] lines) => new Entry { trigger = trigger, lines = lines };
    }
}
