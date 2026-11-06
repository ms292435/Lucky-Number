using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Deux dés. Le joueur et le Croupier devinent la somme (2 à 12).
    /// Le plus proche gagne ; en cas d'égalité, on relance les dés.
    /// </summary>
    public class DiceMiniGame : MiniGameBase
    {
        public enum Phase { Guessing, Result }

        public override string DisplayName => "Dés";

        public Phase CurrentPhase { get; private set; }
        public int PlayerGuess { get; private set; }
        public int CroupierGuess { get; private set; }
        public int Die1 { get; private set; }
        public int Die2 { get; private set; }
        public int Sum => Die1 + Die2;
        /// <summary>Nombre de relances dues à une égalité.</summary>
        public int Rerolls { get; private set; }
        public bool PlayerWon { get; private set; }

        protected override void OnBegin()
        {
            CurrentPhase = Phase.Guessing;
            Rerolls = 0;
            Die1 = Die2 = 0;
        }

        public void SubmitGuess(int guess)
        {
            if (!IsRunning || CurrentPhase != Phase.Guessing) return;

            PlayerGuess = Mathf.Clamp(guess, 2, 12);
            CroupierGuess = ChooseCroupierGuess(PlayerGuess);

            int playerDistance, croupierDistance;
            Rerolls = -1;
            do
            {
                Rerolls++;
                Die1 = Random.Range(1, 7);
                Die2 = Random.Range(1, 7);
                playerDistance = Mathf.Abs(Sum - PlayerGuess);
                croupierDistance = Mathf.Abs(Sum - CroupierGuess);
            }
            while (playerDistance == croupierDistance);

            PlayerWon = playerDistance < croupierDistance;
            CurrentPhase = Phase.Result;
        }

        /// <summary>Le joueur a vu le résultat : fin du mini-jeu.</summary>
        public void Continue()
        {
            if (CurrentPhase == Phase.Result) Finish(PlayerWon);
        }

        /// <summary>
        /// Le Croupier devine comme un vrai lancer de deux dés (7 le plus souvent),
        /// jamais le même nombre que le joueur, sinon il y aurait toujours égalité.
        /// </summary>
        static int ChooseCroupierGuess(int playerGuess)
        {
            int guess;
            do guess = Random.Range(1, 7) + Random.Range(1, 7);
            while (guess == playerGuess);
            return guess;
        }

        public override void DrawDebugGUI()
        {
            if (CurrentPhase == Phase.Guessing)
            {
                GUILayout.Label("Devine la somme des deux dés. Le plus proche gagne.");
                GUILayout.BeginHorizontal();
                for (int n = 2; n <= 12; n++)
                    if (GUILayout.Button(n.ToString(), GUILayout.Height(48))) SubmitGuess(n);
                GUILayout.EndHorizontal();
                return;
            }

            GUILayout.Label($"Dés : {Die1} + {Die2} = {Sum}");
            GUILayout.Label($"Toi : {PlayerGuess}   ·   Croupier : {CroupierGuess}");
            if (Rerolls > 0) GUILayout.Label($"Égalité ! Dés relancés {Rerolls} fois.");
            GUILayout.Label(PlayerWon ? "Gagné !" : "Perdu…");
            if (GUILayout.Button("Continuer", GUILayout.Height(48))) Continue();
        }
    }
}
