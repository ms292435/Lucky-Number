using System;
using System.Collections;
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
            if (evt == CroupierEvent.CoinFlipWon || evt == CroupierEvent.CoinFlipLost)
            {
                // La réplique attend que la pièce soit retombée (réglage « Coin Spin Duration » de GameUI).
                StartCoroutine(SayLater(evt, game != null ? game.CoinLandsAfter : 1.2f));
                return;
            }
            ShowLine(evt);
        }

        IEnumerator SayLater(CroupierEvent evt, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            ShowLine(evt);
        }

        [Tooltip("Répliques enchaînées (séparées par « | ») : pause entre la fin de l'une et le début de la suivante.")]
        [SerializeField] float pauseBetweenChainedLines = 1f;
        Coroutine chain;

        /// <summary>
        /// Affiche une réplique tirée au hasard pour ce moment. Une réplique peut en contenir plusieurs qui se suivent,
        /// séparées par « | » (ex. « NO! THIS IS NOT HOW IT WAS SUPPOSED TO END!|I GUESS I HAVE NO CHOICE THEN... ») :
        /// la suivante s'écrit quand la précédente est finie, après une courte pause.
        /// </summary>
        void ShowLine(CroupierEvent evt)
        {
            if (lines == null) return;
            string line = lines.GetRandomLine(evt);
            if (string.IsNullOrEmpty(line)) return;

            if (chain != null) StopCoroutine(chain);
            var parts = line.Split('|');
            if (parts.Length == 1) Show(evt, line);
            else chain = StartCoroutine(ShowChain(evt, parts));
        }

        void Show(CroupierEvent evt, string line)
        {
            CurrentEvent = evt;
            CurrentLine = line;
            timeLeft = displayDuration;
            LineChanged?.Invoke(evt, line);
        }

        IEnumerator ShowChain(CroupierEvent evt, string[] parts)
        {
            var box = FindAnyObjectByType<DialogueBox>();
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length == 0) continue;
                Show(evt, part);
                if (i == parts.Length - 1) break;
                yield return null;   // la boîte prend la réplique à l'image suivante
                if (box != null) while (!box.LineComplete) yield return null;
                yield return new WaitForSecondsRealtime(pauseBetweenChainedLines);
            }
            chain = null;
        }
    }
}
