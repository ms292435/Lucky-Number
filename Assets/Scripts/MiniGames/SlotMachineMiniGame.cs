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
        [SerializeField] string[] symbols = (string[])DefaultSymbols.Clone();

        public static readonly string[] DefaultSymbols = { "7", "Cherry", "Bell", "BAR", "Lemon" };
        [Tooltip("Symboles qui défilent par seconde. Plus c'est haut, plus c'est dur.")]
        [SerializeField] float symbolsPerSecond = 6f;
        [SerializeField] int sevensToWin = 2;

        public override string DisplayName => "Slot Machine";

        public Phase CurrentPhase { get; private set; }
        /// <summary>Nombre de rouleaux déjà arrêtés (3 = tous). Le prochain arrêté au clavier est le premier qui tourne.</summary>
        public int NextReel { get; private set; }
        public bool PlayerWon { get; private set; }
        public int SevenCount { get; private set; }

        readonly float[] reelPosition = new float[ReelCount];
        readonly bool[] stopped = new bool[ReelCount];

        public bool IsStopped(int reel) => stopped[reel];

        public int SymbolCount => symbols.Length;
        public int SevensToWin => sevensToWin;
        /// <summary>Position continue du rouleau (pour animer un vrai défilement).</summary>
        public float ReelPosition(int reel) => reelPosition[reel];
        public int SymbolIndex(int reel) => Mathf.FloorToInt(reelPosition[reel]) % symbols.Length;
        public string SymbolAt(int reel) => symbols[SymbolIndex(reel)];

        protected override void OnBegin()
        {
            for (int i = 0; i < ReelCount; i++)
            {
                reelPosition[i] = Random.Range(0f, symbols.Length);
                stopped[i] = false;
            }
            NextReel = 0;
            SevenCount = 0;
            CurrentPhase = Phase.Spinning;
        }

        void Update()
        {
            if (!IsRunning || CurrentPhase != Phase.Spinning) return;
            for (int i = 0; i < ReelCount; i++)
                if (!stopped[i]) reelPosition[i] = (reelPosition[i] + symbolsPerSecond * Time.deltaTime) % symbols.Length;
        }

        /// <summary>Arrête le premier rouleau qui tourne encore (touche Espace).</summary>
        public void StopReel()
        {
            for (int i = 0; i < ReelCount; i++)
                if (!stopped[i]) { StopReel(i); return; }
        }

        /// <summary>Arrête ce rouleau (clic dessus), sur le symbole le plus proche de la ligne de gain.</summary>
        public void StopReel(int reel)
        {
            if (!IsRunning || CurrentPhase != Phase.Spinning || reel < 0 || reel >= ReelCount || stopped[reel]) return;

            // Arrondi (et non plancher) : le symbole qui arrive au centre l'emporte sur celui qui en sort.
            reelPosition[reel] = Mathf.Round(reelPosition[reel]) % symbols.Length;
            stopped[reel] = true;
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

            GUILayout.Label($"Stop the reels: at least {sevensToWin} sevens to win.");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < ReelCount; i++)
                GUILayout.Box(SymbolAt(i), reelStyle, GUILayout.Height(110), GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();

            if (CurrentPhase == Phase.Spinning)
            {
                if (GUILayout.Button($"Stop (reel {NextReel + 1})", GUILayout.Height(56))) StopReel();
                return;
            }

            GUILayout.Label($"{SevenCount} seven(s): {(PlayerWon ? "You win!" : "You lose…")}");
            if (GUILayout.Button("Continue", GUILayout.Height(48))) Continue();
        }
    }
}
