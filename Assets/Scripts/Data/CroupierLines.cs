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
        CoinFlipLost,
        BribeOffer,     // ajoutés à la fin : l'asset stocke les déclencheurs par numéro
        BribeRefused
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
                E(CroupierEvent.GameStart, "Welcome to my table. Reach 777... if you can.", "A new player! Let's see how far your luck takes you."),
                E(CroupierEvent.Milestone100, "Oh, still standing?"),
                E(CroupierEvent.Milestone300, "Hmm. Not bad, for a beginner."),
                E(CroupierEvent.Milestone500, "You're starting to annoy me."),
                E(CroupierEvent.Milestone700, "Easy now, easy…"),
                E(CroupierEvent.MiniGameStart, "Fancy a little game? You don't get a choice.", "Hold it! Let's play."),
                E(CroupierEvent.PlayerWonMiniGame, "Beginner's luck."),
                E(CroupierEvent.PlayerLostMiniGame, "Thanks for the points!"),
                E(CroupierEvent.BribeOffer, "Hold it! Unless you make it worth my while?", "A little tip, and I look away."),
                E(CroupierEvent.BribeRefused, "Alright, as you wish.", "Suit yourself. Let's play."),
                E(CroupierEvent.BribePaid, "We can always come to an arrangement."),
                E(CroupierEvent.TicketLost, "Another one?"),
                E(CroupierEvent.TicketWon, "Jackpot… Straight to 776. But I'm the one flipping the coin."),
                E(CroupierEvent.LuckyDay, "Today's your day. I'll stop interrupting… but we still flip the coin."),
                E(CroupierEvent.TrapBought, "Did you seriously just do that?"),
                E(CroupierEvent.CoinFlipStart, "Heads or tails. Everything comes down to this."),
                E(CroupierEvent.CoinFlipWon, "No… no, no, no!"),
                E(CroupierEvent.CoinFlipLost, "Half of it goes to me. Start again."),
            };
        }

        static Entry E(CroupierEvent trigger, params string[] lines) => new Entry { trigger = trigger, lines = lines };
    }
}
