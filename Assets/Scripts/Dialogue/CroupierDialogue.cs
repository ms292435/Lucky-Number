using System;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Écoute les événements du jeu et choisit la réplique du Croupier à afficher.
    /// La vraie UI pourra s'abonner à LineChanged.
    /// </summary>
    public class CroupierDialogue : MonoBehaviour
    {
        [SerializeField] CroupierLines lines;
        [SerializeField] float displayDuration = 3.5f;

        public string CurrentLine { get; private set; }
        public CroupierEvent CurrentEvent { get; private set; }
        public bool IsShowing => timeLeft > 0f && !string.IsNullOrEmpty(CurrentLine);

        public event Action<CroupierEvent, string> LineChanged;

        GameManager game;
        float timeLeft;

        void Awake()
        {
            game = GetComponentInParent<GameManager>();
            if (game != null) game.CroupierEventRaised += OnCroupierEvent;
        }

        void OnDestroy()
        {
            if (game != null) game.CroupierEventRaised -= OnCroupierEvent;
        }

        void Update()
        {
            if (timeLeft > 0f) timeLeft -= Time.unscaledDeltaTime;
        }

        /// <summary>Fait dire une réplique précise au Croupier (explication des règles…), affichée jusqu'à la suivante.</summary>
        public void Say(string line, float duration = 9999f)
        {
            if (string.IsNullOrEmpty(line)) return;
            CurrentLine = line;
            timeLeft = duration;
            LineChanged?.Invoke(CurrentEvent, line);
        }

        void OnCroupierEvent(CroupierEvent evt)
        {
            if (lines == null) return;
            string line = lines.GetRandomLine(evt);
            if (string.IsNullOrEmpty(line)) return;

            CurrentEvent = evt;
            CurrentLine = line;
            timeLeft = displayDuration;
            LineChanged?.Invoke(evt, line);
        }
    }
}
