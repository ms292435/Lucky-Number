using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Machine à sous : trois rouleaux qui défilent, le joueur les arrête un par un.
    /// Au moins deux 7 sur la ligne = victoire. C'est un jeu de timing.
    /// </summary>
    public class SlotMachineMiniGame : MiniGameBase
    {
        public enum Phase { Spinning, Result }

        const int ReelCount = 3;

        [Tooltip("Symboles d'un rouleau, dans l'ordre de défilement. Le premier doit être le 7.")]
        [SerializeField] string[] symbols = { "7", "Cerise", "Cloche", "BAR", "Citron" };
        [Tooltip("Symboles qui défilent par seconde. Plus c'est haut, plus c'est dur.")]
        [SerializeField] float symbolsPerSecond = 6f;
        [SerializeField] int sevensToWin = 2;

        public override string DisplayName => "Machine à sous";

        public Phase CurrentPhase { get; private set; }
        /// <summary>Index du prochain rouleau à arrêter (3 = tous arrêtés).</summary>
        public int NextReel { get; private set; }
        public bool PlayerWon { get; private set; }
        public int SevenCount { get; private set; }

        readonly float[] reelPosition = new float[ReelCount];

        public int SymbolCount => symbols.Length;
        /// <summary>Position continue du rouleau (pour animer un vrai défilement).</summary>
        public float ReelPosition(int reel) => reelPosition[reel];
        public int SymbolIndex(int reel) => Mathf.FloorToInt(reelPosition[reel]) % symbols.Length;
        public string SymbolAt(int reel) => symbols[SymbolIndex(reel)];

        protected override void OnBegin()
        {
            for (int i = 0; i < ReelCount; i++)
                reelPosition[i] = Random.Range(0f, symbols.Length);
            NextReel = 0;
            SevenCount = 0;
            CurrentPhase = Phase.Spinning;
        }

        void Update()
        {
            if (!IsRunning || CurrentPhase != Phase.Spinning) return;
            for (int i = NextReel; i < ReelCount; i++)
                reelPosition[i] = (reelPosition[i] + symbolsPerSecond * Time.deltaTime) % symbols.Length;
        }

        /// <summary>Arrête le prochain rouleau sur le symbole visible.</summary>
        public void StopReel()
        {
            if (!IsRunning || CurrentPhase != Phase.Spinning) return;

            reelPosition[NextReel] = Mathf.Floor(reelPosition[NextReel]);
            NextReel++;

            if (NextReel < ReelCount) return;

            SevenCount = 0;
            for (int i = 0; i < ReelCount; i++)
                if (SymbolIndex(i) == 0) SevenCount++;
            PlayerWon = SevenCount >= sevensToWin;
            CurrentPhase = Phase.Result;
        }

        public void Continue()
        {
            if (CurrentPhase == Phase.Result) Finish(PlayerWon);
        }

        GUIStyle reelStyle;

        public override void DrawDebugGUI()
        {
            reelStyle ??= new GUIStyle(GUI.skin.box) { fontSize = 32, alignment = TextAnchor.MiddleCenter };

            GUILayout.Label($"Arrête les rouleaux : au moins {sevensToWin} « 7 » pour gagner.");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < ReelCount; i++)
                GUILayout.Box(SymbolAt(i), reelStyle, GUILayout.Height(110), GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();

            if (CurrentPhase == Phase.Spinning)
            {
                if (GUILayout.Button($"Stop (rouleau {NextReel + 1})", GUILayout.Height(56))) StopReel();
                return;
            }

            GUILayout.Label($"{SevenCount} « 7 » : {(PlayerWon ? "Gagné !" : "Perdu…")}");
            if (GUILayout.Button("Continuer", GUILayout.Height(48))) Continue();
        }
    }
}
