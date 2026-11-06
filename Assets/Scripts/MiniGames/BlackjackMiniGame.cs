using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Blackjack simplifié contre le Croupier. Le joueur tire ou reste, le Croupier tire jusqu'à 17.
    /// Le plus proche de 21 sans dépasser gagne. En cas d'égalité, on redistribue une nouvelle main.
    /// </summary>
    public class BlackjackMiniGame : MiniGameBase
    {
        public enum Phase { PlayerTurn, Result }

        public struct Card
        {
            public int Rank;   // 1 = As, 11 = Valet, 12 = Dame, 13 = Roi
            public int Suit;   // 0..3

            public int BaseValue => Rank == 1 ? 11 : Mathf.Min(Rank, 10);

            public override string ToString()
            {
                string rank = Rank switch { 1 => "A", 11 => "V", 12 => "D", 13 => "R", _ => Rank.ToString() };
                string suit = Suit switch { 0 => "♠", 1 => "♥", 2 => "♦", _ => "♣" };
                return rank + suit;
            }
        }

        [Tooltip("Le Croupier tire tant que son total est inférieur à cette valeur.")]
        [SerializeField] int croupierStandsOn = 17;

        public override string DisplayName => "Blackjack";

        public Phase CurrentPhase { get; private set; }
        public List<Card> PlayerHand { get; } = new List<Card>();
        public List<Card> CroupierHand { get; } = new List<Card>();
        public int PlayerTotal => HandValue(PlayerHand);
        public int CroupierTotal => HandValue(CroupierHand);
        public bool PlayerWon { get; private set; }
        /// <summary>Nombre de mains rejouées à cause d'une égalité.</summary>
        public int Ties { get; private set; }
        public string ResultText { get; private set; }

        readonly List<Card> deck = new List<Card>();

        protected override void OnBegin()
        {
            Ties = 0;
            Deal();
        }

        void Deal()
        {
            BuildDeck();
            PlayerHand.Clear();
            CroupierHand.Clear();
            PlayerHand.Add(Draw());
            CroupierHand.Add(Draw());
            PlayerHand.Add(Draw());
            CroupierHand.Add(Draw());
            CurrentPhase = Phase.PlayerTurn;
            ResultText = null;
        }

        public void Hit()
        {
            if (!IsRunning || CurrentPhase != Phase.PlayerTurn) return;
            PlayerHand.Add(Draw());

            if (PlayerTotal > 21) EndRound(false, "Tu dépasses 21.");
            else if (PlayerTotal == 21) Stand();
        }

        public void Stand()
        {
            if (!IsRunning || CurrentPhase != Phase.PlayerTurn) return;

            while (CroupierTotal < croupierStandsOn)
                CroupierHand.Add(Draw());

            int player = PlayerTotal, croupier = CroupierTotal;
            if (croupier > 21) EndRound(true, "Le Croupier dépasse 21.");
            else if (player > croupier) EndRound(true, $"{player} contre {croupier}.");
            else if (player < croupier) EndRound(false, $"{player} contre {croupier}.");
            else
            {
                // Égalité : nouvelle main.
                Ties++;
                Deal();
            }
        }

        void EndRound(bool playerWon, string text)
        {
            PlayerWon = playerWon;
            ResultText = text;
            CurrentPhase = Phase.Result;
        }

        public void Continue()
        {
            if (CurrentPhase == Phase.Result) Finish(PlayerWon);
        }

        void BuildDeck()
        {
            deck.Clear();
            for (int suit = 0; suit < 4; suit++)
                for (int rank = 1; rank <= 13; rank++)
                    deck.Add(new Card { Rank = rank, Suit = suit });

            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
        }

        Card Draw()
        {
            if (deck.Count == 0) BuildDeck();
            var card = deck[deck.Count - 1];
            deck.RemoveAt(deck.Count - 1);
            return card;
        }

        /// <summary>Total de la main, les As valent 11 ou 1.</summary>
        public static int HandValue(List<Card> hand)
        {
            int total = 0, aces = 0;
            foreach (var c in hand)
            {
                total += c.BaseValue;
                if (c.Rank == 1) aces++;
            }
            while (total > 21 && aces > 0)
            {
                total -= 10;
                aces--;
            }
            return total;
        }

        static string HandText(List<Card> hand, bool hideSecond)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < hand.Count; i++)
            {
                if (i > 0) sb.Append("  ");
                sb.Append(hideSecond && i == 1 ? "??" : hand[i].ToString());
            }
            return sb.ToString();
        }

        public override void DrawDebugGUI()
        {
            bool playing = CurrentPhase == Phase.PlayerTurn;
            if (Ties > 0 && playing) GUILayout.Label($"Égalité ! Nouvelle main ({Ties}).");

            GUILayout.Label($"Croupier : {HandText(CroupierHand, playing)}   {(playing ? "" : $"({CroupierTotal})")}");
            GUILayout.Label($"Toi : {HandText(PlayerHand, false)}   ({PlayerTotal})");

            if (playing)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Tirer", GUILayout.Height(56))) Hit();
                if (GUILayout.Button("Rester", GUILayout.Height(56))) Stand();
                GUILayout.EndHorizontal();
                return;
            }

            GUILayout.Label($"{ResultText} {(PlayerWon ? "Gagné !" : "Perdu…")}");
            if (GUILayout.Button("Continuer", GUILayout.Height(48))) Continue();
        }
    }
}
