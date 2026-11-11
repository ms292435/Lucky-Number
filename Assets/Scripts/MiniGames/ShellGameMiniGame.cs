using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Bonneteau : trois gobelets, une bille. Le Croupier montre la bille, mélange, le joueur choisit.
    /// Les positions animées (CupPosition, CupLift) servent aussi à la future vraie UI.
    /// </summary>
    public class ShellGameMiniGame : MiniGameBase
    {
        public enum Phase { Showing, Shuffling, Choosing, Result }

        const int CupCount = 3;

        [SerializeField] float showDuration = 1.5f;
        [SerializeField] int swapCount = 8;
        [Tooltip("Durée d'un échange de deux gobelets (secondes). Plus c'est court, plus c'est dur.")]
        [SerializeField] float swapDuration = 0.35f;

        public override string DisplayName => "Shell Game";

        public Phase CurrentPhase { get; private set; }
        /// <summary>Gobelet qui cache la bille.</summary>
        public int BallCup { get; private set; }
        public int ChosenCup { get; private set; } = -1;
        public bool PlayerWon { get; private set; }

        readonly int[] slotOfCup = new int[CupCount];
        readonly float[] cupPosition = new float[CupCount];
        readonly float[] cupLift = new float[CupCount];

        float timer;
        int swapsLeft;
        int swapA, swapB;

        /// <summary>Position horizontale du gobelet, de 0 (gauche) à 2 (droite).</summary>
        public float CupPosition(int cup) => cupPosition[cup];
        /// <summary>Décalage vertical pendant un échange (-1 à 1) : un gobelet passe devant, l'autre derrière.</summary>
        public float CupLift(int cup) => cupLift[cup];
        public int CupTotal => CupCount;
        /// <summary>Un échange de gobelets commence (pour le son).</summary>
        public event System.Action SwapStarted;

        /// <summary>Gobelet actuellement posé à cette place (0 gauche, 1 milieu, 2 droite).</summary>
        public int CupAtSlot(int slot)
        {
            for (int cup = 0; cup < CupCount; cup++)
                if (slotOfCup[cup] == slot) return cup;
            return -1;
        }

        protected override void OnBegin()
        {
            for (int i = 0; i < CupCount; i++)
            {
                slotOfCup[i] = i;
                cupPosition[i] = i;
                cupLift[i] = 0f;
            }
            BallCup = Random.Range(0, CupCount);
            ChosenCup = -1;
            swapsLeft = swapCount;
            timer = 0f;
            CurrentPhase = Phase.Showing;
        }

        void Update()
        {
            if (!IsRunning) return;

            switch (CurrentPhase)
            {
                case Phase.Showing:
                    timer += Time.deltaTime;
                    if (timer >= showDuration) StartNextSwap();
                    break;

                case Phase.Shuffling:
                    timer += Time.deltaTime;
                    float t = Mathf.Clamp01(timer / swapDuration);
                    float eased = t * t * (3f - 2f * t);
                    cupPosition[swapA] = Mathf.Lerp(slotOfCup[swapA], slotOfCup[swapB], eased);
                    cupPosition[swapB] = Mathf.Lerp(slotOfCup[swapB], slotOfCup[swapA], eased);
                    cupLift[swapA] = Mathf.Sin(t * Mathf.PI);
                    cupLift[swapB] = -Mathf.Sin(t * Mathf.PI);
                    if (t >= 1f) CompleteSwap();
                    break;
            }
        }

        void StartNextSwap()
        {
            if (swapsLeft <= 0)
            {
                CurrentPhase = Phase.Choosing;
                return;
            }
            swapsLeft--;
            SwapStarted?.Invoke();
            swapA = Random.Range(0, CupCount);
            do swapB = Random.Range(0, CupCount);
            while (swapB == swapA);
            timer = 0f;
            CurrentPhase = Phase.Shuffling;
        }

        void CompleteSwap()
        {
            (slotOfCup[swapA], slotOfCup[swapB]) = (slotOfCup[swapB], slotOfCup[swapA]);
            cupPosition[swapA] = slotOfCup[swapA];
            cupPosition[swapB] = slotOfCup[swapB];
            cupLift[swapA] = cupLift[swapB] = 0f;
            StartNextSwap();
        }

        public void Choose(int cup)
        {
            if (!IsRunning || CurrentPhase != Phase.Choosing || cup < 0 || cup >= CupCount) return;
            ChosenCup = cup;
            PlayerWon = cup == BallCup;
            CurrentPhase = Phase.Result;
        }

        public void Continue()
        {
            if (CurrentPhase == Phase.Result) Finish(PlayerWon);
        }

        public override void DrawDebugGUI()
        {
            string hint = CurrentPhase switch
            {
                Phase.Showing => "Watch where the ball is…",
                Phase.Shuffling => "The Croupier is shuffling.",
                Phase.Choosing => "Which cup is the ball under?",
                _ => PlayerWon ? "You win!" : "You lose…"
            };
            GUILayout.Label(hint);

            Rect area = GUILayoutUtility.GetRect(10f, 170f, GUILayout.ExpandWidth(true));
            float cupWidth = 110f, cupHeight = 90f;
            float spacing = (area.width - cupWidth) / (CupCount - 1);
            bool reveal = CurrentPhase == Phase.Showing || CurrentPhase == Phase.Result;

            for (int cup = 0; cup < CupCount; cup++)
            {
                float x = area.x + cupPosition[cup] * spacing;
                float y = area.y + 40f - cupLift[cup] * 30f;
                var rect = new Rect(x, y, cupWidth, cupHeight);

                string label = reveal && cup == BallCup ? "●" : "";
                if (CurrentPhase == Phase.Choosing)
                {
                    if (GUI.Button(rect, "?")) Choose(cup);
                }
                else
                {
                    GUI.Box(rect, cup == ChosenCup ? $"Your pick\n{label}" : label);
                }
            }

            if (CurrentPhase == Phase.Result && GUILayout.Button("Continue", GUILayout.Height(48))) Continue();
        }
    }
}
