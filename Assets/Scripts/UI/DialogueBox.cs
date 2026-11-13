using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Boîte de dialogue en bas de l'écran : les répliques du Croupier s'y écrivent lettre par lettre.
    /// Une fois la réplique entièrement écrite, elle disparaît après « Hide Delay » secondes (la boîte reste vide),
    /// sauf si des boutons de choix sont affichés dans la boîte (NEXT des règles, BRIBE / NO) : on garde alors la question.
    /// Texte en majuscules : la police pixel n'a pas de minuscules. Clic sur la boîte = afficher la réplique entière,
    /// puis (réplique entière) AdvanceRequested, pour passer à la suivante pendant l'explication des règles.
    /// La taille et la place du texte (« Line ») sont celles réglées dans l'éditeur : rien n'est modifié au lancement.
    /// </summary>
    public class DialogueBox : MonoBehaviour
    {
        [SerializeField] Text lineText;
        [SerializeField] float charactersPerSecond = 45f;
        [SerializeField] Color activeColor = new Color32(236, 228, 207, 255);
        [Tooltip("Secondes entre la fin de la réplique et sa disparition.")]
        [SerializeField] float hideDelay = 2f;
        [Tooltip("Boutons de choix dans la boîte : tant qu'il y en a, la réplique reste affichée (vide = l'enfant « Choices »).")]
        [SerializeField] Transform choices;

        /// <summary>Clic sur la boîte alors que la réplique est entièrement écrite.</summary>
        public event System.Action AdvanceRequested;
        public bool LineComplete => shown >= fullLine.Length;

        CroupierDialogue dialogue;
        string fullLine = "";
        float shown;
        float completeTime;   // temps passé depuis la fin de l'écriture

        void Start()
        {
            if (GameManager.Instance != null)
                dialogue = GameManager.Instance.GetComponentInChildren<CroupierDialogue>();
            if (dialogue != null) dialogue.LineChanged += OnLine;
            if (lineText != null) lineText.text = "";
            if (choices == null) choices = transform.Find("Choices");
            // Le message de bienvenue a pu partir avant notre abonnement : on le reprend.
            if (dialogue != null && !string.IsNullOrEmpty(dialogue.CurrentLine)) OnLine(dialogue.CurrentEvent, dialogue.CurrentLine);

            var button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(() =>
            {
                if (!LineComplete) shown = fullLine.Length;
                else AdvanceRequested?.Invoke();
            });
        }

        void OnDestroy()
        {
            if (dialogue != null) dialogue.LineChanged -= OnLine;
        }

        void OnLine(CroupierEvent evt, string line)
        {
            // Points de suspension en trois points : la police n'a pas le caractère « … ».
            fullLine = (line ?? "").Replace("…", "...").ToUpperInvariant();
            shown = 0f;
            completeTime = 0f;
        }

        void Update()
        {
            if (lineText == null) return;
            if (shown < fullLine.Length) shown += charactersPerSecond * Time.unscaledDeltaTime;
            SoundManager.SetTalking(shown < fullLine.Length);   // la voix du Croupier tant que la réplique s'écrit

            // Réplique finie : elle s'efface après hideDelay, sauf si une question attend une réponse (boutons affichés).
            if (LineComplete && fullLine.Length > 0)
            {
                if (ChoicesShown()) completeTime = 0f;
                else
                {
                    completeTime += Time.unscaledDeltaTime;
                    if (completeTime >= hideDelay) { fullLine = ""; shown = 0f; }
                }
            }

            int count = Mathf.Min(fullLine.Length, Mathf.FloorToInt(shown));
            if (lineText.text.Length != count) lineText.text = fullLine.Substring(0, count);
            lineText.color = activeColor;
        }

        bool ChoicesShown()
        {
            if (choices == null) return false;
            foreach (var button in choices.GetComponentsInChildren<Button>(false))
                if (button.gameObject.activeInHierarchy) return true;
            return false;
        }
    }
}
